namespace Web.Models
{
    public class Product
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public decimal Price { get; set; }

        public decimal OldPrice { get; set; }     // Giá gốc

        public string ImageUrl { get; set; }

        public bool IsFeatured { get; set; }       // Nổi bật

        public bool IsInStock { get; set; }        // Còn hàng

        public int Rating { get; set; }            // 5 sao

        public int ReviewCount { get; set; }       // 128 đánh giá

        public int CategoryId { get; set; }

        public Category Category { get; set; }
    }
}