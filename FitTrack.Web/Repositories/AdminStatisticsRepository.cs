using Dapper;
using FitTrack.Web.Models;
using Microsoft.Data.SqlClient;

namespace FitTrack.Web.Repositories;

public class AdminStatisticsRepository : IAdminStatisticsRepository
{
    private readonly IConfiguration _configuration;

    public AdminStatisticsRepository(IConfiguration configuration) => _configuration = configuration;

    public AdminDashboardViewModel GetOverview()
    {
        using var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        const string sql = """
            SELECT
                (SELECT COUNT(*) FROM AspNetUsers) AS TotalRegisteredUsers,
                (SELECT COUNT(*) FROM Exercises) AS TotalExercises,
                (SELECT COUNT(DISTINCT UserId) FROM WorkoutPlanDays) AS TotalWorkoutPlans,
                (SELECT COUNT(*) FROM WorkoutLogs) AS TotalWorkoutLogs
            """;
        return connection.QuerySingle<AdminDashboardViewModel>(sql);
    }
}
