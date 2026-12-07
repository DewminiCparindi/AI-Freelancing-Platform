using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AIFreelanceWeb.Models
{
    public class ProposalFormViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Select a project.")]
        [Range(1, int.MaxValue,
            ErrorMessage = "Invalid project selection.")]
        public int ProjectID { get; set; }

        [Required(ErrorMessage = "Enter your proposed amount.")]
        [Range(typeof(decimal), "0", "9999999999.99",
            ErrorMessage = "Proposed amount must be between 0 and 9999999999.99.")]
        [Display(Name = "Proposed Amount")]
        public decimal? ProposedAmount { get; set; }

        [Required(ErrorMessage = "Enter your proposal description.")]
        [StringLength(1000,
            ErrorMessage = "Proposal description cannot exceed 1000 characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Proposal Description")]
        public string ProposalDescription { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (ProposedAmount.HasValue &&
                decimal.Round(ProposedAmount.Value, 2) != ProposedAmount.Value)
            {
                yield return new ValidationResult(
                    "Proposed amount cannot have more than two decimal places.",
                    new[] { nameof(ProposedAmount) });
            }
        }
    }
}