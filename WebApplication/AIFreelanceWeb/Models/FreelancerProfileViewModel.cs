using System.ComponentModel.DataAnnotations;

namespace AIFreelanceWeb.Models
{
    public class FreelancerProfileViewModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Biography { get; set; }

        [Range(typeof(decimal), "0", "99999999.99")]
        [Display(Name = "Hourly Rate")]
        public decimal? HourlyRate { get; set; }

        [Range(0, 80)]
        [Display(Name = "Experience Years")]
        public int? ExperienceYears { get; set; }
    }
}