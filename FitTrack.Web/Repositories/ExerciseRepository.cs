using Dapper;
using FitTrack.Web.Models;
using Microsoft.Data.SqlClient;

namespace FitTrack.Web.Repositories
{
    public class ExerciseRepository : IExerciseRepository
    {
        private readonly IConfiguration _configuration;

        public ExerciseRepository(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private SqlConnection GetConnection()
        {
            return new SqlConnection(
                _configuration.GetConnectionString("DefaultConnection"));
        }

        public IEnumerable<Exercise> GetAll(string userId)
        {
            using var connection = GetConnection();

            string query = @"
                SELECT * FROM Exercises
                WHERE IsDefault = 1 OR UserId = @UserId";

            return connection.Query<Exercise>(
                query, new { UserId = userId });
        }

        public Exercise? GetById(int id, string userId)
        {
            using var connection = GetConnection();

            string query = @"
                SELECT * FROM Exercises
                WHERE Id = @Id
                AND (IsDefault = 1 OR UserId = @UserId)";

            return connection.QueryFirstOrDefault<Exercise>(
                query, new { Id = id, UserId = userId });
        }

        public void Add(Exercise exercise, string userId)
        {
            using var connection = GetConnection();

            string query = @"
                INSERT INTO Exercises
                (ExerciseName, MuscleGroup, IsDefault, UserId)
                VALUES (@ExerciseName, @MuscleGroup, 0, @UserId)";

            connection.Execute(query, new
            {
                exercise.ExerciseName,
                exercise.MuscleGroup,
                UserId = userId
            });
        }

        public void Update(Exercise exercise, string userId)
        {
            using var connection = GetConnection();

            string query = @"
                UPDATE Exercises
                SET ExerciseName = @ExerciseName,
                    MuscleGroup = @MuscleGroup
                WHERE Id = @Id
                AND IsDefault = 0
                AND UserId = @UserId";

            connection.Execute(query, new
            {
                exercise.Id,
                exercise.ExerciseName,
                exercise.MuscleGroup,
                UserId = userId
            });
        }

        public bool Delete(int id, string userId)
        {
            using var connection = GetConnection();

            string query = @"
                DELETE FROM Exercises
                WHERE Id = @Id
                AND IsDefault = 0
                AND UserId = @UserId";

            var affectedRows = connection.Execute(query, new
            {
                Id = id,
                UserId = userId
            });

            return affectedRows == 1;
        }
    }
}
