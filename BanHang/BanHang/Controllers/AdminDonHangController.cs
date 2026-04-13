// Controllers/AdminDonHangController.cs
using BanHang.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "Admin")] // Chỉ tài khoản có quyền Admin mới được vào
public class AdminDonHangController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminDonHangController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Hiển thị tất cả đơn hàng hiện có
    public IActionResult Index()
    {
        var orders = _context.Orders
            .Include(o => o.User) 
            .OrderByDescending(o => o.OrderDate)
            .ToList();
        return View(orders);
    }

    // Thay đổi trạng thái đơn hàng (Duyệt/Hủy)
    [HttpPost]
    public IActionResult UpdateStatus(int id, string status)
    {
        var order = _context.Orders.Find(id);
        if (order != null)
        {
            order.Status = status;
            _context.SaveChanges();
        }
        return RedirectToAction("Index");
    }
}