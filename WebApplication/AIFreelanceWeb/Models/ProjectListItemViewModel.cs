using System;

namespace AIFreelanceWeb.Models
{
    public class ProjectListItemViewModel
    {
        public int ProjectID { get; set; }

        public string Title { get; set; } = string.Empty;

        public decimal? Budget { get; set; }

        public DateTime? PostedDate { get; set; }

        public DateTime? Deadline { get; set; }

        public string ProjectStatus { get; set; } = string.Empty;
    }
}