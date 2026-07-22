namespace Web.Models
{
    public class ProductAuditLog
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string ActionType { get; set; } = "UPDATE"; // "CREATE", "UPDATE", "DELETE"

        public int UserId { get; set; } // ID nhân viên / admin thao tác

        public string UserName { get; set; } = string.Empty; // Username nhân viên thao tác

        public DateTime ActionDate { get; set; } = DateTime.Now;

        public string Details { get; set; } = string.Empty; // Chi tiết thay đổi
    }
}
