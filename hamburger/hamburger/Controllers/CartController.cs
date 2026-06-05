using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using hamburger.Models;
using hamburger.Data;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Threading.Tasks;
using hamburger;

namespace hamburger.Controllers
{
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _db;

        public CartController(ApplicationDbContext db)
        {
            _db = db;
        }

        // 1. TRANG GIỎ HÀNG
        public IActionResult Index()
        {
            // 1. Lấy danh sách ID các món đã có trong giỏ hàng để loại trừ
            var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>("Cart") ?? new List<CartItem>();
            var currentItemIds = cart.Select(c => c.BurgerId).ToList();

            // Tạo một danh sách chung để chứa 4 món đề xuất sau khi lọc
            var recommendations = new List<Burger>();

            // --- NHÓM 1: BÁN CHẠY NHẤT (Chọn ngẫu nhiên 1 món từ các món thuộc danh sách Bán chạy)
            // Giả sử fen có thuộc tính IsBestSeller (bool) hoặc lọc theo CategoryId của fen nhé
            var bestSellerItem = _db.Burgers
                .Where(b => !currentItemIds.Contains(b.Id) && b.IsBestSeller == true) // Hoặc đổi điều kiện phù hợp với DB của fen
                .AsEnumerable()
                .OrderBy(x => Guid.NewGuid())
                .FirstOrDefault();
            if (bestSellerItem != null) recommendations.Add(bestSellerItem);

            // --- NHÓM 2: ĐỒ ĂN KÈM (Chọn ngẫu nhiên 1 món nước sốt, khoai tây chiên, gà miếng...)
            // Fen thay số 3 bằng CategoryId của nhóm Ăn kèm trong DB của fen nhé
            var sideItem = _db.Burgers
                .Where(b => !currentItemIds.Contains(b.Id) && b.CategoryId == 5)
                .AsEnumerable()
                .OrderBy(x => Guid.NewGuid())
                .FirstOrDefault();
            if (sideItem != null) recommendations.Add(sideItem);

            // --- NHÓM 3: SALAD (Chọn ngẫu nhiên 1 món rau củ/salad để chống ngấy)
            // Fen thay số 4 bằng CategoryId của nhóm Salad trong DB của fen nhé
            var saladItem = _db.Burgers
                .Where(b => !currentItemIds.Contains(b.Id) && b.CategoryId == 6)
                .AsEnumerable()
                .OrderBy(x => Guid.NewGuid())
                .FirstOrDefault();
            if (saladItem != null) recommendations.Add(saladItem);

            // --- NHÓM 4: NƯỚC UỐNG (Chọn ngẫu nhiên 1 món Coca, Pepsi, Trà đào...)
            // Fen thay số 2 bằng CategoryId của nhóm Nước uống trong DB của fen nhé
            var drinkItem = _db.Burgers
                .Where(b => !currentItemIds.Contains(b.Id) && b.CategoryId == 7)
                .AsEnumerable()
                .OrderBy(x => Guid.NewGuid())
                .FirstOrDefault();
            if (drinkItem != null) recommendations.Add(drinkItem);


            // TRƯỜNG HỢP DỰ PHÒNG: Nếu lỡ một nhóm nào đó trong DB của fen hết món hoặc trống, 
            // danh sách không đủ 4 món thì mình sẽ lấy đại món khác bù vào cho đẹp giao diện
            if (recommendations.Count < 4)
            {
                var extraItems = _db.Burgers
                    .Where(b => !currentItemIds.Contains(b.Id) && !recommendations.Select(r => r.Id).Contains(b.Id))
                    .AsEnumerable()
                    .OrderBy(x => Guid.NewGuid())
                    .Take(4 - recommendations.Count)
                    .ToList();
                recommendations.AddRange(extraItems);
            }

            // Truyền danh sách 4 món đa dạng thể loại này sang View
            ViewBag.Recommendations = recommendations;

            return View(cart);
        }

