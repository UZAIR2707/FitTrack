using System.Security.Claims;
using FitTrack.Web.Models;
using FitTrack.Web.Hubs;
using FitTrack.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace FitTrack.Web.Controllers;

[Authorize]
public class WorkoutLogController : Controller
{
    private readonly IWorkoutLogRepository _logs;
    private readonly IExerciseRepository _exercises;
    private readonly IWorkoutPlanRepository _plans;
    private readonly ILogger<WorkoutLogController> _logger;
    private readonly IHubContext<WorkoutHub> _hub;

    public WorkoutLogController(IWorkoutLogRepository logs, IExerciseRepository exercises, IWorkoutPlanRepository plans, ILogger<WorkoutLogController> logger, IHubContext<WorkoutHub> hub)
    {
        _logs = logs;
        _exercises = exercises;
        _plans = plans;
        _logger = logger;
        _hub = hub;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAjax => string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

    [HttpGet]
    public IActionResult Index() => View(_logs.GetHistory(UserId));

    [HttpGet]
    public IActionResult Details(int id)
    {
        var log = _logs.Get(id, UserId);
        return log == null ? NotFound() : View(log);
    }

    [HttpGet]
    public IActionResult Create(bool unplanned = false)
    {
        var form = new WorkoutLogForm { IsUnplanned = unplanned, Exercises = new() { NewExercise() } };
        return FormView(form, null, null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Create(WorkoutLogForm form) => Save(null, form);

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var log = _logs.Get(id, UserId);
        if (log == null) return NotFound();
        var form = new WorkoutLogForm
        {
            WorkoutDate = log.WorkoutDate,
            Exercises = log.Exercises.Select(e => new WorkoutLogExerciseInput
            {
                ExerciseId = e.ExerciseId, LogExerciseId = e.Id, Sets = e.Sets
            }).ToList()
        };
        return FormView(form, id, log);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Edit(int id, WorkoutLogForm form) => Save(id, form);

    [HttpGet]
    public IActionResult Delete(int id)
    {
        var log = _logs.Get(id, UserId);
        return log == null ? NotFound() : View(log);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!_logs.Delete(id, UserId)) return NotFound();
        await NotifyProgressChanged();
        TempData["WorkoutMessage"] = "Workout deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Progress(int? exerciseId)
    {
        var exercises = _logs.GetProgressExercises(UserId).ToList();
        var selected = exerciseId ?? exercises.FirstOrDefault()?.Id;
        if (selected.HasValue && exercises.All(e => e.Id != selected.Value)) return NotFound();
        return View(new WorkoutProgressViewModel
        {
            Exercises = exercises,
            SelectedExerciseId = selected,
            Points = selected.HasValue ? _logs.GetProgress(selected.Value, UserId).ToList() : new()
        });
    }

    [HttpGet]
    public IActionResult ProgressContent(int? exerciseId)
    {
        var exercises = _logs.GetProgressExercises(UserId).ToList();
        var selected = exercises.Any(e => e.Id == exerciseId) ? exerciseId : exercises.FirstOrDefault()?.Id;
        return PartialView("_ProgressContent", new WorkoutProgressViewModel
        {
            Exercises = exercises,
            SelectedExerciseId = selected,
            Points = selected.HasValue ? _logs.GetProgress(selected.Value, UserId).ToList() : new()
        });
    }

    private async Task NotifyProgressChanged()
    {
        try
        {
            await _hub.Clients.User(UserId).SendAsync("ProgressChanged");
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Could not notify live progress viewers.");
        }
    }

    private static WorkoutLogExerciseInput NewExercise() => new() { Sets = new() { new WorkoutSet() } };

    private WorkoutPlanDay? PlanFor(DateTime date) => _plans.GetWeek(UserId)
        .FirstOrDefault(day => day.DayOfWeek == date.DayOfWeek);

    private static IEnumerable<Exercise> ForPlan(IEnumerable<Exercise> exercises, WorkoutPlanDay? day)
    {
        if (day == null || day.IsRestDay) return Enumerable.Empty<Exercise>();
        var groups = day.MuscleGroups.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return exercises.Where(e => groups.Contains(e.MuscleGroup));
    }

    private static List<Exercise> Choices(IEnumerable<Exercise> library, WorkoutPlanDay? plan,
        WorkoutLog? log, bool all)
    {
        var recordedIds = log?.Exercises.Where(e => e.ExerciseId.HasValue)
            .Select(e => e.ExerciseId!.Value).ToHashSet() ?? new();
        var plannedIds = ForPlan(library, plan).Select(e => e.Id).ToHashSet();
        return library.Where(e => all || plannedIds.Contains(e.Id) || recordedIds.Contains(e.Id))
            .OrderBy(e => e.MuscleGroup).ThenBy(e => e.ExerciseName).ToList();
    }

    [HttpGet]
    public IActionResult ExerciseOptions(DateTime? date, int? id, bool all = false)
    {
        if (!date.HasValue || date.Value.Date < new DateTime(1900, 1, 1) || date.Value.Date > DateTime.Today)
            return BadRequest(new { message = "Choose a valid workout date." });
        var log = id.HasValue ? _logs.Get(id.Value, UserId) : null;
        if (id.HasValue && log == null) return NotFound();
        var plan = PlanFor(date.Value);
        var library = _exercises.GetAll(UserId).ToList();
        var plannedIds = ForPlan(library, plan).Select(e => e.Id).ToHashSet();
        var recordedIds = log?.Exercises.Where(e => e.ExerciseId.HasValue)
            .Select(e => e.ExerciseId!.Value).ToHashSet() ?? new();
        return Json(new
        {
            isRestDay = plan?.IsRestDay == true,
            hasPlan = plan is { IsRestDay: false } && plan.Exercises.Count > 0,
            groups = plan?.MuscleGroups ?? Enumerable.Empty<string>(),
            plannedNames = plan?.Exercises.Select(e => e.ExerciseName) ?? Enumerable.Empty<string>(),
            exercises = Choices(library, plan, log, all).Select(e => new
            {
                id = e.Id, name = e.ExerciseName, group = e.MuscleGroup,
                planned = plannedIds.Contains(e.Id), recorded = recordedIds.Contains(e.Id)
            })
        });
    }

    private IActionResult FormView(WorkoutLogForm form, int? id, WorkoutLog? log, WorkoutPlanDay? plan = null)
    {
        form.SelectedPlan = plan ?? PlanFor(form.WorkoutDate);
        var library = _exercises.GetAll(UserId).ToList();
        form.PlannedExerciseIds = ForPlan(library, form.SelectedPlan).Select(e => e.Id).ToHashSet();
        form.RecordedExerciseIds = log?.Exercises.Where(e => e.ExerciseId.HasValue)
            .Select(e => e.ExerciseId!.Value).ToHashSet() ?? new();
        form.AvailableExercises = Choices(library, form.SelectedPlan, log,
            form.IsUnplanned || form.IncludeOtherExercises);
        form.ArchivedExercises = log?.Exercises.Where(e => e.ExerciseId == null)
            .ToDictionary(e => e.Id, e => e.ExerciseName + " (removed from library)") ?? new();
        ViewData["LogId"] = id;
        return View("Form", form);
    }

    private async Task<IActionResult> Save(int? id, WorkoutLogForm form)
    {
        var log = id.HasValue ? _logs.Get(id.Value, UserId) : null;
        if (id.HasValue && log == null) return NotFound();
        var plan = PlanFor(form.WorkoutDate);
        var available = Choices(_exercises.GetAll(UserId).ToList(), plan, log,
            form.IsUnplanned || form.IncludeOtherExercises).Select(e => e.Id).ToHashSet();
        if (!id.HasValue && !form.IsUnplanned && (plan == null || plan.IsRestDay || plan.Exercises.Count == 0))
            ModelState.AddModelError("", plan?.IsRestDay == true
                ? "This date is a Rest Day. Choose Log an Unplanned Workout to continue."
                : "There is no workout scheduled for this date. Choose Log an Unplanned Workout to continue.");
        var archived = log?.Exercises.Where(e => e.ExerciseId == null).Select(e => e.Id).ToHashSet() ?? new();
        ValidateForm(form, available, archived);
        if (ModelState.IsValid)
        {
            try
            {
                var savedId = _logs.Save(id, UserId, form);
                await NotifyProgressChanged();
                TempData["WorkoutMessage"] = "Workout saved.";
                return IsAjax
                    ? Json(new { success = true, redirectUrl = Url.Action(nameof(Details), new { id = savedId }) })
                    : RedirectToAction(nameof(Details), new { id = savedId });
            }
            catch (InvalidOperationException exception)
            {
                ModelState.AddModelError("", exception.Message);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Could not save workout for {UserId}", UserId);
                ModelState.AddModelError("", "The workout could not be saved. Please try again.");
            }
        }
        if (IsAjax)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Check the entered values." : e.ErrorMessage)
                .Distinct().ToArray();
            return BadRequest(new { success = false, errors });
        }
        return FormView(form, id, log, plan);
    }

    private void ValidateForm(WorkoutLogForm form, HashSet<int> available, HashSet<int> archived)
    {
        if (form.WorkoutDate.Date < new DateTime(1900, 1, 1) || form.WorkoutDate.Date > DateTime.Today)
            ModelState.AddModelError("", "Choose a workout date between 1900 and today.");
        if (form.Exercises == null || form.Exercises.Count is < 1 or > 50)
        {
            ModelState.AddModelError("", "Add between 1 and 50 exercises.");
            return;
        }
        var usedExercises = new HashSet<int>();
        var usedArchived = new HashSet<int>();
        if (form.Exercises.Where(e => e?.Sets != null).Sum(e => e.Sets.Count) > 200)
            ModelState.AddModelError("", "A workout can contain at most 200 sets.");
        foreach (var exercise in form.Exercises)
        {
            if (exercise == null) { ModelState.AddModelError("", "Check the exercise entries."); continue; }
            if (exercise.ExerciseId is int exerciseId)
            {
                if (!available.Contains(exerciseId) || !usedExercises.Add(exerciseId))
                    ModelState.AddModelError("", "Choose each available exercise only once.");
            }
            else if (exercise.LogExerciseId is not int archivedId || !archived.Contains(archivedId) || !usedArchived.Add(archivedId))
                ModelState.AddModelError("", "Choose an available exercise for each entry.");

            if (exercise.Sets == null || exercise.Sets.Count is < 1 or > 50)
            {
                ModelState.AddModelError("", "Add between 1 and 50 sets per exercise.");
                continue;
            }
            foreach (var set in exercise.Sets)
            {
                if (set == null || set.WeightKg < 0 || set.WeightKg > 10000
                    || decimal.Round(set.WeightKg, 2) != set.WeightKg || set.Repetitions is < 1 or > 10000)
                    ModelState.AddModelError("", "Enter a weight from 0 to 10,000 kg (up to 2 decimals) and 1 to 10,000 repetitions for every set.");
            }
        }
    }
}
