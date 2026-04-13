using Microsoft.EntityFrameworkCore;
using BanHang.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace BanHang.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        // Các bảng cũ (Bài 3)
        public DbSet<MatHang> MatHangs { get; set; }
        public DbSet<DanhMuc> DanhMucs { get; set; }

        // THÊM MỚI: Các bảng đơn hàng (Bài 5)
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
    }
}