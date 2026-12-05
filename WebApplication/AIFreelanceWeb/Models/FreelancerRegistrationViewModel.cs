using System.ComponentModel.DataAnnotations;

namespace AIFreelanceWeb.Models
{
    public class FreelancerRegistrationViewModel
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(255)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Biography { get; set; }

        [Range(typeof(decimal), "0", "99999999.99")]
        public decimal? HourlyRate { get; set; }

        [Range(0, 80)]
        public int? ExperienceYears { get; set; }
    }
}