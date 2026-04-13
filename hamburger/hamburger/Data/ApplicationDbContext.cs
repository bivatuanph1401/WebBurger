using Microsoft.EntityFrameworkCore;
using hamburger.Models;

namespace hamburger.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Bảng đơn hàng (Chỉ cần 1 dòng này là đủ)
        public DbSet<Order> Orders { get; set; }

        // Bảng chi tiết đơn hàng
        public DbSet<OrderDetail> OrderDetails { get; set; }

        // Bảng danh mục
        public DbSet<Category> Categories { get; set; }

        // Bảng món ăn
        public DbSet<Burger> Burgers { get; set; }

        // Bảng người dùng
        public DbSet<User> Users { get; set; }
    }
}