using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Web.Models;

namespace Web.Controllers
{
    public class CheckoutController : Controller
    {
        private AppDbContext CreateContext()
        {
            var connectionString = Environment.GetEnvironmentVariable("DefaultConnection");
            if (string.IsNullOrEmpty(connectionString))
            {
                connectionString = "Server=(localdb)\\mssqllocaldb;Database=FlycamStoreDB;Trusted_Connection=True;MultipleActiveResultSets=true";
            }

            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            return new AppDbContext(optionsBuilder.Options);
        }

        private int? GetCurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }

        private List<CartItem> GetUserCart(int userId)
        {
            var key = $"Cart_User_{userId}";
            var cartJson = HttpContext.Session.GetString(key);
            if (string.IsNullOrEmpty(cartJson)) return new List<CartItem>();

            try
            {
                return JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
            }
            catch
            {
                return new List<CartItem>();
            }
        }

        private void ClearUserCart(int userId)
        {
            var key = $"Cart_User_{userId}";
            HttpContext.Session.Remove(key);
            HttpContext.Session.SetInt32("CartCount", 0);
        }

        [HttpGet]
        public IActionResult Index(string? voucherCode)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            using var context = CreateContext();
            var user = context.Users.FirstOrDefault(u => u.Id == userId.Value);
            if (user == null) return RedirectToAction("Login", "Account");

            var cart = GetUserCart(userId.Value);
            if (!cart.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            decimal subTotal = cart.Sum(x => x.Price * x.Quantity);
            decimal discount = 0;

            if (!string.IsNullOrWhiteSpace(voucherCode))
            {
                voucherCode = voucherCode.Trim().ToUpper();
                if (voucherCode == "FLYCAM2026")
                {
                    discount = subTotal * 0.1m; // 10% off
                }
                else if (voucherCode == "DJI100K")
                {
                    discount = 100000m;
                }
            }

            decimal totalAmount = Math.Max(0, subTotal - discount);

            var model = new CheckoutViewModel
            {
                CartItems = cart,
                FullName = user.FullName ?? string.Empty,
                Phone = user.Phone ?? string.Empty,
                Address = user.Address ?? string.Empty,
                UserBalance = user.Balance,
                SubTotal = subTotal,
                DiscountAmount = discount,
                TotalAmount = totalAmount,
                VoucherCode = voucherCode ?? string.Empty,
                PaymentMethod = "Balance"
            };

            return View(model);
        }

        public IActionResult BuyNow(int id)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            using var context = CreateContext();
            var product = context.Products.FirstOrDefault(x => x.Id == id);
            if (product == null) return NotFound();

            var cart = GetUserCart(userId.Value);
            var item = cart.FirstOrDefault(x => x.ProductId == id);
            if (item == null)
            {
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Price = product.Price,
                    ImageUrl = product.ImageUrl,
                    Quantity = 1
                });
            }
            else
            {
                item.Quantity++;
            }

            var key = $"Cart_User_{userId.Value}";
            HttpContext.Session.SetString(key, JsonSerializer.Serialize(cart));
            HttpContext.Session.SetInt32("CartCount", cart.Sum(x => x.Quantity));

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ProcessOrder(CheckoutViewModel model)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            using var context = CreateContext();
            var user = context.Users.FirstOrDefault(u => u.Id == userId.Value);
            if (user == null) return RedirectToAction("Login", "Account");

            var cart = GetUserCart(userId.Value);
            if (!cart.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            // Recalculate totals
            decimal subTotal = cart.Sum(x => x.Price * x.Quantity);
            decimal discount = 0;
            if (!string.IsNullOrWhiteSpace(model.VoucherCode))
            {
                var vCode = model.VoucherCode.Trim().ToUpper();
                if (vCode == "FLYCAM2026") discount = subTotal * 0.1m;
                else if (vCode == "DJI100K") discount = 100000m;
            }
            decimal totalAmount = Math.Max(0, subTotal - discount);

            model.CartItems = cart;
            model.SubTotal = subTotal;
            model.DiscountAmount = discount;
            model.TotalAmount = totalAmount;
            model.UserBalance = user.Balance;

            // Basic validation
            if (string.IsNullOrWhiteSpace(model.FullName) || string.IsNullOrWhiteSpace(model.Phone) || string.IsNullOrWhiteSpace(model.Address))
            {
                model.ErrorMessage = "Vui lòng nhập đầy đủ Họ tên, Số điện thoại và Địa chỉ giao hàng.";
                return View("Index", model);
            }

            string paymentStatus = "Chờ xử lý";

            // Process Payment Method
            if (model.PaymentMethod == "Balance")
            {
                if (user.Balance < totalAmount)
                {
                    model.ErrorMessage = $"Số dư ví của bạn ({user.Balance.ToString("N0")} VNĐ) không đủ để thanh toán đơn hàng ({totalAmount.ToString("N0")} VNĐ). Vui lòng chọn Nạp thêm tiền hoặc chuyển sang Thanh toán Ngân hàng / Ví MoMo.";
                    return View("Index", model);
                }

                // Deduct Balance
                user.Balance -= totalAmount;
                context.Users.Update(user);
                HttpContext.Session.SetString("Balance", user.Balance.ToString("N0"));
                paymentStatus = "Đã thanh toán (Trừ ví tài khoản)";
            }
            else if (model.PaymentMethod == "Bank")
            {
                paymentStatus = "Chờ chuyển khoản VietQR";
            }
            else if (model.PaymentMethod == "MoMo")
            {
                paymentStatus = "Chờ thanh toán qua Ví MoMo";
            }

            // Update user contact info if empty
            if (string.IsNullOrEmpty(user.Phone)) user.Phone = model.Phone;
            if (string.IsNullOrEmpty(user.Address)) user.Address = model.Address;

            // Create Order
            var order = new Order
            {
                UserId = user.Id,
                OrderDate = DateTime.Now,
                TotalPrice = totalAmount,
                Status = paymentStatus
            };
            context.Orders.Add(order);
            context.SaveChanges();

            // Clear User Cart
            ClearUserCart(user.Id);

            // Pass order info to Success view
            TempData["OrderCode"] = $"FS{order.Id:D6}";
            TempData["CustomerName"] = model.FullName;
            TempData["Phone"] = model.Phone;
            TempData["Address"] = model.Address;
            TempData["TotalAmount"] = totalAmount.ToString("N0");
            TempData["PaymentMethod"] = model.PaymentMethod;
            TempData["PaymentStatus"] = paymentStatus;

            return RedirectToAction("Success");
        }

        public IActionResult Success()
        {
            if (TempData["OrderCode"] == null)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }
    }
}
