using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Web.Models;
using System.Linq;

namespace Web.Controllers
{
    // Simple version without constructor DI: create DbContext manually inside actions.
    // This keeps code minimal for learning purposes but is NOT recommended for production.
    public class ProductController : Controller
    {
        private AppDbContext CreateContext()
        {
            // Read connection string from configuration via Environment variable or hardcode a minimal fallback.
            // The project previously used "DefaultConnection" in Program.cs. For simplicity we try environment first.
            var connectionString = Environment.GetEnvironmentVariable("DefaultConnection");
            if (string.IsNullOrEmpty(connectionString))
            {
                // Fallback: adjust this to match your local database. This is intentionally simple.
                connectionString = "Server=(localdb)\\mssqllocaldb;Database=FlycamStoreDB;Trusted_Connection=True;MultipleActiveResultSets=true";
            }

            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseSqlServer(connectionString);

            return new AppDbContext(optionsBuilder.Options);
        }

        // Danh sách sản phẩm
        public IActionResult Index()
        {
            using var context = CreateContext();
            var products = context.Products.ToList();
            return View(products);
        }

        // Chi tiết sản phẩm
        public IActionResult Detail(int id)
        {
            using var context = CreateContext();
            var product = context.Products.FirstOrDefault(x => x.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }
    }
}
