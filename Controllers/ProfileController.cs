using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.Models;

namespace Web.Controllers
{
    public class ProfileController : Controller
    {
        private readonly AppDbContext _context;

        public ProfileController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            int? id = HttpContext.Session.GetInt32("UserId");
            if (id == null) return RedirectToAction("Login", "Account");

            var context = _context;
            var user = context.Users.AsNoTracking().FirstOrDefault(x => x.Id == id);
            if (user == null) return RedirectToAction("Login", "Account");

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateProfile(User model)
        {
            int? currentUserId = HttpContext.Session.GetInt32("UserId");
            if (currentUserId == null) return RedirectToAction("Login", "Account");

            var context = _context;
            var existingUser = context.Users.FirstOrDefault(x => x.Id == currentUserId.Value);
            if (existingUser == null) return RedirectToAction("Login", "Account");

            // Allow editing FullName, Email, Phone, Address, Password BUT DO NOT edit UserName
            existingUser.FullName = model.FullName;
            existingUser.Email = model.Email;
            existingUser.Phone = model.Phone;
            existingUser.Address = model.Address;
            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                existingUser.Password = model.Password;
            }

            context.SaveChanges();
            TempData["Success"] = "Cập nhật thông tin cá nhân thành công!";

            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult Orders()
        {
            int? id = HttpContext.Session.GetInt32("UserId");
            if (id == null) return RedirectToAction("Login", "Account");

            var context = _context;
            var orders = context.Orders
                .AsNoTracking()
                .Where(x => x.UserId == id.Value)
                .OrderByDescending(x => x.OrderDate)
                .ToList();

            var orderIds = orders.Select(o => o.Id).ToList();
            var details = context.OrderDetails
                .AsNoTracking()
                .Where(od => orderIds.Contains(od.OrderId))
                .ToList();

            ViewBag.OrderDetails = details;

            return View(orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CancelOrder(int id)
        {
            int? currentUserId = HttpContext.Session.GetInt32("UserId");
            if (currentUserId == null) return RedirectToAction("Login", "Account");

            var order = _context.Orders.FirstOrDefault(o => o.Id == id && o.UserId == currentUserId.Value);
            if (order == null) return NotFound();

            string status = order.Status ?? "";
            bool isRefundable = status == OrderStatuses.PaidWallet;
            bool canCancel = status == OrderStatuses.Pending || 
                             status == OrderStatuses.PaidWallet || 
                             status == OrderStatuses.PendingBank || 
                             status == OrderStatuses.PendingMoMo;

            if (!canCancel)
            {
                TempData["ErrorMessage"] = "Không thể hủy đơn hàng ở trạng thái hiện tại.";
                return RedirectToAction("Orders");
            }

            // Restore Stock quantity
            var orderDetails = _context.OrderDetails.Where(od => od.OrderId == id).ToList();
            foreach (var detail in orderDetails)
            {
                var product = _context.Products.FirstOrDefault(p => p.Id == detail.ProductId);
                if (product != null)
                {
                    product.StockQuantity += detail.Quantity;
                    if (product.StockQuantity > 0)
                    {
                        product.IsInStock = true;
                    }
                    _context.Products.Update(product);
                }
            }

            // Refund User wallet if applicable
            if (isRefundable)
            {
                var user = _context.Users.FirstOrDefault(u => u.Id == currentUserId.Value);
                if (user != null)
                {
                    user.Balance += order.TotalPrice;
                    _context.Users.Update(user);
                    HttpContext.Session.SetString("Balance", user.Balance.ToString("N0"));
                }
            }

            order.Status = OrderStatuses.Cancelled;
            _context.Orders.Update(order);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Hủy đơn hàng thành công!";
            return RedirectToAction("Orders");
        }
    }
}