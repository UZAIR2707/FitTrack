using System.Data;
using Dapper;
using FitTrack.Web.Models;
using Microsoft.Data.SqlClient;

namespace FitTrack.Web.Repositories;

public class WorkoutLogRepository : IWorkoutLogRepository
{
    private readonly IConfiguration _configuration;

    public WorkoutLogRepository(IConfiguration configuration) => _configuration = configuration;

    private SqlConnection GetConnection() => new(_configuration.GetConnectionString("DefaultConnection"));

    public IReadOnlyList<WorkoutLogSummary> GetHistory(string userId)
    {
        using var connection = GetConnection();
        const string sql = """
            SELECT l.Id, l.WorkoutDate, COUNT(DISTINCT e.Id) AS ExerciseCount, COUNT(s.Id) AS SetCount,
                (SELECT STRING_AGG(CAST(e2.ExerciseName AS nvarchar(max)), ', ') WITHIN GROUP (ORDER BY e2.Position)
                 FROM WorkoutLogExercises e2 WHERE e2.WorkoutLogId = l.Id) AS ExerciseNames
            FROM WorkoutLogs l
            LEFT JOIN WorkoutLogExercises e ON e.WorkoutLogId = l.Id
            LEFT JOIN WorkoutSets s ON s.WorkoutLogExerciseId = e.Id
            WHERE l.UserId = @UserId
            GROUP BY l.Id, l.WorkoutDate
            ORDER BY l.WorkoutDate DESC, l.Id DESC
            """;
        return connection.Query<WorkoutLogSummary>(sql, new { UserId = userId }).ToList();
    }

    public WorkoutLog? Get(int id, string userId)
    {
        using var connection = GetConnection();
        var args = new { Id = id, UserId = userId };
        var log = connection.QueryFirstOrDefault<WorkoutLog>(
            "SELECT Id, WorkoutDate FROM WorkoutLogs WHERE Id = @Id AND UserId = @UserId", args);
        if (log == null) return null;

        const string exercises = """
            SELECT e.Id, e.ExerciseId, e.SourceExerciseId, e.ExerciseName, e.MuscleGroup
            FROM WorkoutLogExercises e INNER JOIN WorkoutLogs l ON l.Id = e.WorkoutLogId
            WHERE l.Id = @Id AND l.UserId = @UserId ORDER BY e.Position
            """;
        log.Exercises = connection.Query<WorkoutLogExercise>(exercises, args).ToList();
        const string sets = """
            SELECT s.WorkoutLogExerciseId, s.SetNumber, s.WeightKg, s.Repetitions
            FROM WorkoutSets s INNER JOIN WorkoutLogExercises e ON e.Id = s.WorkoutLogExerciseId
            INNER JOIN WorkoutLogs l ON l.Id = e.WorkoutLogId
            WHERE l.Id = @Id AND l.UserId = @UserId ORDER BY e.Position, s.SetNumber
            """;
        var byExercise = connection.Query<SetRow>(sets, args).ToLookup(s => s.WorkoutLogExerciseId);
        foreach (var exercise in log.Exercises)
            exercise.Sets = byExercise[exercise.Id].Select(s => new WorkoutSet
            {
                SetNumber = s.SetNumber, WeightKg = s.WeightKg, Repetitions = s.Repetitions
            }).ToList();
        return log;
    }

