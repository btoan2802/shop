using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.Models;

namespace Web.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public AdminController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private bool IsAdmin()
        {
            int? roleId = HttpContext.Session.GetInt32("RoleId");
            return roleId == 1; // Strict Admin
        }

        private bool IsAdminOrEmployee()
        {
            int? roleId = HttpContext.Session.GetInt32("RoleId");
            return roleId == 1 || roleId == 2; // Admin (1) or Employee (2)
        }

        public IActionResult Index()
        {
            if (!IsAdminOrEmployee()) return RedirectToAction("Index", "Home");

            ViewBag.TotalUsers = _context.Users.AsNoTracking().Count();
            ViewBag.TotalProducts = _context.Products.AsNoTracking().Count();
            ViewBag.TotalOrders = _context.Orders.AsNoTracking().Count();

            // Revenue Analytics Calculations (Ngày/Tuần/Tháng/Năm)
            DateTime now = DateTime.Now;
            DateTime today = now.Date;
            DateTime startOfWeek = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
            DateTime startOfMonth = new DateTime(now.Year, now.Month, 1);
            DateTime startOfYear = new DateTime(now.Year, 1, 1);

            var query = _context.Orders.Where(o => !o.Status.Contains("Đã hủy"));

            ViewBag.RevenueToday = query.Where(o => o.OrderDate >= today).Sum(o => (decimal?)o.TotalPrice) ?? 0m;
            ViewBag.RevenueWeek = query.Where(o => o.OrderDate >= startOfWeek).Sum(o => (decimal?)o.TotalPrice) ?? 0m;
            ViewBag.RevenueMonth = query.Where(o => o.OrderDate >= startOfMonth).Sum(o => (decimal?)o.TotalPrice) ?? 0m;
            ViewBag.RevenueYear = query.Where(o => o.OrderDate >= startOfYear).Sum(o => (decimal?)o.TotalPrice) ?? 0m;
            ViewBag.TotalRevenue = query.Sum(o => (decimal?)o.TotalPrice) ?? 0m;

            // 1. Monthly revenue data for Chart.js
            var monthlyRevenue = new decimal[12];
            var currentYear = now.Year;
            var ordersThisYear = _context.Orders
                .AsNoTracking()
                .Where(o => !o.Status.Contains("Đã hủy") && o.OrderDate.Year == currentYear)
                .Select(o => new { o.OrderDate.Month, o.TotalPrice })
                .ToList();

            foreach (var order in ordersThisYear)
            {
                monthlyRevenue[order.Month - 1] += order.TotalPrice;
            }
            ViewBag.MonthlyRevenueData = monthlyRevenue;

            // 2. Top 5 best selling products for Chart.js
            var topProducts = _context.OrderDetails
                .AsNoTracking()
                .GroupBy(od => new { od.ProductId, od.ProductName })
                .Select(g => new
                {
                    ProductName = g.Key.ProductName,
                    TotalQty = g.Sum(od => od.Quantity)
                })
                .OrderByDescending(x => x.TotalQty)
                .Take(5)
                .ToList();

            ViewBag.TopProductNames = topProducts.Select(x => x.ProductName).ToList();
            ViewBag.TopProductQuantities = topProducts.Select(x => x.TotalQty).ToList();

            return View();
        }

        #region Users Management

        public IActionResult Users()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var users = _context.Users
                .AsNoTracking()
                .Include(x => x.Role)
                .OrderBy(x => x.Id)
                .ToList();

            return View(users);
        }

        public IActionResult AddBalance(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var user = _context.Users.Find(id);
            if (user == null) return NotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddBalance(int id, decimal amount)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var user = _context.Users.Find(id);
            if (user == null) return NotFound();

            user.Balance += amount;
            _context.SaveChanges();

            int? currentUserId = HttpContext.Session.GetInt32("UserId");
            if (currentUserId.HasValue && currentUserId.Value == id)
            {
                HttpContext.Session.SetString("Balance", user.Balance.ToString("N0"));
            }

            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleActive(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var user = _context.Users.Find(id);
            if (user == null) return NotFound();

            user.IsActive = !user.IsActive;
            _context.SaveChanges();

            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteUser(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var user = _context.Users.Find(id);
            if (user == null) return NotFound();

            _context.Users.Remove(user);
            _context.SaveChanges();

            return RedirectToAction(nameof(Users));
        }

        public IActionResult EditUser(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var user = _context.Users.Find(id);
            if (user == null) return NotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditUser(User model)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            _context.Users.Update(model);
            _context.SaveChanges();

            return RedirectToAction(nameof(Users));
        }

        #endregion

        #region Products Management (With Pagination & File Upload)

        public IActionResult Products(int page = 1)
        {
            if (!IsAdminOrEmployee()) return RedirectToAction("Index", "Home");

            int pageSize = 10;
            if (page < 1) page = 1;

            int totalItems = _context.Products.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (totalPages < 1) totalPages = 1;

            var products = _context.Products
                .Include(x => x.Category)
                .OrderBy(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(products);
        }

        public IActionResult CreateProduct()
        {
            if (!IsAdminOrEmployee()) return RedirectToAction("Index", "Home");

            ViewBag.Categories = _context.Categories.ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateProduct(Product model, IFormFile? imageFile)
        {
            if (!IsAdminOrEmployee()) return RedirectToAction("Index", "Home");

            ModelState.Remove("Category");

            // Validation rule: Cannot set IsInStock = true if StockQuantity <= 0
            if (model.StockQuantity <= 0 && model.IsInStock)
            {
                ViewBag.Error = "Không thể bật 'Còn hàng' khi số lượng kho bằng 0. Vui lòng nhập số lượng kho > 0 hoặc bỏ chọn 'Còn hàng'.";
                ViewBag.Categories = _context.Categories.AsNoTracking().ToList();
                return View(model);
            }

            // Handle file upload if provided
            if (imageFile != null && imageFile.Length > 0)
            {
                string ext = Path.GetExtension(imageFile.FileName).ToLower();
                string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
                if (!allowedExtensions.Contains(ext))
                {
                    ViewBag.Error = "Định dạng ảnh không hợp lệ. Chỉ cho phép các định dạng: .jpg, .jpeg, .png, .webp";
                    ViewBag.Categories = _context.Categories.AsNoTracking().ToList();
                    return View(model);
                }

                string uploadsFolder = Path.Combine(_env.WebRootPath, "images", "products");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                string uniqueFileName = $"{Guid.NewGuid()}{ext}";
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    imageFile.CopyTo(fileStream);
                }

                model.ImageUrl = $"/images/products/{uniqueFileName}";
            }
            else if (string.IsNullOrWhiteSpace(model.ImageUrl))
            {
                model.ImageUrl = "/images/products/flycam1.png";
            }

            _context.Products.Add(model);
            _context.SaveChanges();

            // Insert Product Audit Log with Employee/Admin ID & Username
            int currentUserId = HttpContext.Session.GetInt32("UserId") ?? 0;
            string currentUserName = HttpContext.Session.GetString("UserName") ?? "System";
            _context.ProductAuditLogs.Add(new ProductAuditLog
            {
                ProductId = model.Id,
                ProductName = model.Name,
                ActionType = "CREATE",
                UserId = currentUserId,
                UserName = currentUserName,
                ActionDate = DateTime.Now,
                Details = $"Thêm mới sản phẩm '{model.Name}', Giá: {model.Price:N0} VNĐ, Kho: {model.StockQuantity} chiếc"
            });
            _context.SaveChanges();

            return RedirectToAction(nameof(Products));
        }

        public IActionResult EditProduct(int id)
        {
            if (!IsAdminOrEmployee()) return RedirectToAction("Index", "Home");

            var product = _context.Products.Find(id);
            if (product == null) return NotFound();

            ViewBag.Categories = _context.Categories.ToList();
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditProduct(Product model, IFormFile? imageFile)
        {
            if (!IsAdminOrEmployee()) return RedirectToAction("Index", "Home");

            ModelState.Remove("Category");

            // Validation rule: Cannot set IsInStock = true if StockQuantity <= 0
            if (model.StockQuantity <= 0 && model.IsInStock)
            {
                ViewBag.Error = "Không thể bật 'Còn hàng' khi số lượng kho bằng 0. Vui lòng nhập số lượng kho > 0 hoặc bỏ chọn 'Còn hàng'.";
                ViewBag.Categories = _context.Categories.AsNoTracking().ToList();
                return View(model);
            }

            var existingProduct = _context.Products.Find(model.Id);
            if (existingProduct == null) return NotFound();

            // Handle file upload if provided
            if (imageFile != null && imageFile.Length > 0)
            {
                string ext = Path.GetExtension(imageFile.FileName).ToLower();
                string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
                if (!allowedExtensions.Contains(ext))
                {
                    ViewBag.Error = "Định dạng ảnh không hợp lệ. Chỉ cho phép các định dạng: .jpg, .jpeg, .png, .webp";
                    ViewBag.Categories = _context.Categories.AsNoTracking().ToList();
                    return View(model);
                }

                string uploadsFolder = Path.Combine(_env.WebRootPath, "images", "products");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                string uniqueFileName = $"{Guid.NewGuid()}{ext}";
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    imageFile.CopyTo(fileStream);
                }

                existingProduct.ImageUrl = $"/images/products/{uniqueFileName}";
            }
            else if (!string.IsNullOrWhiteSpace(model.ImageUrl))
            {
                existingProduct.ImageUrl = model.ImageUrl;
            }

            existingProduct.Name = model.Name;
            existingProduct.Price = model.Price;
            existingProduct.OldPrice = model.OldPrice;
            existingProduct.CategoryId = model.CategoryId;
            existingProduct.IsFeatured = model.IsFeatured;
            existingProduct.IsInStock = model.IsInStock;
            existingProduct.StockQuantity = model.StockQuantity;
            existingProduct.Description = model.Description;
            existingProduct.Specifications = model.Specifications;

            // Structured Specs
            existingProduct.CameraSpec = model.CameraSpec;
            existingProduct.FlightTimeSpec = model.FlightTimeSpec;
            existingProduct.DistanceSpec = model.DistanceSpec;
            existingProduct.SensorsSpec = model.SensorsSpec;
            existingProduct.WeightSpec = model.WeightSpec;
            existingProduct.WindResistSpec = model.WindResistSpec;

            _context.SaveChanges();

            // Insert Product Audit Log with Employee/Admin ID & Username
            int currentUserId = HttpContext.Session.GetInt32("UserId") ?? 0;
            string currentUserName = HttpContext.Session.GetString("UserName") ?? "System";
            _context.ProductAuditLogs.Add(new ProductAuditLog
            {
                ProductId = existingProduct.Id,
                ProductName = existingProduct.Name,
                ActionType = "UPDATE",
                UserId = currentUserId,
                UserName = currentUserName,
                ActionDate = DateTime.Now,
                Details = $"Cập nhật sản phẩm #{existingProduct.Id} ({existingProduct.Name}): Giá={existingProduct.Price:N0}đ, Kho={existingProduct.StockQuantity}, CònHàng={existingProduct.IsInStock}"
            });
            _context.SaveChanges();

            return RedirectToAction(nameof(Products));
        }

        #region Product Audit Logs (Admin Only)

        public IActionResult ProductLogs()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var logs = _context.ProductAuditLogs.AsNoTracking().OrderByDescending(x => x.Id).ToList();
            return View(logs);
        }

        #endregion

        #region Voucher Management (Admin Only)

        public IActionResult Vouchers()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var vouchers = _context.Vouchers.AsNoTracking().OrderByDescending(x => x.Id).ToList();
            return View(vouchers);
        }

        public IActionResult CreateVoucher()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateVoucher(Voucher model)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            if (string.IsNullOrWhiteSpace(model.Code))
            {
                ViewBag.Error = "Vui lòng nhập mã Voucher";
                return View(model);
            }

            model.Code = model.Code.Trim().ToUpper();
            _context.Vouchers.Add(model);
            _context.SaveChanges();

            return RedirectToAction(nameof(Vouchers));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteVoucher(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var v = _context.Vouchers.Find(id);
            if (v != null)
            {
                _context.Vouchers.Remove(v);
                _context.SaveChanges();
            }

            return RedirectToAction(nameof(Vouchers));
        }

        #endregion

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteProduct(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var product = _context.Products.Find(id);
            if (product == null) return NotFound();

            _context.Products.Remove(product);
            _context.SaveChanges();

            return RedirectToAction(nameof(Products));
        }

        #endregion

        #region Category Management (Admin)

        public IActionResult Categories()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var categories = _context.Categories
                .AsNoTracking()
                .Include(c => c.Products)
                .OrderBy(c => c.Id)
                .ToList();

            return View(categories);
        }

        public IActionResult CreateCategory()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateCategory(Category model)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            if (string.IsNullOrWhiteSpace(model.Name))
            {
                ViewBag.Error = "Tên danh mục không được để trống";
                return View(model);
            }

            _context.Categories.Add(model);
            _context.SaveChanges();

            return RedirectToAction(nameof(Categories));
        }

        public IActionResult EditCategory(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var category = _context.Categories.Find(id);
            if (category == null) return NotFound();

            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditCategory(Category model)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            if (string.IsNullOrWhiteSpace(model.Name))
            {
                ViewBag.Error = "Tên danh mục không được để trống";
                return View(model);
            }

            _context.Categories.Update(model);
            _context.SaveChanges();

            return RedirectToAction(nameof(Categories));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteCategory(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var category = _context.Categories.Include(c => c.Products).FirstOrDefault(c => c.Id == id);
            if (category == null) return NotFound();

            if (category.Products != null && category.Products.Any())
            {
                TempData["Error"] = "Không thể xóa danh mục đang chứa sản phẩm.";
                return RedirectToAction(nameof(Categories));
            }

            _context.Categories.Remove(category);
            _context.SaveChanges();

            return RedirectToAction(nameof(Categories));
        }

        #endregion

        #region Order Management (Admin)

        public IActionResult Orders()
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var orders = _context.Orders
                .AsNoTracking()
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            // Fetch user info for each order
            var users = _context.Users.AsNoTracking().ToDictionary(u => u.Id, u => u.FullName ?? u.UserName);
            ViewBag.UserNames = users;

            return View(orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateOrderStatus(int id, string status)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var order = _context.Orders.Find(id);
            if (order == null) return NotFound();

            order.Status = status;
            _context.SaveChanges();

            return RedirectToAction(nameof(Orders));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteOrder(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Index", "Home");

            var order = _context.Orders.Find(id);
            if (order == null) return NotFound();

            _context.Orders.Remove(order);
            _context.SaveChanges();

            return RedirectToAction(nameof(Orders));
        }

        #endregion
    }
}