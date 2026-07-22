namespace Web.Models
{
    public class Product
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public decimal OldPrice { get; set; }     // Giá gốc

        public string ImageUrl { get; set; } = string.Empty;

        public bool IsFeatured { get; set; }       // Nổi bật

        public bool IsInStock { get; set; }        // Trạng thái hiển thị còn hàng

        public int StockQuantity { get; set; } = 10; // Số lượng tồn kho thực tế

        public string? Description { get; set; }    // Mô tả chi tiết

        public string? Specifications { get; set; } // Thông số kỹ thuật tổng hợp

        // Structured Specification fields for clean input & display
        public string? CameraSpec { get; set; }      // Camera (VD: 4K HDR Điện ảnh)

        public string? FlightTimeSpec { get; set; }  // Thời gian bay (VD: ~34 Phút)

        public string? DistanceSpec { get; set; }    // Khoảng cách bay (VD: 18-20 km)

        public string? SensorsSpec { get; set; }     // Cảm biến va chạm (VD: Đa hướng APAS 5.0)

        public string? WeightSpec { get; set; }      // Trọng lượng (VD: Dưới 249 gram)

        public string? WindResistSpec { get; set; }  // Kháng gió (VD: Cấp 5)

        public int Rating { get; set; }            // 5 sao

        public int ReviewCount { get; set; }       // Đánh giá

        public int CategoryId { get; set; }

        public Category? Category { get; set; }
    }
}