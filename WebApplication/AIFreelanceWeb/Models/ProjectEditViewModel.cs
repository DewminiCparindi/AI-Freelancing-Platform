using System.ComponentModel.DataAnnotations;

namespace AIFreelanceWeb.Models
{
    public class ProjectEditViewModel : ProjectFormViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "A valid project ID is required.")]
        public int ProjectID { get; set; }
    }
}