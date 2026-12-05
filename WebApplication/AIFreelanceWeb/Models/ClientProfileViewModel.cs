using System.ComponentModel.DataAnnotations;

namespace AIFreelanceWeb.Models
{
    public class ClientProfileViewModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email.")]
        [StringLength(255)]
        public string Email { get; set; } = string.Empty;


        [Required(ErrorMessage = "Organization name is required.")]
        [StringLength(100)]
        public string OrganizationName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Contact number is required.")]
        [Phone(ErrorMessage = "Enter a valid contact number.")]
        [StringLength(20)]
        public string ContactNumber { get; set; } = string.Empty;
    }
}