using hamburger.Data;
using hamburger.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System;
using System.Collections.Generic;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    public AdminController(ApplicationDbContext db) { _db = db; }

    // --- 1. MỤC DOANH THU (Theo Ngày/Tháng/Năm & COD/Bank) ---
    public IActionResult Revenue(int? d, int? m, int? y)
    {
        int month = m ?? DateTime.Now.Month;
        int year = y ?? DateTime.Now.Year;

        var query = _db.Orders.Where(o => o.OrderDate.Year == year).AsQueryable();
        query = query.Where(o => o.OrderDate.Month == month);
        if (d.HasValue) query = query.Where(o => o.OrderDate.Day == d.Value);

        var orders = query.ToList();

        ViewBag.CodTotal = orders.Where(o => o.PaymentMethod == "COD").Sum(o => o.TotalAmount);
        ViewBag.BankTotal = orders.Where(o => o.PaymentMethod == "Banking").Sum(o => o.TotalAmount);
        ViewBag.GrandTotal = orders.Sum(o => o.TotalAmount);

        // Dữ liệu biểu đồ 12 tháng
        var chartData = new List<decimal>();
        var allOrdersInYear = _db.Orders.Where(o => o.OrderDate.Year == year).ToList();
        for (int i = 1; i <= 12; i++)
        {
            chartData.Add(allOrdersInYear.Where(o => o.OrderDate.Month == i).Sum(o => o.TotalAmount));
        }
        ViewBag.ChartData = Newtonsoft.Json.JsonConvert.SerializeObject(chartData);

        ViewBag.SelectedDay = d;
        ViewBag.SelectedMonth = month;
        ViewBag.SelectedYear = year;

        return View();
    }

    // --- 2. MỤC ĐƠN HÀNG (Tất cả đơn Online & Tại bàn) ---
    public IActionResult Orders()
    {
        var allOrders = _db.Orders.OrderByDescending(o => o.OrderDate).ToList();
        return View(allOrders);
    }

    [HttpPost]
    public IActionResult UpdateStatus(int id, int status)
    {
        var order = _db.Orders.Find(id);
        if (order != null)
        {
            order.Status = status;
            _db.SaveChanges();
            return Json(new { success = true });
        }
        return Json(new { success = false });
    }

    // --- 3. MỤC SẢN PHẨM ---
    public IActionResult ManageBurgers()
    {
        ViewBag.Categories = _db.Categories.ToList();
        var burgers = _db.Burgers.Include(b => b.Category).ToList();
        return View(burgers);
    }

    [HttpPost]
    public IActionResult SaveBurger(Burger burger)
    {
        if (ModelState.IsValid)
        {
            if (burger.Id == 0) _db.Burgers.Add(burger);
            else _db.Burgers.Update(burger);
            _db.SaveChanges();
            return RedirectToAction("ManageBurgers");
        }
        return View("ManageBurgers", _db.Burgers.ToList());
    }

    [HttpPost]
    public IActionResult DeleteBurger(int id)
    {
        var burger = _db.Burgers.Find(id);
        if (burger != null)
        {
            _db.Burgers.Remove(burger);
            _db.SaveChanges();
            return Json(new { success = true });
        }
        return Json(new { success = false });
    }

    // --- DASHBOARD CŨ CỦA FEN (Giữ lại nguyên vẹn) ---
    public IActionResult Dashboard()
    {
        // Lấy thời gian hiện tại của hệ thống (chỉ lấy ngày, không lấy giờ)
        var today = DateTime.Today;

        // Lọc đơn hàng: Chỉ lấy những đơn có ngày đặt TRÙNG với ngày hôm nay
        var ordersToday = _db.Orders
                             .Where(o => o.OrderDate.Date == today)
                             .ToList();

        // Doanh thu hôm nay
        ViewBag.TotalRevenue = ordersToday.Sum(o => o.TotalAmount);

        // Số lượng đơn hàng hôm nay
        ViewBag.TotalOrders = ordersToday.Count();

        // Lấy 5 đơn hàng mới nhất để hiện ở bảng bên dưới
        var latestOrders = _db.Orders
                              .OrderByDescending(o => o.OrderDate)
                              .Take(5)
                              .ToList();

        return View(latestOrders); // Truyền danh sách đơn hàng vào View
    }
    [HttpGet]
    public IActionResult GetOrderDetails(int orderId)
    {
        // Bốc danh sách chi tiết đơn hàng, kèm theo thông tin món Burger để lấy tên/ảnh nếu cần
        var details = _db.OrderDetails
            .Where(d => d.OrderId == orderId)
            .Select(d => new
            {
                BurgerName = d.Burger.Name, // Đoạn này bốc tên từ bảng Burger qua khóa ngoại
                Quantity = d.Quantity,
                Price = d.Price,
                Total = d.Price * d.Quantity
            })
            .ToList();

        if (details == null || details.Count == 0)
        {
            return Json(new { success = false, message = "Không tìm thấy chi tiết đơn hàng!" });
        }

        return Json(new { success = true, data = details });
    }
}