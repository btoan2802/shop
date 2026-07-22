using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Web.Models;

namespace Web.Controllers
{
    public class CartController : Controller
    {
        private readonly AppDbContext _context;

        public CartController(AppDbContext context)
        {
            _context = context;
        }

        private int? GetCurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }

        private string GetCartSessionKey()
        {
            var userId = GetCurrentUserId();
            return userId.HasValue ? $"Cart_User_{userId.Value}" : string.Empty;
        }

        private List<CartItem> GetUserCart()
        {
            var key = GetCartSessionKey();
            if (string.IsNullOrEmpty(key)) return new List<CartItem>();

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

        private void SaveUserCart(List<CartItem> cart)
        {
            var key = GetCartSessionKey();
            if (string.IsNullOrEmpty(key)) return;

            HttpContext.Session.SetString(key, JsonSerializer.Serialize(cart));
            int totalCount = cart.Sum(x => x.Quantity);
            HttpContext.Session.SetInt32("CartCount", totalCount);
        }

        public IActionResult Index()
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Account");
            }

            var cart = GetUserCart();
            HttpContext.Session.SetInt32("CartCount", cart.Sum(x => x.Quantity));
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Add(int id)
        {
            var userId = GetCurrentUserId();
            bool isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";

            if (!userId.HasValue)
            {
                string? referer = Request.Headers["Referer"];
                string returnUrl = !string.IsNullOrEmpty(referer) ? referer : Url.Action("Index", "Home")!;
                if (isAjax)
                {
                    return Json(new { success = false, requireLogin = true, redirectUrl = Url.Action("Login", "Account", new { returnUrl = returnUrl }) });
                }
                return RedirectToAction("Login", "Account", new { returnUrl = returnUrl });
            }

            var context = _context;
            var product = context.Products.FirstOrDefault(x => x.Id == id);

            if (product == null || !product.IsInStock || product.StockQuantity <= 0)
            {
                string msg = product == null ? "Sản phẩm không tồn tại" : "Sản phẩm đã hết hàng";
                if (isAjax) return Json(new { success = false, message = msg });
                return NotFound();
            }

            var cart = GetUserCart();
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
                    if (isAjax) return Json(new { success = false, message = $"Không thể mua thêm. Chỉ còn {product.StockQuantity} sản phẩm trong kho." });
                    TempData["ErrorMessage"] = $"Không thể mua thêm. Chỉ còn {product.StockQuantity} sản phẩm trong kho.";
                    return RedirectToAction("Index");
                }
                item.Quantity++;
            }

            SaveUserCart(cart);

            if (isAjax)
            {
                return Json(new { success = true, cartCount = cart.Sum(x => x.Quantity) });
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateQuantity(int id, int change)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var cart = GetUserCart();
            var item = cart.FirstOrDefault(x => x.ProductId == id);

            if (item != null)
            {
                var product = _context.Products.AsNoTracking().FirstOrDefault(x => x.Id == id);
                if (product != null && change > 0 && item.Quantity + change > product.StockQuantity)
                {
                    TempData["ErrorMessage"] = $"Không thể tăng số lượng. Chỉ còn {product.StockQuantity} sản phẩm trong kho.";
                    return RedirectToAction("Index");
                }

                item.Quantity += change;
                if (item.Quantity <= 0)
                {
                    cart.Remove(item);
                }
                SaveUserCart(cart);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int id)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var cart = GetUserCart();
            var item = cart.FirstOrDefault(x => x.ProductId == id);

            if (item != null)
            {
                cart.Remove(item);
                SaveUserCart(cart);
            }

            return RedirectToAction("Index");
        }
    }
}
