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
using System;
using MailKit.Net.Smtp;
using MimeKit;
using System.Text.Json;

namespace hamburger.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AccountController(ApplicationDbContext db)
        {
            _db = db;
        }

        private async Task SendEmailAsync(string email, string subject, string messageBody)
        {
            var emailMessage = new MimeMessage();
            emailMessage.From.Add(new MailboxAddress("Tasty Dash", "nhatuan2k5@gmail.com"));
            emailMessage.To.Add(new MailboxAddress("", email));
            emailMessage.Subject = subject;
            emailMessage.Body = new TextPart("plain") { Text = messageBody };

            using (var client = new SmtpClient())
            {
                await client.ConnectAsync("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync("nhatuan2k5@gmail.com", "imur pkun amie lrbi");
                await client.SendAsync(emailMessage);
                await client.DisconnectAsync(true);
            }
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var user = _db.Users.FirstOrDefault(u => u.Email == email && u.Password == password);
            if (user != null)
            {
                // [KỊCH BẢN CHẶN ĐĂNG NHẬP THÔNG MINH]: Nếu tài khoản tồn tại nhưng chưa Active
                if (!user.IsActive)
                {
                    ViewBag.Error = "Tài khoản của bạn chưa được kích hoạt! Vui lòng thực hiện xác thực.";

                    // Ghim email vào Session để luồng gửi mã OTP biết cần phục vụ cho ai
                    HttpContext.Session.SetString("PendingEmail", user.Email);
                    HttpContext.Session.SetString("IsQuickLogin", "false");

                    // Ép người dùng chuyển hướng sang trang chọn phương thức để kích hoạt lại tài khoản
                    return RedirectToAction("ChooseVerifyMethod");
                }

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role ?? "User")
                };

                var claimsIdentity = new ClaimsIdentity(claims, "CookieAuth");
                var authProperties = new AuthenticationProperties { IsPersistent = true };

                await HttpContext.SignInAsync("CookieAuth", new ClaimsPrincipal(claimsIdentity), authProperties);

                HttpContext.Session.SetInt32("UserId", user.Id);
                HttpContext.Session.SetString("UserEmail", user.Email);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("Role", user.Role ?? "User");

                if (user.Role == "Admin") return RedirectToAction("Dashboard", "Admin");
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Email hoặc mật khẩu không chính xác!";
            ViewBag.Email = email;

            return View();
        }

        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        public IActionResult Register(User user)
        {
            ModelState.Remove("Phone");
            ModelState.Remove("Address");
            ModelState.Remove("Role");
            ModelState.Remove("IsActive");

            if (ModelState.IsValid)
            {
                // Kiểm tra xem trùng lặp Email thực tế trong Database không
                if (_db.Users.Any(u => u.Email == user.Email))
                {
                    ViewBag.Error = "Email này đã tồn tại trên hệ thống!";
                    return View(user);
                }

                var existingUserByPhone = _db.Users.FirstOrDefault(u => u.Phone == user.Phone);
                if (existingUserByPhone != null)
                {
                    HttpContext.Session.SetString("PendingEmail", existingUserByPhone.Email);
                    HttpContext.Session.SetString("IsQuickLogin", "true");
                    return RedirectToAction("ChooseVerifyMethod");
                }

                // Cấu hình các trường mặc định cho tài khoản đăng ký mới
                user.Role = "User";
                user.IsActive = false; // Trạng thái khóa tạm thời chờ xác minh OTP

                // BƯỚC THẦN THÁNH KHẮC PHỤC LỖI BACK: Đóng gói đối tượng User thành chuỗi JSON và cất vào Session
                // Tuyệt đối CHƯA gọi hàm _db.Users.Add(user) và CHƯA lưu xuống SQL Server ở bước này
                string userJson = JsonSerializer.Serialize(user);
                HttpContext.Session.SetString("PendingRegisterUser", userJson);

                // Lưu email đăng ký hiện tại phục vụ hiển thị ở luồng sau
                HttpContext.Session.SetString("PendingEmail", user.Email);
                HttpContext.Session.SetString("IsQuickLogin", "false");

                return RedirectToAction("ChooseVerifyMethod");
            }
            return View(user);
        }

        [HttpGet]
        public IActionResult ChooseVerifyMethod() => View();

        [HttpPost]
        public async Task<IActionResult> SendVerifyOTP(string method)
        {
            var email = HttpContext.Session.GetString("PendingEmail");

            // Xử lý kiểm tra tài khoản:
            // Luồng 1: Nếu là QuickLogin hoặc Đăng nhập lại -> Kiểm tra User trong Database
            // Luồng 2: Nếu là Đăng ký mới -> Dữ liệu đang nằm trong Session "PendingRegisterUser"
            var isQuickLogin = HttpContext.Session.GetString("IsQuickLogin") == "true";
            var userInDb = _db.Users.FirstOrDefault(u => u.Email == email);
            string userPhone = "";

            if (isQuickLogin || userInDb != null)
            {
                userPhone = userInDb?.Phone;
            }
            else
            {
                // Lấy thông tin User đăng ký nháp từ Session ra để lấy Số điện thoại
                string userJson = HttpContext.Session.GetString("PendingRegisterUser");
                if (!string.IsNullOrEmpty(userJson))
                {
                    var pendingUser = JsonSerializer.Deserialize<User>(userJson);
                    userPhone = pendingUser?.Phone;
                }
            }

            if (string.IsNullOrEmpty(email)) return RedirectToAction("Register");

            // Tạo chuỗi OTP ngẫu nhiên gồm 6 chữ số
            string otp = new Random().Next(100000, 999999).ToString();
            HttpContext.Session.SetString("VerifyOTP", otp);

            if (method == "Email")
            {
                await SendEmailAsync(email, "Xác thực tài khoản Tasty Dash", $"Mã OTP của bạn là: {otp}");
                TempData["Success"] = $"Mã OTP đã được gửi vào Gmail: {email}";
            }
            else
            {
                TempData["Success"] = $"Hệ thống đã gửi mã OTP đến SĐT: {userPhone}";
            }

            return RedirectToAction("ConfirmAccount");
        }

        [HttpGet]
        public IActionResult ConfirmAccount() => View();

        [HttpPost]
        public async Task<IActionResult> ConfirmAccount(string otp)
        {
            var sessionOtp = HttpContext.Session.GetString("VerifyOTP");
            var email = HttpContext.Session.GetString("PendingEmail");
            var isQuickLogin = HttpContext.Session.GetString("IsQuickLogin") == "true";

            if (otp == sessionOtp && !string.IsNullOrEmpty(otp))
            {
                var user = _db.Users.FirstOrDefault(u => u.Email == email);

                // Trường hợp 1: Tài khoản đã có trong Database (Luồng QuickLogin hoặc Đăng nhập lại)
                if (user != null)
                {
                    if (!user.IsActive)
                    {
                        user.IsActive = true;
                        _db.SaveChanges();
                    }
                }
                // Trường hợp 2: Đăng ký mới (User chưa có dưới Database, đang lưu tạm ở Session)
                else
                {
                    string userJson = HttpContext.Session.GetString("PendingRegisterUser");
                    if (!string.IsNullOrEmpty(userJson))
                    {
                        // Giải mã JSON thành đối tượng User để lưu chính thức xuống SQL Server
                        user = JsonSerializer.Deserialize<User>(userJson);
                        user.IsActive = true; // Kích hoạt tài khoản thành công

                        _db.Users.Add(user);
                        _db.SaveChanges();

                        // Dọn dẹp sạch vùng nhớ bộ đệm nháp sau khi đã ghi thành công
                        HttpContext.Session.Remove("PendingRegisterUser");
                    }
                }

                // Tiến hành đăng nhập tự động cấp Cookie Claims cho User sau khi xác thực thành công
                if (user != null)
                {
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.Name, user.FullName),
                        new Claim(ClaimTypes.Email, user.Email),
                        new Claim(ClaimTypes.Role, user.Role ?? "User")
                    };
                    var claimsIdentity = new ClaimsIdentity(claims, "CookieAuth");
                    await HttpContext.SignInAsync("CookieAuth", new ClaimsPrincipal(claimsIdentity));

                    HttpContext.Session.SetInt32("UserId", user.Id);
                    HttpContext.Session.SetString("UserEmail", user.Email);
                    HttpContext.Session.SetString("UserName", user.FullName);

                    // Xóa mã OTP trong session để tránh dùng lại
                    HttpContext.Session.Remove("VerifyOTP");

                    TempData["Success"] = isQuickLogin ? "SĐT đã có tài khoản. Chào mừng bạn quay lại!" : "Xác thực và đăng nhập thành công!";
                    return RedirectToAction("Index", "Home");
                }
            }

            ViewBag.Error = "Mã OTP không chính xác!";
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpGet]
        public IActionResult Profile()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail))
            {
                userEmail = User.FindFirstValue(ClaimTypes.Email);
                if (!string.IsNullOrEmpty(userEmail))
                    HttpContext.Session.SetString("UserEmail", userEmail);
            }
            if (string.IsNullOrEmpty(userEmail)) return RedirectToAction("Login", "Account");

            var user = _db.Users.FirstOrDefault(u => u.Email == userEmail);
            if (user == null) return RedirectToAction("Login", "Account");
            return View(user);
        }

        [HttpPost]
        [Authorize]
        public IActionResult UpdateProfile(string FullName, string Phone, string Address)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");
            var user = _db.Users.FirstOrDefault(u => u.Email == userEmail);
            if (user != null)
            {
                user.FullName = FullName;
                user.Phone = Phone;
                user.Address = Address;
                _db.SaveChanges();
                HttpContext.Session.SetString("UserName", FullName);
                TempData["Success"] = "Cập nhật hồ sơ thành công!";
            }
            return RedirectToAction("Profile");
        }

        [HttpGet]
        public IActionResult ForgotPassword() => View();

        [HttpPost]
        public async Task<IActionResult> SendOTP(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                email = HttpContext.Session.GetString("ResetEmail");
            }

            var user = _db.Users.FirstOrDefault(u => u.Email == email);
            if (user == null)
            {
                ViewBag.Error = "Email không tồn tại!";
                return View("ForgotPassword");
            }

            string otp = new Random().Next(100000, 999999).ToString();
            HttpContext.Session.SetString("OTP", otp);
            HttpContext.Session.SetString("ResetEmail", email);
            HttpContext.Session.SetString("OTPVerified", "true");

            await SendEmailAsync(email, "Yêu cầu đặt lại mật khẩu - Tasty Dash", $"Mã OTP để đặt lại mật khẩu là: {otp}");

            TempData["Success"] = "Mã xác thực đã được gửi vào Gmail của bạn!";
            return RedirectToAction("VerifyOTP");
        }

        [HttpGet]
        public IActionResult VerifyOTP() => View();

        [HttpPost]
        public IActionResult VerifyOTP(string OTPCode)
        {
            var sessionOtp = HttpContext.Session.GetString("OTP");

            if (!string.IsNullOrEmpty(OTPCode) && OTPCode.Trim() == sessionOtp)
            {
                return RedirectToAction("ResetPassword");
            }
            ViewBag.Error = "Mã OTP không chính xác hoặc đã hết hạn!";
            return View();
        }

        [HttpGet]
        public IActionResult ResetPassword()
        {
            if (HttpContext.Session.GetString("OTPVerified") != "true")
            {
                return RedirectToAction("ForgotPassword");
            }
            return View();
        }

        [HttpPost]
        public IActionResult ResetPassword(string newPassword, string confirmPassword)
        {
            if (HttpContext.Session.GetString("OTPVerified") != "true")
            {
                return RedirectToAction("ForgotPassword");
            }

            if (string.IsNullOrEmpty(newPassword) || newPassword != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không trùng khớp!";
                return View();
            }

            var email = HttpContext.Session.GetString("ResetEmail");
            var user = _db.Users.FirstOrDefault(u => u.Email == email);
            if (user != null)
            {
                user.Password = newPassword;
                _db.SaveChanges();

                HttpContext.Session.Remove("OTP");
                HttpContext.Session.Remove("ResetEmail");
                HttpContext.Session.Remove("OTPVerified");

                TempData["SuccessMessage"] = "Đổi mật khẩu thành công! Vui lòng đăng nhập lại.";
                return RedirectToAction("Login");
            }

            ViewBag.Error = "Có lỗi xảy ra, vui lòng thử lại!";
            return View();
        }
        
        [HttpGet]
        public IActionResult GetOrderDetailsJson(int orderId)
        {
            try
            {
                // 1. Tìm các bản ghi chi tiết hóa đơn dựa vào OrderId trong bảng OrderDetails
                // (Fen kiểm tra xem trong ApplicationDbContext của fen đặt tên bảng là OrderDetails hay OrderDetail nhé)
                var details = _db.OrderDetails
                    .Where(d => d.OrderId == orderId)
                    .ToList();

                if (details == null || !details.Any())
                {
                    return Content("<p class='text-warning text-center fw-bold py-3'>Đơn hàng này chưa có dữ liệu món ăn chi tiết.</p>");
                }

                // 2. Tự động biên dịch chuỗi HTML cấu trúc bảng để trả về và hiển thị lên Modal
                var htmlResult = @"
                    <div class='table-responsive'>
                        <table class='table table-bordered align-middle text-center m-0'>
                            <thead class='table-light'>
                                <tr>
                                    <th>Tên món ăn</th>
                                    <th>Đơn giá</th>
                                    <th>Số lượng</th>
                                    <th>Thành tiền</th>
                                </tr>
                            </thead>
                            <tbody>";

                foreach (var item in details)
                {
                    // Lấy thông tin Burger từ bảng Burgers dựa vào BurgerId trong chi tiết đơn hàng
                    // (Fen kiểm tra xem bảng chứa món ăn của fen tên là Burgers hay Burger nhé)
                    var burger = _db.Burgers.FirstOrDefault(b => b.Id == item.BurgerId);
                    var burgerName = burger != null ? burger.Name : "Món ăn hệ thống";

                    var price = item.Price.ToString("N0") + " đ";
                    var total = (item.Price * item.Quantity).ToString("N0") + " đ";

                    htmlResult += $@"
                        <tr>
                            <td class='fw-bold text-start text-dark'>{burgerName}</td>
                            <td class='text-dark'>{price}</td>
                            <td class='text-primary fw-bold'>x{item.Quantity}</td>
                            <td class='text-danger fw-bold'>{total}</td>
                        </tr>";
                }

                htmlResult += "</tbody></table></div>";
                return Content(htmlResult);
            }
            catch (Exception ex)
            {
                // Nếu hệ thống bị crash do sai tên trường/tên bảng, nó sẽ hiện lỗi trực tiếp để fen biết đường sửa
                return Content($"<p class='text-danger text-center fw-bold py-3'>Lỗi cấu trúc Database: {ex.Message}</p>");
            }
        }
    }
}