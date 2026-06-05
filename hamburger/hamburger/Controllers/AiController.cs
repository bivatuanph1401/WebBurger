using hamburger.Data;
using hamburger.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace hamburger.Controllers
{
    public class AiController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IHttpClientFactory _httpClientFactory;

        // 🚨 DÁN CÁI MÃ API KEY MỚI TINH KHỞI TẠO TỪ DỰ ÁN MỚI VÀO ĐÂY
        private readonly string _apiKey = "AQ.Ab8RN6Kl6eKsEiuDhT8eGzTbr8U8TiDNNeREySyFiIcLIOKetg";

        public AiController(ApplicationDbContext db, IHttpClientFactory httpClientFactory)
        {
            _db = db;
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public IActionResult Chat()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChatWithAI(string userMessage)
        {
            try
            {
                var client = _httpClientFactory != null ? _httpClientFactory.CreateClient() : new HttpClient();

                // Gọi thẳng model gemini-1.5-flash trên cổng v1 ổn định
                var url = $"https://generativelanguage.googleapis.com/v1/models/gemini-1.5-flash:generateContent?key={_apiKey}";

                // Bối cảnh đã được thu gọn tối đa để tiết kiệm Token, tránh bị bóp băng thông
                string promptContext = "Bạn là CHOMPY AI Assistant của quán Burger CHOMPY. Quy tắc bắt buộc: Khi gợi ý món, ở CUỐI CÂU phải đính kèm mã '[RECOMMEND: ID]'. Thực đơn: ID=1: Burger Bò Cổ Điển (55k), ID=2: Burger Gà Giòn Phô Mai (60k), ID=3: Khoai Tây Chiên (30k), ID=4: Combo Tiết Kiệm (75k). Trả lời ngắn gọn, xưng CHOMPY, gọi khách là Fen.";

                string safeUserMessage = userMessage.Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
                string combinedPrompt = $"[HƯỚNG DẪN HỆ THỐNG: {promptContext}] Khách nhắn: {safeUserMessage}";

                string jsonPayload = $@"{{
                    ""contents"": [
                        {{
                            ""parts"": [
                                {{
                                    ""text"": ""{combinedPrompt}""
                                }}
                            ]
                        }}
                    ]
                }}";

                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
                var response = await client.PostAsync(url, content);

                if (response.IsSuccessStatusCode)
                {
                    var jsonResponse = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(jsonResponse);

                    var botResponse = doc.RootElement
                        .GetProperty("candidates")[0]
                        .GetProperty("content")
                        .GetProperty("parts")[0]
                        .GetProperty("text").GetString();

                    return Json(new { success = true, reply = botResponse });
                }

                var errorContent = await response.Content.ReadAsStringAsync();
                return Json(new { success = false, reply = $"Google API từ chối: {errorContent}" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, reply = $"Lỗi hệ thống: {ex.Message}" });
            }
        }

        // Hàm vẽ Card Món Ăn giữ nguyên hoạt động mượt mà
        [HttpGet]
        public IActionResult GetRecommendedProductsHtml(string ids)
        {
            try
            {
                if (string.IsNullOrEmpty(ids)) return Content("");
                var idList = ids.Split(',').Select(int.Parse).ToList();

                var products = _db.Burgers.Where(p => idList.Contains(p.Id)).ToList();
                if (!products.Any()) return Content("");

                string htmlResult = "<div class='d-flex flex-wrap gap-2 mt-2 justify-content-start'>";
                foreach (var p in products)
                {
                    htmlResult += $@"
                        <div class='card text-dark border-0 shadow-sm p-2' style='width: 170px; border-radius: 12px; background: #fff;'>
                            <img src='{p.ImageUrl}' class='card-img-top rounded' style='height: 90px; object-fit: cover;'>
                            <div class='card-body p-1 text-center'>
                                <p class='fw-bold small mb-1 text-truncate'>{p.Name}</p>
                                <p class='text-danger fw-bold small mb-2'>{p.Price.ToString("N0")} đ</p>
                                <button class='btn btn-warning btn-sm fw-bold w-100 rounded-pill text-white btn-add-to-cart-ai' data-id='{p.Id}'>
                                    <i class='fa-solid fa-cart-plus me-1'></i>Thêm giỏ
                                </button>
                            </div>
                        </div>";
                }
                htmlResult += "</div>";
                return Content(htmlResult);
            }
            catch
            {
                return Content("");
            }
        }
    }
}