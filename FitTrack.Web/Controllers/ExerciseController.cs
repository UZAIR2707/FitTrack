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

        public ExerciseController(IExerciseRepository repository)
        {
            _repository = repository;
        }

        public IActionResult Index()
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var exercises = _repository.GetAll(userId);

            return View(exercises);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Exercise exercise)
        {
            if (ModelState.IsValid)
            {
                string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                _repository.Add(exercise, userId);

                return RedirectToAction("Index");
            }

            return View(exercise);
        }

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
        public IActionResult Edit(Exercise exercise)
        {
            if (ModelState.IsValid)
            {
                string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                _repository.Update(exercise, userId);

                return RedirectToAction("Index");
            }

            return View(exercise);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            _repository.Delete(id, userId);

            return RedirectToAction("Index");
        }
    }
}

