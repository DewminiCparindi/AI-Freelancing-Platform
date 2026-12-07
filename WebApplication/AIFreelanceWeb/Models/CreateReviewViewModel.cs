using System.ComponentModel.DataAnnotations;

namespace AIFreelanceWeb.Models
{
    public class CreateReviewViewModel
    {
        [Range(1, int.MaxValue)]
        public int AssignmentID { get; set; }

        public string ProjectTitle { get; set; } = string.Empty;

        public string FreelancerName { get; set; } = string.Empty;

        [Required]
        [Range(1, 5, ErrorMessage = "Select a rating between 1 and 5.")]
        public int Rating { get; set; }

        [StringLength(1000)]
        public string? Comment { get; set; }
    }
}