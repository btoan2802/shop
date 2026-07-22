using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Web.Models;

namespace Web.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly AppDbContext _context;
        private readonly Web.Services.IEmailService _emailService;

        public CheckoutController(AppDbContext context, Web.Services.IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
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
        public IActionResult Index(string? productVoucherCode, string? shippingVoucherCode)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var context = _context;
            var user = context.Users.FirstOrDefault(u => u.Id == userId.Value);
            if (user == null) return RedirectToAction("Login", "Account");

            ViewBag.AvailableVouchers = context.Vouchers
                .Where(x => x.IsActive && x.ExpiryDate >= DateTime.Now)
                .OrderBy(x => x.MinOrderAmount)
                .ToList();

            var cart = GetUserCart(userId.Value);
            if (!cart.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            decimal subTotal = cart.Sum(x => x.Price * x.Quantity);
            decimal productDiscount = 0;
            decimal shippingDiscount = 0;

            if (!string.IsNullOrWhiteSpace(productVoucherCode))
            {
                productVoucherCode = productVoucherCode.Trim().ToUpper();
                var dbVoucher = context.Vouchers.FirstOrDefault(x => x.Code == productVoucherCode && x.IsActive && x.ExpiryDate >= DateTime.Now);
                if (dbVoucher != null && subTotal >= dbVoucher.MinOrderAmount)
                {
                    if (dbVoucher.DiscountType == "Percent")
                    {
                        productDiscount = subTotal * (dbVoucher.DiscountValue / 100m);
                        if (dbVoucher.MaxDiscountAmount.HasValue && dbVoucher.MaxDiscountAmount.Value > 0)
                        {
                            productDiscount = Math.Min(productDiscount, dbVoucher.MaxDiscountAmount.Value);
                        }
                    }
                    else if (dbVoucher.DiscountType == "Amount")
                    {
                        productDiscount = dbVoucher.DiscountValue;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(shippingVoucherCode))
            {
                shippingVoucherCode = shippingVoucherCode.Trim().ToUpper();
                var dbVoucher = context.Vouchers.FirstOrDefault(x => x.Code == shippingVoucherCode && x.IsActive && x.ExpiryDate >= DateTime.Now);
                if (dbVoucher != null && subTotal >= dbVoucher.MinOrderAmount)
                {
                    // Shipping fee is 0 on load before selecting address, so shipping discount is 0 initially.
                    shippingDiscount = 0;
                }
            }

            decimal discount = productDiscount + shippingDiscount;
            decimal totalAmount = Math.Max(0, subTotal - discount);

            var model = new CheckoutViewModel
            {
                CartItems = cart,
                FullName = user.FullName ?? string.Empty,
                Phone = user.Phone ?? string.Empty,
                Address = string.Empty, // Địa chỉ nhập mới cho từng đơn hàng
                UserBalance = user.Balance,
                SubTotal = subTotal,
                DiscountAmount = discount,
                TotalAmount = totalAmount,
                ProductVoucherCode = productVoucherCode ?? string.Empty,
                ShippingVoucherCode = shippingVoucherCode ?? string.Empty,
                VoucherCode = string.Empty,
                PaymentMethod = "Balance"
            };

            return View(model);
        }

        public IActionResult BuyNow(int id)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("BuyNow", "Checkout", new { id = id }) });
            }

            var context = _context;
            var product = context.Products.FirstOrDefault(x => x.Id == id);
            if (product == null || !product.IsInStock || product.StockQuantity <= 0)
            {
                TempData["ErrorMessage"] = "Sản phẩm này đã hết hàng hoặc không khả dụng.";
                return RedirectToAction("Index", "Product");
            }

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
                if (item.Quantity + 1 > product.StockQuantity)
                {
                    TempData["ErrorMessage"] = $"Không thể mua thêm. Chỉ còn {product.StockQuantity} sản phẩm trong kho.";
                    return RedirectToAction("Index", "Cart");
                }
                item.Quantity++;
            }

            var key = $"Cart_User_{userId.Value}";
            HttpContext.Session.SetString(key, JsonSerializer.Serialize(cart));
            HttpContext.Session.SetInt32("CartCount", cart.Sum(x => x.Quantity));

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ProcessOrder(CheckoutViewModel model)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var context = _context;
            var user = context.Users.FirstOrDefault(u => u.Id == userId.Value);
            if (user == null) return RedirectToAction("Login", "Account");

            var cart = GetUserCart(userId.Value);
            if (!cart.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            decimal subTotal = cart.Sum(x => x.Price * x.Quantity);

            // Stock Validation
            foreach (var item in cart)
            {
                var product = context.Products.AsNoTracking().FirstOrDefault(x => x.Id == item.ProductId);
                if (product == null || !product.IsInStock || product.StockQuantity < item.Quantity)
                {
                    ViewBag.AvailableVouchers = context.Vouchers
                        .Where(x => x.IsActive && x.ExpiryDate >= DateTime.Now)
                        .OrderBy(x => x.MinOrderAmount)
                        .ToList();
                    model.CartItems = cart;
                    model.SubTotal = subTotal;
                    model.UserBalance = user.Balance;
                    model.ErrorMessage = product == null
                        ? "Có sản phẩm trong giỏ hàng không tồn tại."
                        : $"Sản phẩm '{product.Name}' đã hết hàng hoặc không đủ tồn kho (Tồn kho: {product.StockQuantity} chiếc). Vui lòng cập nhật lại giỏ hàng.";
                    return View("Index", model);
                }
            }

            // Validation
            if (string.IsNullOrWhiteSpace(model.FullName) || string.IsNullOrWhiteSpace(model.Phone) ||
                string.IsNullOrWhiteSpace(model.Province) || string.IsNullOrWhiteSpace(model.District) ||
                string.IsNullOrWhiteSpace(model.Ward) || string.IsNullOrWhiteSpace(model.DetailAddress))
            {
                ViewBag.AvailableVouchers = context.Vouchers
                    .Where(x => x.IsActive && x.ExpiryDate >= DateTime.Now)
                    .OrderBy(x => x.MinOrderAmount)
                    .ToList();
                model.CartItems = cart;
                model.SubTotal = subTotal;
                model.UserBalance = user.Balance;
                model.ErrorMessage = "Vui lòng chọn đầy đủ Tỉnh thành, Quận huyện, Phường xã và nhập Địa chỉ chi tiết.";
                return View("Index", model);
            }

            // Calculate shipping fee on server side
            decimal shippingFee = CalculateShippingFee(model.Province, model.District);

            // Recalculate discount
            decimal productDiscount = 0;
            decimal shippingDiscount = 0;

            if (!string.IsNullOrWhiteSpace(model.ProductVoucherCode))
            {
                var pCode = model.ProductVoucherCode.Trim().ToUpper();
                var dbVoucher = context.Vouchers.FirstOrDefault(x => x.Code == pCode && x.IsActive && x.ExpiryDate >= DateTime.Now);
                if (dbVoucher != null && subTotal >= dbVoucher.MinOrderAmount)
                {
                    if (dbVoucher.DiscountType == "Percent")
                    {
                        productDiscount = subTotal * (dbVoucher.DiscountValue / 100m);
                        if (dbVoucher.MaxDiscountAmount.HasValue && dbVoucher.MaxDiscountAmount.Value > 0)
                        {
                            productDiscount = Math.Min(productDiscount, dbVoucher.MaxDiscountAmount.Value);
                        }
                    }
                    else if (dbVoucher.DiscountType == "Amount")
                    {
                        productDiscount = dbVoucher.DiscountValue;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(model.ShippingVoucherCode))
            {
                var sCode = model.ShippingVoucherCode.Trim().ToUpper();
                var dbVoucher = context.Vouchers.FirstOrDefault(x => x.Code == sCode && x.IsActive && x.ExpiryDate >= DateTime.Now);
                if (dbVoucher != null && subTotal >= dbVoucher.MinOrderAmount)
                {
                    if (dbVoucher.DiscountType == "Shipping")
                    {
                        shippingDiscount = Math.Min(shippingFee, dbVoucher.DiscountValue);
                    }
                    else if (dbVoucher.DiscountType == "ShippingPercent")
                    {
                        shippingDiscount = shippingFee * (dbVoucher.DiscountValue / 100m);
                        if (dbVoucher.MaxDiscountAmount.HasValue && dbVoucher.MaxDiscountAmount.Value > 0)
                        {
                            shippingDiscount = Math.Min(shippingDiscount, dbVoucher.MaxDiscountAmount.Value);
                        }
                    }
                }
            }

            decimal discount = productDiscount + shippingDiscount;

            decimal totalAmount = Math.Max(0, subTotal + shippingFee - discount);

            string combinedAddress = $"{model.DetailAddress}, {model.Ward}, {model.District}, {model.Province}";
            model.Address = combinedAddress;
            model.CartItems = cart;
            model.SubTotal = subTotal;
            model.ShippingFee = shippingFee;
            model.DiscountAmount = discount;
            model.TotalAmount = totalAmount;
            model.UserBalance = user.Balance;

            // Set initial order status
            string paymentStatus = OrderStatuses.Pending;

            // Process payment logic depending on chosen method
            if (model.PaymentMethod == PaymentMethods.Balance)
            {
                if (user.Balance < totalAmount)
                {
                    ViewBag.AvailableVouchers = context.Vouchers
                        .Where(x => x.IsActive && x.ExpiryDate >= DateTime.Now)
                        .OrderBy(x => x.MinOrderAmount)
                        .ToList();
                    model.CartItems = cart;
                    model.SubTotal = subTotal;
                    model.UserBalance = user.Balance;
                    model.ErrorMessage = $"Số dư ví của bạn ({user.Balance.ToString("N0")} VNĐ) không đủ để thanh toán đơn hàng ({totalAmount.ToString("N0")} VNĐ). Vui lòng nạp thêm hoặc đổi phương thức thanh toán.";
                    return View("Index", model);
                }

                // Deduct user wallet balance
                user.Balance -= totalAmount;
                context.Users.Update(user);
                HttpContext.Session.SetString("Balance", user.Balance.ToString("N0"));
                paymentStatus = OrderStatuses.PaidWallet;
            }
            else if (model.PaymentMethod == PaymentMethods.Bank)
            {
                paymentStatus = OrderStatuses.PendingBank;
            }
            else if (model.PaymentMethod == PaymentMethods.MoMo)
            {
                paymentStatus = OrderStatuses.PendingMoMo;
            }

            // Create new Order entity
            var order = new Order
            {
                UserId = user.Id,
                ReceiverName = model.FullName,
                ReceiverPhone = model.Phone,
                ShippingAddress = model.Address,
                OrderDate = DateTime.Now,
                TotalPrice = totalAmount,
                Status = paymentStatus
            };
            context.Orders.Add(order);
            context.SaveChanges();

            // Save OrderDetails and deduct stock
            foreach (var item in cart)
            {
                var dbProduct = context.Products.FirstOrDefault(p => p.Id == item.ProductId);
                if (dbProduct != null)
                {
                    // Deduct stock, prevent negative
                    dbProduct.StockQuantity = Math.Max(0, dbProduct.StockQuantity - item.Quantity);
                    if (dbProduct.StockQuantity == 0)
                    {
                        dbProduct.IsInStock = false;
                    }
                    context.Products.Update(dbProduct);

                    // Add OrderDetail
                    var detail = new OrderDetail
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.Price,
                        ProductName = item.ProductName
                    };
                    context.OrderDetails.Add(detail);
                }
            }
            context.SaveChanges();

            // Send email notification (asynchronously in the background)
            var orderDetails = context.OrderDetails.Where(od => od.OrderId == order.Id).ToList();
            Task.Run(() => _emailService.SendOrderConfirmationEmailAsync(user, order, orderDetails));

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
            TempData["ShippingFee"] = shippingFee.ToString("N0");
            TempData["DiscountAmount"] = discount.ToString("N0");

            return RedirectToAction("Success");
        }

        private decimal CalculateShippingFee(string province, string district)
        {
            if (string.IsNullOrWhiteSpace(province)) return 0;

            string p = province.ToLower();
            string d = district.ToLower();

            if (p.Contains("hồ chí minh") || p.Contains("hcm"))
            {
                if (d.Contains("quận 1") || d.Contains("quận 3") || d.Contains("quận 4") || d.Contains("quận 5") || 
                    d.Contains("quận 10") || d.Contains("quận 11") || d.Contains("phú nhuận") || 
                    d.Contains("bình thạnh") || d.Contains("tân bình") || d.Contains("gò vấp"))
                {
                    return 20000m;
                }
                else if (d.Contains("quận 7") || d.Contains("quận 8") || d.Contains("quận 6") || 
                         d.Contains("tân phú") || d.Contains("bình tân") || d.Contains("quận 12") || d.Contains("thủ đức"))
                {
                    return 25000m;
                }
                else
                {
                    return 35000m; // Suburbs (Bình Chánh, Nhà Bè, Hóc Môn, Củ Chi, Cần Giờ)
                }
            }

            // Other provinces
            if (p.Contains("hà nội") || p.Contains("hải phòng") || p.Contains("quảng ninh") || 
                p.Contains("lạng sơn") || p.Contains("bắc giang") || p.Contains("bắc ninh") || 
                p.Contains("thái nguyên") || p.Contains("vĩnh phúc") || p.Contains("hải dương") || 
                p.Contains("hưng yên") || p.Contains("thái bình") || p.Contains("hà nam") || 
                p.Contains("nam định") || p.Contains("ninh bình") || p.Contains("thanh hóa") || 
                p.Contains("nghệ an") || p.Contains("hà tĩnh") || p.Contains("phú thọ") || 
                p.Contains("tuyên quang") || p.Contains("hà giang") || p.Contains("cao bằng") || 
                p.Contains("yên bái") || p.Contains("điện biên") || p.Contains("lai châu") || 
                p.Contains("sơn la") || p.Contains("hòa bình"))
            {
                return 60000m; // Northern
            }

            if (p.Contains("đà nẵng") || p.Contains("thừa thiên huế") || p.Contains("quảng nam") || 
                p.Contains("quảng ngãi") || p.Contains("bình định") || p.Contains("phú yên") || 
                p.Contains("khánh hòa") || p.Contains("ninh thuận") || p.Contains("bình thuận") || 
                p.Contains("quảng bình") || p.Contains("quảng trị"))
            {
                return 50000m; // Central
            }

            if (p.Contains("lâm đồng") || p.Contains("đắk lắk") || p.Contains("đắk nông") || 
                p.Contains("gia lai") || p.Contains("kon tum"))
            {
                return 45000m; // Central Highlands
            }

            if (p.Contains("bình dương") || p.Contains("đồng nai") || p.Contains("long an"))
            {
                return 30000m; // Nearby South
            }

            if (p.Contains("bà rịa") || p.Contains("vũng tàu") || p.Contains("tây ninh") || p.Contains("tiền giang") || p.Contains("bến tre"))
            {
                return 35000m; // Nearby South - tier 2
            }

            return 40000m; // Other Southern / Mekong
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
