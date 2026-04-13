using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using hamburger.Models;
using hamburger.Data;
using System.Linq;

namespace hamburger.Controllers
{
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _db;

        public OrderController(ApplicationDbContext db)
        {
            _db = db;
        }

        public IActionResult MyOrders()
        {
            // Lấy tên người dùng từ Session (người đang đăng nhập)
            var userName = HttpContext.Session.GetString("UserName");

            if (string.IsNullOrEmpty(userName))
            {
                return RedirectToAction("Login", "Account");
            }

            // Lấy danh sách đơn hàng của đúng người đó
            var listOrders = _db.Orders
                .Where(o => o.CustomerName == userName)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            return View(listOrders);
        }
    }
}