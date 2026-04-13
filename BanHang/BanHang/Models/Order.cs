using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity; // Cần thiết để nhận diện IdentityUser

namespace BanHang.Models
{
    public class Order
    {
        public int Id { get; set; }

        public DateTime OrderDate { get; set; }

        public string UserId { get; set; } // Khóa ngoại lưu ID người dùng

        // ĐÂY LÀ DÒNG QUAN TRỌNG NHẤT:
        // Thuộc tính liên kết (Navigation Property) để lấy thông tin chi tiết của User
        public virtual IdentityUser? User { get; set; }

        public decimal TotalAmount { get; set; }

        public string Status { get; set; } // Ví dụ: "Đang chờ xử lý", "Đã xác nhận"

        // Nếu bạn muốn lấy thêm danh sách món hàng trong đơn hàng này thì thêm dòng dưới (tùy chọn)
        // public virtual ICollection<OrderDetail>? OrderDetails { get; set; }
    }
}