namespace AIFreelanceWeb.Models
{
    public class ProjectDeleteViewModel
    {
        public int ProjectID { get; set; }

        public string Title { get; set; } = string.Empty;

        public string ProjectStatus { get; set; } = string.Empty;

        public int RequirementCount { get; set; }

        public int ProposalCount { get; set; }

        public bool CanDelete =>
            string.Equals(
                ProjectStatus,
                "Open",
                System.StringComparison.OrdinalIgnoreCase)
            && ProposalCount == 0;
    }
}