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

        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? Role { get; set; } = "User"; // Mặc định là khách hàng
    }
}