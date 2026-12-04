using System.Collections.Generic;

namespace AIFreelanceWeb.Models
{
    public class FreelancerSkillsViewModel
    {
        public List<FreelancerSkillItemViewModel> Skills
        {
            get;
            set;
        } = new List<FreelancerSkillItemViewModel>();
    }

    public class FreelancerSkillItemViewModel
    {
        public int SkillID { get; set; }

        public string SkillName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool IsSelected { get; set; }

        public string ProficiencyLevel { get; set; } = "Beginner";
    }
}