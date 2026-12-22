using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FitTrack.Web.Models;

public class WorkoutLog
{
    public int Id { get; set; }
    public DateTime WorkoutDate { get; set; }
    public List<WorkoutLogExercise> Exercises { get; set; } = new();
}

public class WorkoutLogExercise
{
    public int Id { get; set; }
    public int? ExerciseId { get; set; }
    public int SourceExerciseId { get; set; }
    public string ExerciseName { get; set; } = string.Empty;
    public string MuscleGroup { get; set; } = string.Empty;
    public List<WorkoutSet> Sets { get; set; } = new();
}

public class WorkoutLogSummary
{
    public int Id { get; set; }
    public DateTime WorkoutDate { get; set; }
    public int ExerciseCount { get; set; }
    public int SetCount { get; set; }
    public string? ExerciseNames { get; set; }
}

public class WorkoutSet
{
    public int SetNumber { get; set; }
    [BindRequired]
    public decimal WeightKg { get; set; }
    [BindRequired]
    public int Repetitions { get; set; }
}

public class WorkoutLogForm
{
    [BindRequired]
    public DateTime WorkoutDate { get; set; } = DateTime.Today;
    public bool IsUnplanned { get; set; }
    public bool IncludeOtherExercises { get; set; }
    public List<WorkoutLogExerciseInput> Exercises { get; set; } = new();

    [BindNever]
    public WorkoutPlanDay? SelectedPlan { get; set; }

    [BindNever]
    public HashSet<int> PlannedExerciseIds { get; set; } = new();

    [BindNever]
    public HashSet<int> RecordedExerciseIds { get; set; } = new();

    [BindNever]
    public List<Exercise> AvailableExercises { get; set; } = new();

    [BindNever]
    public Dictionary<int, string> ArchivedExercises { get; set; } = new();
}

public class WorkoutLogExerciseInput
{
    public int? ExerciseId { get; set; }
    public int? LogExerciseId { get; set; }
    public List<WorkoutSet> Sets { get; set; } = new();
}

public class WorkoutExerciseEditor
{
    public int Index { get; set; }
    public WorkoutLogExerciseInput Input { get; set; } = new();
    public List<Exercise> AvailableExercises { get; set; } = new();
    public Dictionary<int, string> ArchivedExercises { get; set; } = new();
    public HashSet<int> PlannedIds { get; set; } = new();
    public HashSet<int> RecordedIds { get; set; } = new();
}

public class WorkoutProgressViewModel
{
    public List<ProgressExercise> Exercises { get; set; } = new();
    public int? SelectedExerciseId { get; set; }
    public List<ProgressPoint> Points { get; set; } = new();
}

public class ProgressExercise
{
    public int Id { get; set; }
    public string ExerciseName { get; set; } = string.Empty;
}

public class ProgressPoint
{
    public DateTime WorkoutDate { get; set; }
    public decimal WeightKg { get; set; }
}
