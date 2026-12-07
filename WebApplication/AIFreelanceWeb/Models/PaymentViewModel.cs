using System.ComponentModel.DataAnnotations;

namespace AIFreelanceWeb.Models
{
    public class PaymentViewModel
    {
        public int PaymentID { get; set; }

        public int AssignmentID { get; set; }

        [Required]
        [Range(typeof(decimal), "0.01", "9999999999.99")]
        public decimal Amount { get; set; }

        public DateTime PaymentDate { get; set; }

        public string PaymentMethod { get; set; } = string.Empty;

        public string PaymentStatus { get; set; } = string.Empty;

        public string TransactionReference { get; set; } = string.Empty;
    }
}