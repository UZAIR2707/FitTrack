using Dapper;
using FitTrack.Web.Models;
using Microsoft.Data.SqlClient;

namespace FitTrack.Web.Repositories;

public class WorkoutPlanRepository : IWorkoutPlanRepository
{
    private static readonly DayOfWeek[] WeekOrder =
    {
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    };

    private readonly IConfiguration _configuration;

    public WorkoutPlanRepository(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    private SqlConnection GetConnection() => new(
        _configuration.GetConnectionString("DefaultConnection"));

    public IReadOnlyList<WorkoutPlanDay> GetWeek(string userId)
    {
        using var connection = GetConnection();
        var days = WeekOrder.ToDictionary(
            day => day,
            day => new WorkoutPlanDay { DayOfWeek = day });

        const string dayQuery = @"
            SELECT DayOfWeek, IsRestDay
            FROM WorkoutPlanDays
            WHERE UserId = @UserId";

        foreach (var row in connection.Query<WorkoutPlanDayRow>(dayQuery, new { UserId = userId }))
        {
            if (Enum.IsDefined(typeof(DayOfWeek), row.DayOfWeek))
            {
                var dayOfWeek = (DayOfWeek)row.DayOfWeek;
                days[dayOfWeek].IsRestDay = row.IsRestDay;
            }
        }

        const string exerciseQuery = @"
            SELECT planDay.DayOfWeek, exercise.Id, exercise.ExerciseName,
                   exercise.MuscleGroup, exercise.IsDefault, exercise.UserId
            FROM WorkoutPlanExercises AS planExercise
            INNER JOIN WorkoutPlanDays AS planDay
                ON planDay.UserId = planExercise.UserId
                AND planDay.DayOfWeek = planExercise.DayOfWeek
            INNER JOIN Exercises AS exercise
                ON exercise.Id = planExercise.ExerciseId
            WHERE planExercise.UserId = @UserId
              AND (exercise.IsDefault = 1 OR exercise.UserId = @UserId)
            ORDER BY planDay.DayOfWeek, exercise.MuscleGroup, exercise.ExerciseName";

        foreach (var row in connection.Query<WorkoutPlanExerciseRow>(exerciseQuery, new { UserId = userId }))
        {
            if (Enum.IsDefined(typeof(DayOfWeek), row.DayOfWeek))
            {
                days[(DayOfWeek)row.DayOfWeek].Exercises.Add(new Exercise
                {
                    Id = row.Id,
                    ExerciseName = row.ExerciseName,
                    MuscleGroup = row.MuscleGroup,
                    IsDefault = row.IsDefault,
                    UserId = row.UserId
                });
            }
        }

        return WeekOrder.Select(day => days[day]).ToList();
    }

    public void SaveWeek(string userId, IReadOnlyCollection<WorkoutPlanDay> days)
    {
        var selectedDays = days.Select(day => day.DayOfWeek).ToHashSet();
        if (days.Count != WeekOrder.Length
            || WeekOrder.Any(day => !selectedDays.Contains(day))
            || days.Any(day => !Enum.IsDefined(typeof(DayOfWeek), day.DayOfWeek)))
        {
            throw new ArgumentException("A workout plan must include each weekday exactly once.", nameof(days));
        }

        using var connection = GetConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        connection.Execute(
            "DELETE FROM WorkoutPlanDays WHERE UserId = @UserId",
            new { UserId = userId },
            transaction);

        const string addDayQuery = @"
            INSERT INTO WorkoutPlanDays (UserId, DayOfWeek, IsRestDay)
            VALUES (@UserId, @DayOfWeek, @IsRestDay)";

        const string addExerciseQuery = @"
            INSERT INTO WorkoutPlanExercises (UserId, DayOfWeek, ExerciseId)
            SELECT @UserId, @DayOfWeek, exercise.Id
            FROM Exercises AS exercise
            WHERE exercise.Id = @ExerciseId
              AND (exercise.IsDefault = 1 OR exercise.UserId = @UserId)";

        foreach (var day in days)
        {
            connection.Execute(addDayQuery, new
            {
                UserId = userId,
                DayOfWeek = (int)day.DayOfWeek,
                IsRestDay = day.IsRestDay
            }, transaction);

            if (day.IsRestDay)
                continue;

            foreach (var exerciseId in day.Exercises.Select(exercise => exercise.Id).Distinct())
            {
                var inserted = connection.Execute(addExerciseQuery, new
                {
                    UserId = userId,
                    DayOfWeek = (int)day.DayOfWeek,
                    ExerciseId = exerciseId
                }, transaction);

                if (inserted != 1)
                {
                    throw new InvalidOperationException("An exercise in the workout plan is no longer available to this user.");
                }
            }
        }

        transaction.Commit();
    }

    private sealed class WorkoutPlanDayRow
    {
        public int DayOfWeek { get; set; }
        public bool IsRestDay { get; set; }
    }

    private sealed class WorkoutPlanExerciseRow
    {
        public int DayOfWeek { get; set; }
        public int Id { get; set; }
        public string ExerciseName { get; set; } = string.Empty;
        public string MuscleGroup { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
        public string? UserId { get; set; }
    }
}
