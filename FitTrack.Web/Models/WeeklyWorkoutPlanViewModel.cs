using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FitTrack.Web.Models;

public class WeeklyWorkoutPlanViewModel
{
    public List<WorkoutPlanDayInput> Days { get; set; } = new();

    [BindNever]
    public List<Exercise> AvailableExercises { get; set; } = new();
}

public class WorkoutPlanDayInput
{
    public DayOfWeek DayOfWeek { get; set; }

    public bool IsRestDay { get; set; }

    public List<string> MuscleGroups { get; set; } = new();

    public List<int> ExerciseIds { get; set; } = new();
}
