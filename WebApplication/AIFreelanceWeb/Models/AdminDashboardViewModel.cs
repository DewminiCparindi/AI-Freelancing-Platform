namespace AIFreelanceWeb.Models
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalClients { get; set; }
        public int TotalFreelancers { get; set; }
        public int TotalProjects { get; set; }
        public int TotalProposals { get; set; }
        public int TotalAssignments { get; set; }
        public int TotalPayments { get; set; }
        public int TotalReviews { get; set; }
        public int TotalComplaints { get; set; }

        public int ActiveUsers { get; set; }
        public int OpenProjects { get; set; }
        public int PendingProposals { get; set; }
        public int PendingAssignments { get; set; }
        public int CompletedPayments { get; set; }
        public int PendingComplaints { get; set; }

        public decimal TotalCompletedPaymentAmount { get; set; }
        public decimal TotalPendingPaymentAmount { get; set; }
        public decimal AverageReviewRating { get; set; }
        public decimal ComplaintResolutionRate { get; set; }
    }
}