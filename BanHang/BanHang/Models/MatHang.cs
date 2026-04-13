using System.ComponentModel.DataAnnotations;

namespace BanHang.Models
{
    public class MatHang
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string Name { get; set; }
        public decimal Price { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }

        // Khóa ngoại nối với DanhMuc
        public int DanhMucId { get; set; }
        public DanhMuc? DanhMuc { get; set; }
    }
}