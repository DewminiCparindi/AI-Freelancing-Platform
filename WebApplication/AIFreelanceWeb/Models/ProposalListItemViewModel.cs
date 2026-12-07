using System;

namespace AIFreelanceWeb.Models
{
    public class ProposalListItemViewModel
    {
        public int ProposalID { get; set; }

        public int ProjectID { get; set; }

        public string ProjectTitle { get; set; } = string.Empty;

        public int FreelancerID { get; set; }

        public string FreelancerName { get; set; } = string.Empty;

        public decimal? ProposedAmount { get; set; }

        public string? ProposalDescription { get; set; }

        public DateTime? SubmittedDate { get; set; }

        public string ProposalStatus { get; set; } = string.Empty;
    }
}