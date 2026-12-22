using FitTrack.Web.Models;

namespace FitTrack.Web.Repositories
{
    public interface IExerciseRepository
    {
        IEnumerable<Exercise> GetAll(string userId);
        Exercise? GetById(int id, string userId);
        void Add(Exercise exercise, string userId);
        void Update(Exercise exercise, string userId);
        bool Delete(int id, string userId);
    }
}
