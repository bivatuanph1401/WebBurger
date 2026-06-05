using System.ComponentModel.DataAnnotations;

namespace hamburger.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập Email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        public string Password { get; set; }

        // Cho phép null để không bắt buộc nhập lúc đăng ký
        public string? Phone { get; set; }

        public string? Address { get; set; }

        // Để string? và không dùng Required để tránh lỗi Validation khi gửi Form
        public string? Role { get; set; } = "User";

        public bool IsActive { get; set; } = false;
    }
}