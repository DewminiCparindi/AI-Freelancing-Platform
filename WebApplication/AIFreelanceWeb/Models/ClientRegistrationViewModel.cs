using System.ComponentModel.DataAnnotations;

namespace AIFreelanceWeb.Models
{
    public class ClientRegistrationViewModel
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(255)]
        public string Email { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please enter a password.")]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please confirm your password.")]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please enter your organization name.")]
        [StringLength(100)]
        public string OrganizationName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please enter your contact number.")]
        [Phone(ErrorMessage = "Please enter a valid contact number.")]
        [StringLength(20)]
        public string ContactNumber { get; set; } = string.Empty;
    }
}
