using System.ComponentModel.DataAnnotations;

namespace hamburger.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Tên danh mục")]
        public string Name { get; set; } // Ví dụ: "Món mới", "Combo", "Bán chạy"

        // Liên kết: Một danh mục có nhiều món ăn
        public virtual ICollection<Burger> Burgers { get; set; }
    }
}