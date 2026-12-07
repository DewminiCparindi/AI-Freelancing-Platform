using System.ComponentModel.DataAnnotations;

namespace AIFreelanceWeb.Models
{
    public class CreatePaymentViewModel
    {
        [Range(1, int.MaxValue)]
        public int AssignmentID { get; set; }

        [Required]
        [Range(typeof(decimal), "0.01", "9999999999.99")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Select a payment method.")]
        [StringLength(20)]
        public string PaymentMethod { get; set; } = string.Empty;
    }
}