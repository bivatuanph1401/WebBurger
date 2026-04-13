using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using hamburger.Models;
using hamburger.Data; // Thêm dòng này để kết nối Database
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System;

namespace hamburger.Controllers
{
    public class CartController : Controller
    {
        // THÊM BIẾN DATABASE VÀO ĐÂY
        private readonly ApplicationDbContext _db;

        public CartController(ApplicationDbContext db)
        {
            _db = db;
        }

        // 1. TRANG GIỎ HÀNG
        public IActionResult Index()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            var cart = string.IsNullOrEmpty(cartJson)
                ? new List<CartItem>()
                : JsonConvert.DeserializeObject<List<CartItem>>(cartJson);

            return View(cart);
        }

        // --- TRANG THANH TOÁN (CHECKOUT) ---
        public IActionResult Checkout()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson))
                return RedirectToAction("Index");

            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);
            if (cart.Count == 0) return RedirectToAction("Index");

            return View(cart);
        }

        // 2. THÊM VÀO GIỎ
        [HttpPost]
        public IActionResult AddToCart(int id, string name, decimal price, string image)
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            List<CartItem> cart = string.IsNullOrEmpty(cartJson)
                ? new List<CartItem>()
                : JsonConvert.DeserializeObject<List<CartItem>>(cartJson);

            var item = cart.Find(p => p.BurgerId == id);
            if (item != null)
            {
                item.Quantity++;
            }
            else
            {
                cart.Add(new CartItem
                {
                    BurgerId = id,
                    Name = name,
                    Price = price,
                    ImageUrl = image,
                    Quantity = 1
                });
            }

            HttpContext.Session.SetString("Cart", JsonConvert.SerializeObject(cart));
            return Json(new { success = true, totalItems = cart.Sum(x => x.Quantity) });
        }

        // 3. LẤY TỔNG SỐ LƯỢNG
        [HttpGet]
        public IActionResult GetCartCount()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson)) return Json(0);

            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);
            return Json(cart.Sum(x => x.Quantity));
        }

        // 4. ÁP DỤNG VOUCHER
        [HttpPost]
        public IActionResult ApplyVoucher(string code)
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson))
                return Json(new { success = false, message = "Giỏ hàng đang trống!" });

            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);
            decimal total = cart.Sum(x => x.Price * x.Quantity);
            decimal discount = 0;
            string message = "Mã giảm giá không hợp lệ.";

            var upperCode = code?.Trim().ToUpper();

            if (upperCode == "NEWKING20")
            {
                discount = total * 0.2m;
                message = "Đã áp dụng mã giảm 20%!";
            }
            else if (upperCode == "COMBO50K")
            {
                discount = 50000;
                message = "Đã áp dụng mã giảm 50,000đ!";
            }
            else if (upperCode == "FREESHIP")
            {
                discount = 15000;
                message = "Đã miễn phí vận chuyển!";
            }
            else if (upperCode == "BURGER50")
            {
                discount = 50000;
                message = "Đã áp dụng mã giảm 50.000đ!";
            }

            decimal finalTotal = total - discount;
            if (finalTotal < 0) finalTotal = 0;

            return Json(new
            {
                success = discount > 0,
                message = message,
                discount = discount.ToString("N0"),
                finalTotal = finalTotal.ToString("N0")
            });
        }

        // 5. CẬP NHẬT SỐ LƯỢNG
        [HttpPost]
        public IActionResult UpdateQuantity(int id, int delta)
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson)) return Json(new { success = false });

            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);
            var item = cart.Find(x => x.BurgerId == id);

            if (item != null)
            {
                item.Quantity += delta;
                if (item.Quantity <= 0)
                {
                    cart.Remove(item);
                }
            }

            HttpContext.Session.SetString("Cart", JsonConvert.SerializeObject(cart));
            return Json(new { success = true, totalItems = cart.Sum(x => x.Quantity) });
        }

        // 6. XÓA SẢN PHẨM KHỎI GIỎ HÀNG
        [HttpPost]
        public IActionResult RemoveItem(int id)
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson)) return Json(new { success = false });

            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);
            var item = cart.Find(x => x.BurgerId == id);

            if (item != null)
            {
                cart.Remove(item);
            }

            HttpContext.Session.SetString("Cart", JsonConvert.SerializeObject(cart));
            return Json(new { success = true, totalItems = cart.Sum(x => x.Quantity) });
        }

        // --- PHẦN MỚI THÊM: XỬ LÝ LƯU ĐƠN HÀNG VÀO SQL ---
        [HttpPost]
        public IActionResult ProcessCheckout(string address, string phone, decimal finalTotal, string paymentMethod)
        {
            // 1. Lấy thông tin từ Session
            var cartJson = HttpContext.Session.GetString("Cart");
            var userName = HttpContext.Session.GetString("UserName");
            var userId = HttpContext.Session.GetInt32("UserId");

            // THÊM: Lấy số bàn từ Session (Nếu fen làm tính năng Order tại bàn)
            var tableNumber = HttpContext.Session.GetInt32("TableNumber") ?? 0;

            // Kiểm tra đăng nhập và giỏ hàng
            if (string.IsNullOrEmpty(userName) || userId == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập để đặt hàng!" });
            }
            if (string.IsNullOrEmpty(cartJson))
            {
                return Json(new { success = false, message = "Giỏ hàng của bạn đang trống!" });
            }

            if (string.IsNullOrEmpty(paymentMethod)) paymentMethod = "COD";

            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);

            // 2. Tạo đối tượng Order (Lưu vào bảng Orders)
            var newOrder = new Order
            {
                UserId = userId.Value,
                CustomerName = userName,
                Phone = phone,
                Address = address ?? "Tại bàn", // Nếu order tại bàn thì địa chỉ có thể để trống
                TotalAmount = finalTotal,
                PaymentMethod = paymentMethod,
                OrderDate = DateTime.Now, // <--- Cái này cực quan trọng để Admin lọc theo Ngày/Tháng/Năm
                Status = 0,
                TableNumber = tableNumber // <--- Lưu số bàn thực tế từ Session vào đây
            };

            try
            {
                // Bước A: Lưu thông tin chung của đơn hàng
                _db.Orders.Add(newOrder);
                _db.SaveChanges();

                // Bước B: Lưu từng món ăn trong giỏ vào bảng OrderDetails
                foreach (var item in cart)
                {
                    var detail = new OrderDetail
                    {
                        OrderId = newOrder.Id,
                        BurgerId = item.BurgerId,
                        Quantity = item.Quantity,
                        Price = item.Price // Lưu giá lúc mua để sau này báo cáo doanh thu không bị sai khi đổi giá món
                    };
                    _db.OrderDetails.Add(detail);
                }

                // Bước C: Lưu toàn bộ chi tiết và xóa giỏ hàng
                _db.SaveChanges();
                HttpContext.Session.Remove("Cart");

                // THÊM: Nếu là Banking, trả về thêm thông tin để Client hiện QR (nếu cần)
                return Json(new { success = true, orderId = newOrder.Id, method = paymentMethod });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }
    }
}