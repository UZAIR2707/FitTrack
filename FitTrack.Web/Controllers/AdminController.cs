using FitTrack.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitTrack.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly IAdminStatisticsRepository _statistics;

    public AdminController(IAdminStatisticsRepository statistics) => _statistics = statistics;

    [HttpGet]
    public IActionResult Index() => View(_statistics.GetOverview());
}
