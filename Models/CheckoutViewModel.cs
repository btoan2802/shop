using System.Collections.Generic;
using Web.Models;

namespace Web.Models
{
    public class CheckoutViewModel
    {
        public List<CartItem> CartItems { get; set; } = new List<CartItem>();

        public string FullName { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string Note { get; set; } = string.Empty;

        public string VoucherCode { get; set; } = string.Empty;

        public decimal DiscountAmount { get; set; }

        public decimal SubTotal { get; set; }

        public decimal TotalAmount { get; set; }

        public decimal UserBalance { get; set; }

        public string PaymentMethod { get; set; } = "Balance"; // Default: Account Balance

        public string? ErrorMessage { get; set; }
    }
}
