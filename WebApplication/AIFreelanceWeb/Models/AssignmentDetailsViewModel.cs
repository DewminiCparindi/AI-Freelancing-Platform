using System;

namespace AIFreelanceWeb.Models
{
    public class AssignmentDetailsViewModel
    {
        public int AssignmentID { get; set; }

        public int ProposalID { get; set; }

        public int ProjectID { get; set; }

        public string ProjectTitle { get; set; } = string.Empty;

        public int FreelancerID { get; set; }

        public string FreelancerName { get; set; } = string.Empty;

        public decimal? AgreedAmount { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public string AssignmentStatus { get; set; } = string.Empty;

        public string PaymentStatus { get; set; } = string.Empty;
    }
}