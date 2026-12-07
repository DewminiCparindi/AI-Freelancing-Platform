using System;

namespace AIFreelanceWeb.Models
{
    public class AdminComplaintViewModel
    {
        public int ComplaintID { get; set; }

        public int UserID { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string RoleName { get; set; } = string.Empty;

        public int AssignmentID { get; set; }

        public string ProjectTitle { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public DateTime? ComplaintDate { get; set; }

        public string ComplaintStatus { get; set; } = string.Empty;
    }
}