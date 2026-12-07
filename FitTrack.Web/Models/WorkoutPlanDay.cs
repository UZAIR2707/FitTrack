namespace FitTrack.Web.Models;

public class WorkoutPlanDay
{
    public DayOfWeek DayOfWeek { get; set; }

    public bool IsRestDay { get; set; }

    public List<Exercise> Exercises { get; set; } = new();

    public IEnumerable<string> MuscleGroups => Exercises
        .Select(exercise => exercise.MuscleGroup)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .OrderBy(group => group);
}
