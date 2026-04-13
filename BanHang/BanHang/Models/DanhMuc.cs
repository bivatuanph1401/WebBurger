using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema; // 1. Thêm dòng này để dùng được [Table]

namespace BanHang.Models
{
    [Table("DanhMucs")] // 2. Thêm dòng này để ép nó tìm đúng bảng 'DanhMucs' trong SQL
    public class DanhMuc
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên danh mục không được để trống")]
        [Display(Name = "Tên danh mục")]
        public string Name { get; set; }

        // Liên kết với bảng MatHang
        public List<MatHang>? MatHangs { get; set; }
    }
}