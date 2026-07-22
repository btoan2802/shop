using Microsoft.EntityFrameworkCore;

namespace Web.Models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {

        }

        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Voucher> Vouchers { get; set; }
        public DbSet<ProductAuditLog> ProductAuditLogs { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
    }
}