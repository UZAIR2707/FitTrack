using System.ComponentModel.DataAnnotations;
namespace FitTrack.Web.Models
{
    public class Exercise
    {
        public int Id { get; set; }

        [Required]
        public string ExerciseName { get; set; } = string.Empty;

        [Required]
        public string MuscleGroup { get; set; } = string.Empty;

        public bool IsDefault { get; set; }

        public string? UserId { get; set; }
    }
}
