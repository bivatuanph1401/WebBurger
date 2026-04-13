using System.Text.Json;

namespace BanHang.Helpers
{
    public static class SessionExtensions
    {
        // Hàm dùng để lưu một đối tượng (List, Class) vào Session dưới dạng chuỗi JSON
        public static void Set<T>(this ISession session, string key, T value)
        {
            session.SetString(key, JsonSerializer.Serialize(value));
        }

        // Hàm dùng để lấy chuỗi JSON từ Session và biến nó ngược lại thành đối tượng (List, Class)
        public static T? Get<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default : JsonSerializer.Deserialize<T>(value);
        }
    }
}