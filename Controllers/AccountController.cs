using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.Models;

namespace Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        public IActionResult Login(LoginViewModel model, string? returnUrl)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            var context = _context;
            var user = context.Users.FirstOrDefault(u => u.UserName == model.UserName && u.Password == model.Password);

            if (user == null)
            {
                ViewBag.Error = "Sai tài khoản hoặc mật khẩu";
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            if (!user.IsActive)
            {
                ViewBag.Error = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Admin.";
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("UserName", user.UserName);
            HttpContext.Session.SetInt32("RoleId", user.RoleId);
            HttpContext.Session.SetString("Balance", user.Balance.ToString("N0"));

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var context = _context;
            var existingUser = context.Users.FirstOrDefault(u => u.UserName.ToLower() == model.UserName.Trim().ToLower());
            if (existingUser != null)
            {
                ViewBag.Error = "Tên đăng nhập này đã tồn tại. Vui lòng chọn tên khác.";
                return View(model);
            }

            var newUser = new User
            {
                FullName = model.FullName,
                Email = model.Email,
                UserName = model.UserName,
                Password = model.Password,
                Phone = model.Phone,
                Address = model.Address,
                RoleId = 3, // Role 3: Customer
                Balance = 100000000m, // 100 Tr VNĐ ban đầu
                IsActive = true
            };

            context.Users.Add(newUser);
            context.SaveChanges();

            // Auto-login after registration
            HttpContext.Session.SetInt32("UserId", newUser.Id);
            HttpContext.Session.SetString("UserName", newUser.UserName);
            HttpContext.Session.SetInt32("RoleId", newUser.RoleId);
            HttpContext.Session.SetString("Balance", newUser.Balance.ToString("N0"));

            return RedirectToAction("Index", "Home");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}