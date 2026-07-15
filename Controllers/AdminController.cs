using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.Models;

namespace Web.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            int? roleId = HttpContext.Session.GetInt32("RoleId");

            if (roleId != 1)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewBag.TotalUsers = _context.Users.Count();
            ViewBag.TotalProducts = _context.Products.Count();
            ViewBag.TotalOrders = _context.Orders.Count();

            return View();
        }
        public IActionResult Users()
        {
            var users = _context.Users
                        .Include(x => x.Role)
                        .OrderBy(x => x.Id)
                        .ToList();

            return View(users);
        }
        public IActionResult AddBalance(int id)
        {
            var user = _context.Users.Find(id);

            return View(user);
        }
        [HttpPost]
        public IActionResult AddBalance(int id, decimal amount)
        {
            var user = _context.Users.Find(id);

            if (user == null)
                return NotFound();

            user.Balance += amount;

            _context.SaveChanges();

            return RedirectToAction("Users");
        }
        public IActionResult ToggleActive(int id)
        {
            var user = _context.Users.Find(id);

            if (user == null)
                return NotFound();

            user.IsActive = !user.IsActive;

            _context.SaveChanges();

            return RedirectToAction("Users");
        }
        public IActionResult DeleteUser(int id)
        {
            var user = _context.Users.Find(id);

            if (user == null)
                return NotFound();

            _context.Users.Remove(user);

            _context.SaveChanges();

            return RedirectToAction("Users");
        }
        public IActionResult EditUser(int id)
        {
            var user = _context.Users.Find(id);

            return View(user);
        }
        [HttpPost]
        public IActionResult EditUser(User model)
        {
            _context.Users.Update(model);

            _context.SaveChanges();

            return RedirectToAction("Users");
        }
        public IActionResult Products()
        {
            var products = _context.Products
                                   .Include(x => x.Category)
                                   .OrderBy(x => x.Id)
                                   .ToList();

            return View(products);
        }
        public IActionResult CreateProduct()
        {
            ViewBag.Categories = _context.Categories.ToList();

            return View();
        }
        [HttpPost]
        public IActionResult CreateProduct(Product model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _context.Categories.ToList();
                return View(model);
            }

            _context.Products.Add(model);

            _context.SaveChanges();

            return RedirectToAction("Products");
        }
        public IActionResult EditProduct(int id)
        {
            var product = _context.Products.Find(id);

            ViewBag.Categories = _context.Categories.ToList();

            return View(product);
        }
        [HttpPost]
        public IActionResult EditProduct(Product model)
        {
            _context.Products.Update(model);

            _context.SaveChanges();

            return RedirectToAction("Products");
        }
        public IActionResult DeleteProduct(int id)
        {
            var product = _context.Products.Find(id);

            if (product == null)
                return NotFound();

            _context.Products.Remove(product);

            _context.SaveChanges();

            return RedirectToAction("Products");
        }
    }
}