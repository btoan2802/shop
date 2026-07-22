using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.Models;

namespace Web.Controllers
{
    public class ProductController : Controller
    {
        private readonly AppDbContext _context;

        public ProductController(AppDbContext context)
        {
            _context = context;
        }

        // Danh sách sản phẩm có phân trang (10 sản phẩm / trang)
        public IActionResult Index(int page = 1, string? sortBy = "newest")
        {
            var context = _context;
            int pageSize = 10;
            if (page < 1) page = 1;

            var query = context.Products.AsNoTracking();

            // Apply sorting logic
            switch (sortBy)
            {
                case "price_asc":
                    query = query.OrderBy(x => x.Price);
                    break;
                case "price_desc":
                    query = query.OrderByDescending(x => x.Price);
                    break;
                case "best_seller":
                    query = query.OrderByDescending(x => x.ReviewCount);
                    break;
                default:
                    query = query.OrderByDescending(x => x.Id);
                    sortBy = "newest";
                    break;
            }

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (totalPages < 1) totalPages = 1;

            var products = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;
            ViewBag.SortBy = sortBy;

            return View(products);
        }

        // Chi tiết sản phẩm
        public IActionResult Detail(int id)
        {
            var context = _context;
            var product = context.Products.AsNoTracking().FirstOrDefault(x => x.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }
    }
}
