namespace Web.Models
{
    public class Order
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public string? ReceiverName { get; set; }

        public string? ReceiverPhone { get; set; }

        public string? ShippingAddress { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;

        public decimal TotalPrice { get; set; }

        public string Status { get; set; } = "Chờ xử lý";
    }
}