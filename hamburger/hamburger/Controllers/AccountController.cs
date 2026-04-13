using hamburger.Data;
using hamburger.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Security.Claims;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace hamburger.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AccountController(ApplicationDbContext db)
        {
            _db = db;
        }

        // 1. TRANG ĐĂNG NHẬP (GET)
        [HttpGet]
        public IActionResult Login() => View();

        // 2. XỬ LÝ ĐĂNG NHẬP (POST)
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var user = _db.Users.FirstOrDefault(u => u.Email == email && u.Password == password);
            if (user != null)
            {
                // TẠO COOKIE AUTHENTICATION (Để thẻ [Authorize] hoạt động)
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role ?? "User")
                };

                var claimsIdentity = new ClaimsIdentity(claims, "CookieAuth");
                var authProperties = new AuthenticationProperties { IsPersistent = true };

                await HttpContext.SignInAsync("CookieAuth", new ClaimsPrincipal(claimsIdentity), authProperties);

                // LƯU SESSION (Quan trọng: Phải có UserEmail để hàm Profile không bị văng)
                HttpContext.Session.SetString("UserEmail", user.Email);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("Role", user.Role ?? "User");

                if (user.Role == "Admin") return RedirectToAction("Dashboard", "Admin");
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Email hoặc mật khẩu không chính xác!";
            return View();
        }

        // 3. TRANG ĐĂNG KÝ (GET)
        [HttpGet]
        public IActionResult Register() => View();

        // 4. XỬ LÝ ĐĂNG KÝ (POST)
        [HttpPost]
        public IActionResult Register(User user)
        {
            if (_db.Users.Any(u => u.Email == user.Email))
            {
                ViewBag.Error = "Email này đã tồn tại!";
                return View();
            }

            // Mặc định cho đăng ký là User
            if (string.IsNullOrEmpty(user.Role)) user.Role = "User";

            _db.Users.Add(user);
            _db.SaveChanges();
            return RedirectToAction("Login");
        }

        // 5. ĐĂNG XUẤT (Cần xóa cả Cookie và Session)
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth"); // Xóa Cookie xác thực
            HttpContext.Session.Clear(); // Xóa sạch Session
            return RedirectToAction("Index", "Home");
        }

        // --- QUẢN LÝ HỒ SƠ ---
        [Authorize]
        [HttpGet]
        public IActionResult Profile()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");

            // Nếu Session mất, thử lấy lại Email từ Cookie Claims (Phòng hờ)
            if (string.IsNullOrEmpty(userEmail))
            {
                userEmail = User.FindFirstValue(ClaimTypes.Email);
                if (!string.IsNullOrEmpty(userEmail))
                    HttpContext.Session.SetString("UserEmail", userEmail);
            }

            if (string.IsNullOrEmpty(userEmail))
            {
                return RedirectToAction("Login", "Account");
            }

            var user = _db.Users.FirstOrDefault(u => u.Email == userEmail);
            if (user == null) return RedirectToAction("Login", "Account");

            return View(user);
        }

        [HttpPost]
        [Authorize]
        public IActionResult UpdateProfile(string FullName, string Phone, string Address)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail)) return RedirectToAction("Login", "Account");

            var user = _db.Users.FirstOrDefault(u => u.Email == userEmail);
            if (user != null)
            {
                user.FullName = FullName;
                user.Phone = Phone; // Khớp với SSMS của fen
                user.Address = Address;

                _db.SaveChanges();

                // Cập nhật lại tên hiển thị trên giao diện
                HttpContext.Session.SetString("UserName", FullName);

                TempData["Success"] = "Cập nhật hồ sơ thành công!";
            }

            return RedirectToAction("Profile");
        }
    }
}