        // 2. TRANG THANH TOÁN (CHECKOUT) - ĐÃ SỬA ĐỂ TỰ ĐỘNG ĐIỀN TỪ DATABASE
        [HttpGet]
        public IActionResult Checkout()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson)) return RedirectToAction("Index");

            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);
            if (cart.Count == 0) return RedirectToAction("Index");

            // Khởi tạo trống mặc định
            ViewBag.UserFullName = "";
            ViewBag.UserPhone = "";
            ViewBag.UserAddress = "";

            // 1. Thử lấy UserId từ Session trước
            var userId = HttpContext.Session.GetInt32("UserId");

            // 2. Dự phòng: Thử lấy thêm Username hoặc Email từ Session (tùy thuộc fen lưu bằng cái nào lúc đăng nhập)
            var sessionUser = HttpContext.Session.GetString("UserName") ?? HttpContext.Session.GetString("UserEmail");

            User user = null;

            if (userId != null && userId > 0)
            {
                // Tìm theo Id nếu Session có lưu Id
                user = _db.Users.FirstOrDefault(u => u.Id == userId);
            }
            else if (!string.IsNullOrEmpty(sessionUser))
            {
                // DỰ PHÒNG: Nếu Session mất Id nhưng còn lưu Tên/Email, quét DB theo Email hoặc FullName để lôi dữ liệu ra
                user = _db.Users.FirstOrDefault(u => u.Email == sessionUser || u.FullName == sessionUser);
            }

            // Nếu tìm thấy User từ 1 trong các cách trên, đổ thẳng vào ViewBag
            if (user != null)
            {
                ViewBag.UserFullName = user.FullName;
                ViewBag.UserPhone = user.Phone;
                ViewBag.UserAddress = user.Address;

                // Tiện tay nạp lại UserId vào Session nếu lúc nãy bị thiếu để khi bấm "Đặt hàng" không bị lỗi Foreign Key
                if (userId == null || userId == 0)
                {
                    HttpContext.Session.SetInt32("UserId", user.Id);
                }
            }

            return View(cart);
        }

        // --- GIỮ NGUYÊN CÁC HÀM CÒN LẠI ---
        [HttpPost]
        public IActionResult PlaceOrder(string FullName, string Phone, string Address, string PaymentMethod, string VoucherCode, string Note)
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson)) return RedirectToAction("Index");

            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);

            // === 🔴 Dùng kiểu int? (Nullable int) để chấp nhận giá trị Null nếu là khách vãng lai ===
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == 0) userId = null; // Bảo vệ nếu hệ thống tự gán số 0

            // =========================================================================
            // === 🔴 BƯỚC THÊM MỚI 1: BỐC SỐ BÀN TỪ SESSION MÀ KHÁCH VỪA QUÉT QR ===
            // =========================================================================
            int tableNumber = HttpContext.Session.GetInt32("TableNumber") ?? 0;

            decimal total = cart.Sum(x => x.Price * x.Quantity);
            decimal discount = CalculateDiscount(VoucherCode, total);
            decimal finalTotal = total - discount;

            var newOrder = new Order
            {
                UserId = userId, // Nếu null thì EF tự hiểu là ném giá trị NULL xuống Database
                CustomerName = FullName,
                Phone = Phone,

                // =========================================================================
                // === 🔴 BƯỚC THÊM MỚI 2: ĐỒNG BỘ ĐỊA CHỈ VÀ SỐ BÀN DỰA VÀO LUỒNG QR ===
                // =========================================================================
                // Nếu tableNumber > 0 (Khách ngồi tại quán), tự động điền địa chỉ phục vụ tại bàn
                // Ngược lại, nếu bằng 0 (Đặt mang về/Ship), giữ nguyên logic nạp địa chỉ khách điền kèm Ghi chú
                Address = tableNumber > 0
                    ? $"Ăn tại bàn số {tableNumber}" + (string.IsNullOrEmpty(Note) ? "" : $" (Ghi chú: {Note})")
                    : Address + (string.IsNullOrEmpty(Note) ? "" : $" (Ghi chú: {Note})"),

                // Gán mã số bàn vào cột TableNumber trong bảng Orders dưới SQL Server của fen
                TableNumber = tableNumber,

                TotalAmount = (decimal)finalTotal,
                PaymentMethod = PaymentMethod,
                OrderDate = DateTime.Now,
                Status = 0
            };

            try
            {
                _db.Orders.Add(newOrder);
                _db.SaveChanges(); // Lưu bảng Order trước để sinh ra newOrder.Id

                foreach (var item in cart)
                {
                    _db.OrderDetails.Add(new OrderDetail
                    {
                        OrderId = newOrder.Id,
                        BurgerId = item.BurgerId,
                        Quantity = item.Quantity,
                        Price = (decimal)item.Price
                    });
                }
                _db.SaveChanges(); // Lưu chi tiết đơn hàng

                // =========================================================================
                // === 🔴 BƯỚC THÊM MỚI 3: XOÁ SỐ BÀN TRONG SESSION KHI ĐÃ ĐẶT ĐƠN THÀNH CÔNG ===
                // Đảm bảo trình duyệt sạch sẽ để không ảnh hưởng đến lượt quét chọn bàn sau này
                // =========================================================================
                HttpContext.Session.Remove("TableNumber");

                // Luồng rẽ nhánh điều hướng động sau khi lưu DB thành công
                if (PaymentMethod == "Banking")
                {
                    return RedirectToAction("PaymentInstruction", new { orderId = newOrder.Id });
                }

                HttpContext.Session.Remove("Cart");
                TempData["Success"] = "Đặt hàng thành công!";
                return RedirectToAction("OrderSuccess");
            }
            catch (Exception ex)
            {
                // Ghi lại lỗi thực tế ra tab Output của Visual Studio để kiểm tra nếu còn vướng
                Console.WriteLine("LỖI LƯU ĐƠN: " + ex.Message);
                if (ex.InnerException != null) Console.WriteLine("CHI TIẾT: " + ex.InnerException.Message);

                ViewBag.UserFullName = FullName;
                ViewBag.UserPhone = Phone;
                ViewBag.UserAddress = Address;
                ViewBag.UserNote = Note;
                ViewBag.Error = "Lỗi hệ thống: " + (ex.InnerException != null ? ex.InnerException.Message : ex.Message);

                return View("Checkout", cart);
            }
        }

        public IActionResult PaymentInstruction(int orderId)
        {
            if (orderId == 0) return RedirectToAction("Index", "Home");

            var order = _db.Orders.FirstOrDefault(o => o.Id == orderId);
            if (order == null) return RedirectToAction("Index", "Home");

            return View(order);
        }

        public IActionResult OrderSuccess()
        {
            HttpContext.Session.Remove("Cart");
            return View();
        }

        private decimal CalculateDiscount(string code, decimal total)
        {
            if (string.IsNullOrEmpty(code)) return 0;
            var upperCode = code.Trim().ToUpper();
            if (upperCode == "BURGER50") return 50000;
            if (upperCode == "NEWKING20") return total * 0.2m;
            return 0;
        }

        [HttpPost]
        public IActionResult AddToCart(int id, string name, decimal price, string image)
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            List<CartItem> cart = string.IsNullOrEmpty(cartJson) ? new List<CartItem>() : JsonConvert.DeserializeObject<List<CartItem>>(cartJson);
            var item = cart.Find(p => p.BurgerId == id);
            if (item != null) item.Quantity++;
            else cart.Add(new CartItem { BurgerId = id, Name = name, Price = price, ImageUrl = image, Quantity = 1 });
            HttpContext.Session.SetString("Cart", JsonConvert.SerializeObject(cart));
            return Json(new { success = true, totalItems = cart.Sum(x => x.Quantity) });
        }

        [HttpGet]
        public IActionResult GetCartCount()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson)) return Json(0);
            return Json(JsonConvert.DeserializeObject<List<CartItem>>(cartJson).Sum(x => x.Quantity));
        }

        [HttpPost]
        public IActionResult ApplyVoucher(string code)
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson)) return Json(new { success = false, message = "Giỏ hàng trống!" });
            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);
            decimal total = cart.Sum(x => x.Price * x.Quantity);
            decimal discount = CalculateDiscount(code, total);
            return Json(new { success = discount > 0, discount = discount.ToString("N0"), finalTotal = (total - discount).ToString("N0"), message = discount > 0 ? "Áp dụng thành công!" : "Mã không hợp lệ" });
        }

        [HttpPost]
        public IActionResult UpdateQuantity(int id, int delta)
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson)) return Json(new { success = false });
            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);
            var item = cart.Find(x => x.BurgerId == id);
            if (item != null) { item.Quantity += delta; if (item.Quantity <= 0) cart.Remove(item); }
            HttpContext.Session.SetString("Cart", JsonConvert.SerializeObject(cart));
            return Json(new { success = true });
        }

        [HttpPost]
        public IActionResult RemoveItem(int id)
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson)) return Json(new { success = false });
            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);
            var item = cart.Find(x => x.BurgerId == id);
            if (item != null) cart.Remove(item);
            HttpContext.Session.SetString("Cart", JsonConvert.SerializeObject(cart));
            return Json(new { success = true });
        }
        [HttpPost]
        public IActionResult PlaceOrderAtTableJson()
        {
            // 1. Kiểm tra giỏ hàng
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson))
            {
                return Json(new { success = false, message = "Giỏ hàng của bạn đang trống!" });
            }
            var cart = JsonConvert.DeserializeObject<List<CartItem>>(cartJson);

            // 2. Bốc số bàn từ Session ra
            int tableNumber = HttpContext.Session.GetInt32("TableNumber") ?? 0;
            if (tableNumber == 0)
            {
                return Json(new { success = false, message = "Không tìm thấy thông tin số bàn. Vui lòng quét lại mã QR!" });
            }

            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == 0) userId = null;

            decimal total = cart.Sum(x => x.Price * x.Quantity);

            // 3. TỰ ĐỘNG KHỞI TẠO THÔNG TIN MẶC ĐỊNH CHO KHÁCH TẠI BÀN 🚀
            var newOrder = new Order
            {
                UserId = userId,
                CustomerName = $"Khách tại Bàn {tableNumber}", // Tự điền tên bàn
                Phone = "0900000000",                         // SĐT mặc định hoặc bỏ trống tùy DB
                Address = $"Phục vụ ăn tại bàn số {tableNumber}",
                TableNumber = tableNumber,
                TotalAmount = total,

                // Mặc định cho chọn Banking (Chuyển khoản) hoặc COD (Trả tiền tại quầy) tùy fen thích gán mặc định cái nào nhé
                PaymentMethod = "Banking",

                OrderDate = DateTime.Now,
                Status = 0 // Chờ duyệt
            };

            try
            {
                _db.Orders.Add(newOrder);
                _db.SaveChanges(); // Lưu đơn hàng trước

                // 4. Lưu chi tiết các món ăn Burger
                foreach (var item in cart)
                {
                    _db.OrderDetails.Add(new OrderDetail
                    {
                        OrderId = newOrder.Id,
                        BurgerId = item.BurgerId,
                        Quantity = item.Quantity,
                        Price = (decimal)item.Price
                    });
                }
                _db.SaveChanges(); // Lưu chi tiết

                // 5. ĐẶT ĐƠN THÀNH CÔNG -> DỌA SẠCH BÀN VÀ GIỎ HÀNG TRONG SESSION
                HttpContext.Session.Remove("TableNumber");
                HttpContext.Session.Remove("Cart");

                // Trả kết quả về cho Ajax ở Bước 1 điều hướng khách đi thẳng tới trang thanh toán
                return Json(new
                {
                    success = true,
                    orderId = newOrder.Id,
                    isBanking = (newOrder.PaymentMethod == "Banking")
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi lưu đơn hệ thống: " + ex.Message });
            }
        }
    }
}