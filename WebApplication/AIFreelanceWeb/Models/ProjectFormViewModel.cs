using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AIFreelanceWeb.Models
{
    public class ProjectFormViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Enter a project title.")]
        [StringLength(255,
            ErrorMessage = "The title cannot exceed 255 characters.")]
        [Display(Name = "Project title")]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000,
            ErrorMessage = "The description cannot exceed 1000 characters.")]
        [DataType(DataType.MultilineText)]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Enter a budget.")]
        [Range(typeof(decimal), "0", "9999999999.99",
            ErrorMessage = "Budget must be between 0 and 9999999999.99.")]
        public decimal? Budget { get; set; }

        [Required(ErrorMessage = "Select a deadline.")]
        [DataType(DataType.Date)]
        public DateTime? Deadline { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (Deadline.HasValue &&
                Deadline.Value.Date < DateTime.Today)
            {
                yield return new ValidationResult(
                    "Deadline must be today or a future date.",
                    new[] { nameof(Deadline) });
            }

            if (Budget.HasValue &&
                decimal.Round(Budget.Value, 2) != Budget.Value)
            {
                yield return new ValidationResult(
                    "Budget cannot have more than two decimal places.",
                    new[] { nameof(Budget) });
            }
        }
    }
}