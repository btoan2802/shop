using System.Collections.Generic;
using Web.Models;

namespace Web.Models
{
    public class CheckoutViewModel
    {
        public List<CartItem> CartItems { get; set; } = new List<CartItem>();

        public string FullName { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;
        public string Province { get; set; } = string.Empty;
        public string District { get; set; } = string.Empty;
        public string Ward { get; set; } = string.Empty;
        public string DetailAddress { get; set; } = string.Empty;
        public decimal ShippingFee { get; set; }

        public string Address { get; set; } = string.Empty;

        public string Note { get; set; } = string.Empty;

        public string VoucherCode { get; set; } = string.Empty;
        public string ProductVoucherCode { get; set; } = string.Empty;
        public string ShippingVoucherCode { get; set; } = string.Empty;

        public decimal DiscountAmount { get; set; }

        public decimal SubTotal { get; set; }

        public decimal TotalAmount { get; set; }

        public decimal UserBalance { get; set; }

        public string PaymentMethod { get; set; } = "Balance"; // Default: Account Balance

        public string? ErrorMessage { get; set; }
    }
}
