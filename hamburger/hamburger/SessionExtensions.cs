using Microsoft.AspNetCore.Http;
using System.Text.Json;

namespace hamburger
{
    public static class SessionExtensions
    {
        // Hàm lưu Object phức tạp (như danh sách món ăn) vào Session
        public static void SetObjectAsJson(this ISession session, string key, object value)
        {
            session.SetString(key, JsonSerializer.Serialize(value));
        }

        // Hàm bốc dữ liệu Object từ Session ra (Giải quyết dứt điểm lỗi đỏ lúc nãy)
        public static T GetObjectFromJson<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default : JsonSerializer.Deserialize<T>(value);
        }
    }
}