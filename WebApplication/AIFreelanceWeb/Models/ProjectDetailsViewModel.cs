using System;
using System.Collections.Generic;

namespace AIFreelanceWeb.Models
{
    public class ProjectDetailsViewModel
    {
        public int ProjectID { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public decimal? Budget { get; set; }

        public DateTime? PostedDate { get; set; }

        public DateTime? Deadline { get; set; }

        public string ProjectStatus { get; set; } = string.Empty;
        public List<ProjectRequirementListItemViewModel> Requirements
        { get; set; } = new();
    }
}