using FitTrack.Web.Models;

namespace FitTrack.Web.Repositories;

public interface IWorkoutLogRepository
{
    IReadOnlyList<WorkoutLogSummary> GetHistory(string userId);
    WorkoutLog? Get(int id, string userId);
    int Save(int? id, string userId, WorkoutLogForm form);
    bool Delete(int id, string userId);
    IReadOnlyList<ProgressExercise> GetProgressExercises(string userId);
    IReadOnlyList<ProgressPoint> GetProgress(int exerciseId, string userId);
}
