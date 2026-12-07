namespace AIFreelanceWeb.Models
{
    public class ProjectRequirementListItemViewModel
    {
        public int RequirementID { get; set; }

        public int SkillID { get; set; }

        public string SkillName { get; set; } = string.Empty;

        public string? Description { get; set; }
    }
}