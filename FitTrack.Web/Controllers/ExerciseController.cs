using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using FitTrack.Web.Models;
using FitTrack.Web.Repositories;

namespace FitTrack.Web.Controllers
{
    [Authorize]
    public class ExerciseController : Controller
    {
        private readonly IExerciseRepository _repository;
        private readonly ILogger<ExerciseController> _logger;

        public ExerciseController(IExerciseRepository repository, ILogger<ExerciseController> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index()
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var exercises = _repository.GetAll(userId);

            return View(exercises);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([Bind("ExerciseName,MuscleGroup")] Exercise exercise)
        {
            if (ModelState.IsValid)
            {
                string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                _repository.Add(exercise, userId);

                return RedirectToAction("Index");
            }

            return View(exercise);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var exercise = _repository.GetById(id, userId);

            if (exercise == null || exercise.IsDefault)
                return NotFound();

            return View(exercise);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, [Bind("ExerciseName,MuscleGroup")] Exercise exercise)
        {
            if (ModelState.IsValid)
            {
                string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                // Check ownership before updating so a modified form cannot change
                // a default exercise or another user's exercise.
                var existingExercise = _repository.GetById(id, userId);
                if (existingExercise == null || existingExercise.IsDefault)
                    return NotFound();

                exercise.Id = id;

                _repository.Update(exercise, userId);

                return RedirectToAction("Index");
            }

            exercise.Id = id;
            return View(exercise);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            try
            {
                var exercise = _repository.GetById(id, userId);
                if (exercise == null || exercise.IsDefault)
                {
                    return IsAjaxRequest()
                        ? NotFound(new { success = false, message = "This custom exercise was not found in your library." })
                        : NotFound();
                }

                if (!_repository.Delete(id, userId))
                {
                    return IsAjaxRequest()
                        ? Conflict(new { success = false, message = "The exercise could not be deleted. Refresh the library and try again." })
                        : NotFound();
                }

                return IsAjaxRequest()
                    ? Ok(new { success = true, message = "Exercise deleted." })
                    : RedirectToAction(nameof(Index));
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to delete exercise {ExerciseId} for user {UserId}.", id, userId);
                if (IsAjaxRequest())
                {
                    return StatusCode(StatusCodes.Status500InternalServerError,
                        new { success = false, message = "The exercise could not be deleted. Please try again." });
                }

                throw;
            }

        }

        private bool IsAjaxRequest() =>
            string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
            || Request.Headers["Accept"].ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
    }
}

