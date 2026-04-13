using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace hamburger.Models
{
    public class Burger
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)] // Giới hạn tên món cho đẹp database
        public string Name { get; set; }

        public string? Description { get; set; } // Thêm dấu ? để cho phép trống nếu muốn

        [Range(0, double.MaxValue)]
        // SỬA TẠI ĐÂY: Thêm dòng Column để SQL biết đây là số tiền
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        public string? ImageUrl { get; set; }

        // --- CÁC THUỘC TÍNH ĐỂ PHÂN LOẠI NHANH TRÊN TRANG CHỦ ---
        public bool IsNew { get; set; }
        public bool IsBestSeller { get; set; }
        public bool IsCombo { get; set; }

        // --- KHÓA NGOẠI LIÊN KẾT BẢNG CATEGORY ---
        public int CategoryId { get; set; }

        [ForeignKey("CategoryId")]
        public virtual Category? Category { get; set; }
    }
}