using System.ComponentModel.DataAnnotations;

namespace AIFreelanceWeb.Models
{
    public class ProjectRequirementEditViewModel
        : ProjectRequirementFormViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "A valid requirement ID is required.")]
        public int RequirementID { get; set; }
    }
}