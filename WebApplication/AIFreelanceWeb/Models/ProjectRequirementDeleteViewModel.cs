namespace AIFreelanceWeb.Models
{
    public class ProjectRequirementDeleteViewModel
    {
        public int RequirementID { get; set; }

        public int ProjectID { get; set; }

        public string ProjectTitle { get; set; } = string.Empty;

        public string SkillName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string ProjectStatus { get; set; } = string.Empty;

        public bool CanDelete =>
            string.Equals(
                ProjectStatus,
                "Open",
                System.StringComparison.OrdinalIgnoreCase);
    }
}