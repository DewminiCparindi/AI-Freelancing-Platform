namespace AIFreelanceWeb.Models
{
    public class AdminReportViewModel
    {
        // User statistics
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int TotalClients { get; set; }
        public int TotalFreelancers { get; set; }

        // Project statistics
        public int TotalProjects { get; set; }
        public int OpenProjects { get; set; }
        public int TotalProposals { get; set; }
        public int PendingProposals { get; set; }

        // Assignment statistics
        public int TotalAssignments { get; set; }
        public int PendingAssignments { get; set; }

        // Payment and financial statistics
        public int TotalPayments { get; set; }
        public int CompletedPayments { get; set; }
        public decimal TotalPaymentAmount { get; set; }
        public decimal CompletedPaymentAmount { get; set; }

        // Review statistics
        public int TotalReviews { get; set; }
        public decimal AverageRating { get; set; }

        // Complaint statistics
        public int TotalComplaints { get; set; }
        public int PendingComplaints { get; set; }
        public int UnderReviewComplaints { get; set; }
        public int ResolvedComplaints { get; set; }

        // Complaint resolution analytics
        public decimal ComplaintResolutionRate { get; set; }
    }
}