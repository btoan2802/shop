using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Web.Models;

namespace Web.Controllers
{
    public class CartController : Controller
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

        public IActionResult Add(int id)
        {
            var userId = GetCurrentUserId();
            bool isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";

            if (!userId.HasValue)
            {
                if (isAjax)
                {
                    return Json(new { success = false, requireLogin = true, redirectUrl = Url.Action("Login", "Account") });
                }
                return RedirectToAction("Login", "Account");
            }

            using var context = CreateContext();
            var product = context.Products.FirstOrDefault(x => x.Id == id);

            if (product == null)
            {
                if (isAjax) return Json(new { success = false, message = "Sản phẩm không tồn tại" });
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
                item.Quantity++;
            }

            SaveUserCart(cart);

            if (isAjax)
            {
                return Json(new { success = true, cartCount = cart.Sum(x => x.Quantity) });
            }

            return RedirectToAction("Index");
        }

        public IActionResult UpdateQuantity(int id, int change)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var cart = GetUserCart();
            var item = cart.FirstOrDefault(x => x.ProductId == id);

            if (item != null)
            {
                item.Quantity += change;
                if (item.Quantity <= 0)
                {
                    cart.Remove(item);
                }
                SaveUserCart(cart);
            }

            return RedirectToAction("Index");
        }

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
