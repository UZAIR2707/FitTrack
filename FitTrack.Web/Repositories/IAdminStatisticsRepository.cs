using FitTrack.Web.Models;

namespace FitTrack.Web.Repositories;

public interface IAdminStatisticsRepository
{
    AdminDashboardViewModel GetOverview();
}
