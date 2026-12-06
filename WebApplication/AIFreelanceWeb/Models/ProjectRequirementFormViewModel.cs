using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AIFreelanceWeb.Models
{
    public class ProjectRequirementFormViewModel
    {
        [Range(1, int.MaxValue)]
        public int ProjectID { get; set; }

        [Required(ErrorMessage = "Select a skill.")]
        [Range(1, int.MaxValue,
            ErrorMessage = "Select a valid skill.")]
        [Display(Name = "Required skill")]
        public int? SkillID { get; set; }

        [StringLength(255,
            ErrorMessage = "The description cannot exceed 255 characters.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Requirement description")]
        public string? Description { get; set; }

        [BindNever]
        [ValidateNever]
        public string ProjectTitle { get; set; } = string.Empty;

        [BindNever]
        [ValidateNever]
        public List<SelectListItem> Skills { get; set; } = new();
    }
}