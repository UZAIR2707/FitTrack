namespace FitTrack.Web.Models;

public class AdminDashboardViewModel
{
    public int? TotalRegisteredUsers { get; set; }
    public int? TotalExercises { get; set; }
    public int? TotalWorkoutPlans { get; set; }
    public int? TotalWorkoutLogs { get; set; }
}

public class AdminUserListViewModel
{
    public List<AdminUserRow> Users { get; set; } = new();
}

public class AdminUserRow
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? AccountStatus { get; set; }
    public string? Roles { get; set; }
}
