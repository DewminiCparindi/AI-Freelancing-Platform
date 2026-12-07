namespace AIFreelanceWeb.Models
{
    public class PaymentSummaryViewModel
    {
        public int AssignmentID { get; set; }

        public string ProjectTitle { get; set; } = string.Empty;

        public decimal AgreedAmount { get; set; }

        public decimal TotalPaid { get; set; }

        public decimal OutstandingBalance { get; set; }

        public string PaymentStatus { get; set; } = string.Empty;
    }
}