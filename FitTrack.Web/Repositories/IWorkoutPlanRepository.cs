using FitTrack.Web.Models;

namespace FitTrack.Web.Repositories;

public interface IWorkoutPlanRepository
{
    IReadOnlyList<WorkoutPlanDay> GetWeek(string userId);

    void SaveWeek(string userId, IReadOnlyCollection<WorkoutPlanDay> days);
}
