using FitTrack.Web.Models;
using FitTrack.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FitTrack.Web.Controllers;

[Authorize]
public class WorkoutPlannerController : Controller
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

    private readonly IWorkoutPlanRepository _workoutPlanRepository;
    private readonly IExerciseRepository _exerciseRepository;

    public WorkoutPlannerController(
        IWorkoutPlanRepository workoutPlanRepository,
        IExerciseRepository exerciseRepository)
    {
        _workoutPlanRepository = workoutPlanRepository;
        _exerciseRepository = exerciseRepository;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var availableExercises = GetAvailableExercises(userId);
        var savedDays = _workoutPlanRepository.GetWeek(userId);

        var model = new WeeklyWorkoutPlanViewModel
        {
            AvailableExercises = availableExercises,
            Days = WeekOrder.Select(day =>
            {
                var savedDay = savedDays.FirstOrDefault(item => item.DayOfWeek == day);
                return new WorkoutPlanDayInput
                {
                    DayOfWeek = day,
                    IsRestDay = savedDay?.IsRestDay ?? false,
                    ExerciseIds = savedDay?.Exercises.Select(exercise => exercise.Id).ToList() ?? new List<int>(),
                    MuscleGroups = savedDay?.MuscleGroups.ToList() ?? new List<string>()
                };
            }).ToList()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Save(WeeklyWorkoutPlanViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var availableExercises = GetAvailableExercises(userId);
        var exerciseById = availableExercises.ToDictionary(exercise => exercise.Id);
        var availableGroups = availableExercises
            .Select(exercise => exercise.MuscleGroup)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        model.Days ??= new List<WorkoutPlanDayInput>();
        if (model.Days.Count != WeekOrder.Length
            || model.Days.Select(day => day.DayOfWeek).Distinct().Count() != WeekOrder.Length
            || model.Days.Any(day => !Enum.IsDefined(typeof(DayOfWeek), day.DayOfWeek)))
        {
            ModelState.AddModelError(string.Empty, "The weekly plan must include Monday through Sunday exactly once.");
        }

        foreach (var day in model.Days)
        {
            day.MuscleGroups ??= new List<string>();
            day.ExerciseIds ??= new List<int>();
            day.MuscleGroups = day.MuscleGroups
                .Where(group => !string.IsNullOrWhiteSpace(group))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            day.ExerciseIds = day.ExerciseIds.Distinct().ToList();

            if (!Enum.IsDefined(typeof(DayOfWeek), day.DayOfWeek))
                continue;

            if (day.IsRestDay)
            {
                if (day.MuscleGroups.Count > 0 || day.ExerciseIds.Count > 0)
                {
                    ModelState.AddModelError(string.Empty, $"Clear the muscle groups and exercises for {day.DayOfWeek} before marking it as a rest day.");
                }
                continue;
            }

            // An empty day is intentionally unplanned. It differs from an explicit rest day.
            if (day.MuscleGroups.Count == 0 && day.ExerciseIds.Count == 0)
                continue;

            if (day.MuscleGroups.Count == 0 || day.ExerciseIds.Count == 0)
            {
                ModelState.AddModelError(string.Empty, $"For {day.DayOfWeek}, choose at least one muscle group and an exercise, or leave the day unplanned.");
                continue;
            }

            if (day.MuscleGroups.Any(group => !availableGroups.Contains(group)))
            {
                ModelState.AddModelError(string.Empty, $"One or more selected muscle groups for {day.DayOfWeek} are not available in your Exercise Library.");
            }

            var selectedExercises = new List<Exercise>();
            foreach (var exerciseId in day.ExerciseIds)
            {
                if (exerciseById.TryGetValue(exerciseId, out var exercise))
                    selectedExercises.Add(exercise);
                else
                    ModelState.AddModelError(string.Empty, $"An exercise selected for {day.DayOfWeek} is not available in your Exercise Library.");
            }

            var selectedGroups = day.MuscleGroups.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var groupsWithExercises = selectedExercises
                .Select(exercise => exercise.MuscleGroup)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (selectedExercises.Any(exercise => !selectedGroups.Contains(exercise.MuscleGroup))
                || !selectedGroups.SetEquals(groupsWithExercises))
            {
                ModelState.AddModelError(string.Empty, $"For {day.DayOfWeek}, select exercises that match every selected muscle group.");
            }
        }

        if (!ModelState.IsValid)
        {
            model.AvailableExercises = availableExercises;
            model.Days = WeekOrder.Select(day =>
                model.Days.FirstOrDefault(item => item.DayOfWeek == day)
                ?? new WorkoutPlanDayInput { DayOfWeek = day }).ToList();
            return View("Index", model);
        }

        var planDays = model.Days.Select(day => new WorkoutPlanDay
        {
            DayOfWeek = day.DayOfWeek,
            IsRestDay = day.IsRestDay,
            Exercises = day.IsRestDay
                ? new List<Exercise>()
                : day.ExerciseIds.Select(id => exerciseById[id]).ToList()
        }).ToList();

        _workoutPlanRepository.SaveWeek(userId, planDays);
        TempData["WorkoutPlanMessage"] = "Your weekly workout plan has been saved.";
        return RedirectToAction(nameof(Index));
    }

    private List<Exercise> GetAvailableExercises(string userId) => _exerciseRepository
        .GetAll(userId)
        .OrderBy(exercise => exercise.MuscleGroup)
        .ThenBy(exercise => exercise.ExerciseName)
        .ToList();
}
