using Microsoft.AspNetCore.Mvc;
using BanHang.Data;
using BanHang.Models;
using BanHang.Helpers;
using Microsoft.AspNetCore.Authorization; // Để dùng [Authorize]
using System.Security.Claims; // Để lấy ID người dùng

namespace BanHang.Controllers
{
    public class GioHangController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GioHangController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. Xem giỏ hàng (Giữ nguyên của bạn)
        public IActionResult Index()
        {
            var cart = HttpContext.Session.Get<List<CartItem>>("GioHang") ?? new List<CartItem>();
            return View(cart);
        }

        // 2. Thêm vào giỏ (Giữ nguyên của bạn)
        public IActionResult AddToCart(int id)
        {
            var product = _context.MatHangs.Find(id);
            if (product == null) return NotFound();

            var cart = HttpContext.Session.Get<List<CartItem>>("GioHang") ?? new List<CartItem>();
            var item = cart.FirstOrDefault(p => p.MatHangId == id);

            if (item == null)
            {
                cart.Add(new CartItem { MatHangId = id, TenMatHang = product.Name, Gia = product.Price, SoLuong = 1 });
            }
            else
            {
                item.SoLuong++;
            }

            HttpContext.Session.Set("GioHang", cart);
            return RedirectToAction("Index");
        }

        // 3. THÊM MỚI: Hàm Thanh toán (Bài 5)
        [Authorize] // Bắt buộc phải đăng nhập mới cho thanh toán
        public IActionResult Checkout()
        {
            // Lấy giỏ hàng từ Session
            var cart = HttpContext.Session.Get<List<CartItem>>("GioHang");
            if (cart == null || !cart.Any())
            {
                return RedirectToAction("Index");
            }

            // A. Tạo hóa đơn mới (Order)
            var order = new Order
            {
                OrderDate = DateTime.Now,
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier), // Lấy ID của User đang login
                TotalAmount = cart.Sum(x => x.TongTien),
                Status = "Đang chờ xử lý"
            };

            _context.Orders.Add(order);
            _context.SaveChanges(); // Lưu để SQL sinh ra OrderId

            // B. Lưu chi tiết hóa đơn (OrderDetail)
            foreach (var item in cart)
            {
                var detail = new OrderDetail
                {
                    OrderId = order.Id, // Lấy ID vừa tạo ở trên
                    MatHangId = item.MatHangId,
                    Quantity = item.SoLuong,
                    Price = item.Gia
                };
                _context.OrderDetails.Add(detail);
            }
            _context.SaveChanges();

            // C. Xóa giỏ hàng trong Session sau khi đã lưu vào DB thành công
            HttpContext.Session.Remove("GioHang");

            // Trả về thông báo hoặc trang hoàn tất
            return Content("Thanh toán thành công! Đơn hàng của bạn đã được lưu vào hệ thống.");
        }
    }
}