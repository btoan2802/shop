namespace Web.Models
{
    public class Voucher
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty; // Mã voucher (VD: FLYCAM2026, FREESHIP)

        public string Title { get; set; } = string.Empty; // Tiêu đề khuyến mãi

        public string DiscountType { get; set; } = "Amount"; // "Amount" (Tiền mặt), "Percent" (%), "Shipping" (Freeship/Giảm ship), "ShippingPercent" (% ship)

        public decimal DiscountValue { get; set; } // Giá trị giảm (VD: 100000đ, 10%, 30000đ)

        public decimal MinOrderAmount { get; set; } = 0; // Đơn tối thiểu áp dụng

        public decimal? MaxDiscountAmount { get; set; } // Giảm tối đa (chỉ áp dụng cho voucher %)

        public bool IsActive { get; set; } = true;

        public DateTime ExpiryDate { get; set; } = DateTime.Now.AddMonths(1);
    }
}