    public int Save(int? id, string userId, WorkoutLogForm form)
    {
        using var connection = GetConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        var logId = id ?? 0;
        var archived = new Dictionary<int, WorkoutLogExercise>();
        if (id.HasValue)
        {
            var updated = connection.Execute("""
                UPDATE WorkoutLogs SET WorkoutDate = @WorkoutDate WHERE Id = @Id AND UserId = @UserId
                """, new { Id = id.Value, UserId = userId, form.WorkoutDate }, transaction);
            if (updated != 1) throw new InvalidOperationException("Workout not found.");
            archived = connection.Query<WorkoutLogExercise>("""
                SELECT Id, ExerciseId, SourceExerciseId, ExerciseName, MuscleGroup
                FROM WorkoutLogExercises WHERE WorkoutLogId = @Id AND ExerciseId IS NULL
                """, new { Id = id.Value }, transaction).ToDictionary(e => e.Id);
            connection.Execute("DELETE FROM WorkoutLogExercises WHERE WorkoutLogId = @Id", new { Id = id.Value }, transaction);
        }
        else
        {
            logId = connection.QuerySingle<int>("""
                INSERT INTO WorkoutLogs (UserId, WorkoutDate) OUTPUT INSERTED.Id VALUES (@UserId, @WorkoutDate)
                """, new { UserId = userId, form.WorkoutDate }, transaction);
        }

        for (var position = 0; position < form.Exercises.Count; position++)
        {
            var input = form.Exercises[position];
            WorkoutLogExercise? exercise;
            if (input.ExerciseId.HasValue)
            {
                exercise = connection.QueryFirstOrDefault<WorkoutLogExercise>("""
                    SELECT Id AS ExerciseId, Id AS SourceExerciseId, ExerciseName, MuscleGroup
                    FROM Exercises WHERE Id = @Id AND (IsDefault = 1 OR UserId = @UserId)
                    """, new { Id = input.ExerciseId.Value, UserId = userId }, transaction);
            }
            else
            {
                exercise = input.LogExerciseId.HasValue && archived.TryGetValue(input.LogExerciseId.Value, out var old)
                    ? old : null;
            }
            if (exercise == null) throw new InvalidOperationException("An exercise is no longer available. Please review your workout.");

            var exerciseRowId = connection.QuerySingle<int>("""
                INSERT INTO WorkoutLogExercises (WorkoutLogId, ExerciseId, SourceExerciseId, ExerciseName, MuscleGroup, Position)
                OUTPUT INSERTED.Id VALUES (@LogId, @ExerciseId, @SourceExerciseId, @ExerciseName, @MuscleGroup, @Position)
                """, new { LogId = logId, exercise.ExerciseId, exercise.SourceExerciseId, exercise.ExerciseName, exercise.MuscleGroup, Position = position }, transaction);
            for (var index = 0; index < input.Sets.Count; index++)
            {
                var set = input.Sets[index];
                connection.Execute("""
                    INSERT INTO WorkoutSets (WorkoutLogExerciseId, SetNumber, WeightKg, Repetitions)
                    VALUES (@ExerciseRowId, @SetNumber, @WeightKg, @Repetitions)
                    """, new { ExerciseRowId = exerciseRowId, SetNumber = index + 1, set.WeightKg, set.Repetitions }, transaction);
            }
            if (!input.ExerciseId.HasValue && input.LogExerciseId.HasValue)
                archived.Remove(input.LogExerciseId.Value);
        }
        transaction.Commit();
        return logId;
    }

    public bool Delete(int id, string userId)
    {
        using var connection = GetConnection();
        return connection.Execute("DELETE FROM WorkoutLogs WHERE Id = @Id AND UserId = @UserId", new { Id = id, UserId = userId }) == 1;
    }

    public IReadOnlyList<ProgressExercise> GetProgressExercises(string userId)
    {
        using var connection = GetConnection();
        return connection.Query<ProgressExercise>("""
            SELECT e.SourceExerciseId AS Id, MAX(e.ExerciseName) AS ExerciseName
            FROM WorkoutLogExercises e INNER JOIN WorkoutLogs l ON l.Id = e.WorkoutLogId
            WHERE l.UserId = @UserId GROUP BY e.SourceExerciseId ORDER BY ExerciseName
            """, new { UserId = userId }).ToList();
    }

    public IReadOnlyList<ProgressPoint> GetProgress(int exerciseId, string userId)
    {
        using var connection = GetConnection();
        return connection.Query<ProgressPoint>("""
            SELECT l.WorkoutDate, MAX(s.WeightKg) AS WeightKg
            FROM WorkoutLogs l INNER JOIN WorkoutLogExercises e ON e.WorkoutLogId = l.Id
            INNER JOIN WorkoutSets s ON s.WorkoutLogExerciseId = e.Id
            WHERE l.UserId = @UserId AND e.SourceExerciseId = @ExerciseId
            GROUP BY l.Id, l.WorkoutDate ORDER BY l.WorkoutDate, l.Id
            """, new { UserId = userId, ExerciseId = exerciseId }).ToList();
    }

    private sealed class SetRow
    {
        public int WorkoutLogExerciseId { get; set; }
        public int SetNumber { get; set; }
        public decimal WeightKg { get; set; }
        public int Repetitions { get; set; }
    }
}
