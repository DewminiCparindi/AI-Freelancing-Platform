namespace AIFreelanceWeb.Models
{
    public class ReviewViewModel
    {
        public int ReviewID { get; set; }

        public int AssignmentID { get; set; }

        public string ProjectTitle { get; set; } = string.Empty;

        public string ReviewerName { get; set; } = string.Empty;

        public string FreelancerName { get; set; } = string.Empty;

        public int Rating { get; set; }

        public string? Comment { get; set; }

        public DateTime? ReviewDate { get; set; }

        public decimal? AverageRating { get; set; }
    }
}