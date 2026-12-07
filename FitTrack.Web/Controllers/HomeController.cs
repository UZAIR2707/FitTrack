using System.Diagnostics;
using FitTrack.Web.Models;
using FitTrack.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FitTrack.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IWorkoutPlanRepository _workoutPlanRepository;

        public HomeController(ILogger<HomeController> logger, IWorkoutPlanRepository workoutPlanRepository)
        {
            _logger = logger;
            _workoutPlanRepository = workoutPlanRepository;
        }

        public IActionResult Index()
        {
            return View();
        }

        [Authorize]
        public IActionResult Dashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var today = DateTime.Today.DayOfWeek;
            var todayWorkout = _workoutPlanRepository.GetWeek(userId)
                .FirstOrDefault(day => day.DayOfWeek == today)
                ?? new WorkoutPlanDay { DayOfWeek = today };

            return View(new DashboardViewModel { TodayWorkout = todayWorkout });
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
