using Web.Models;

namespace Web.Services
{
    public interface IEmailService
    {
        Task SendOrderConfirmationEmailAsync(User user, Order order, List<OrderDetail> details);
    }

    public class MockEmailService : IEmailService
    {
        public Task SendOrderConfirmationEmailAsync(User user, Order order, List<OrderDetail> details)
        {
            // Simulates email sending by printing structured logs to the console
            Console.WriteLine("=========================================================================");
            Console.WriteLine($"[EMAIL MOCK SERVICE] Gửi Email xác nhận đơn hàng thành công!");
            Console.WriteLine($"Đến: {user.FullName} ({user.Email})");
            Console.WriteLine($"Mã Đơn Hàng: FS{order.Id:D6}");
            Console.WriteLine($"Ngày Đặt: {order.OrderDate:dd/MM/yyyy HH:mm:ss}");
            Console.WriteLine($"Trạng Thái/Thanh Toán: {order.Status}");
            Console.WriteLine($"Tổng Thanh Toán: {order.TotalPrice:N0} VNĐ");
            Console.WriteLine("Chi tiết các mặt hàng:");
            foreach (var item in details)
            {
                Console.WriteLine($"  - {item.ProductName} | Số lượng: {item.Quantity} | Đơn giá: {item.UnitPrice:N0}đ");
            }
            Console.WriteLine("=========================================================================");
            return Task.CompletedTask;
        }
    }
}
