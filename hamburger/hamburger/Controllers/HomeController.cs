using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using hamburger.Models;
using hamburger.Data;

namespace hamburger.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _db;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext db)
        {
            _logger = logger;
            _db = db;
        }

        // 1. TRANG CHỦ
        public IActionResult Index()
        {
            var allBurgers = _db.Burgers.ToList();
            var countNew = allBurgers.Count(b => b.IsNew == true);
            System.Diagnostics.Debug.WriteLine($"--- DEBUG: Co {countNew} mon dang co IsNew = True ---");
            var viewModel = new HomeViewModel
            {
                NewArrivals = allBurgers.Where(b => b.IsNew).Take(4).ToList(),
                BestSellers = allBurgers.Where(b => b.IsBestSeller).Take(6).ToList(),
                Combos = allBurgers.Where(b => b.IsCombo).Take(6).ToList()
            };
            return View(viewModel);
        }

        // 2. TRANG THỰC ĐƠN
        public IActionResult Menu()
        {
            var burgers = _db.Burgers.ToList();
            var categories = _db.Categories.ToList();
            var viewModel = new MenuViewModel
            {
                AllBurgers = _db.Burgers.Include(b => b.Category).ToList(),
                Categories = _db.Categories.ToList()
            };

            return View(viewModel);
        }

        // 3. API TÌM KIẾM GỢI Ý
        [HttpGet]
        public IActionResult SearchSuggest(string term)
        {
            if (string.IsNullOrEmpty(term)) return Json(new List<object>());

            var suggestions = _db.Burgers
                .Where(b => b.Name.Contains(term))
                .Select(b => new {
                    id = b.Id,
                    label = b.Name,
                    price = b.Price.ToString("N0"),
                    img = b.ImageUrl
                })
                .Take(5)
                .ToList();

            return Json(suggestions);
        }

        // 4. TRANG KHUYẾN MÃI (Voucher/Coupon)
        public IActionResult Offers()
        {
            return View();
        }

        // 5. TRANG LIÊN HỆ (Form & Bản đồ)
        public IActionResult Contact()
        {
            return View();
        }

        // --- PHẦN MỚI THÊM: TỰ THIẾT KẾ BURGER ---
        public IActionResult Custom()
        {
            return View();
        }

        // 6. TRANG GIỎ HÀNG
        public IActionResult Cart()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
        public IActionResult PrivacyPolicy()
        {
            return View();
        }
    }
}