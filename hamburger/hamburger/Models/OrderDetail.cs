using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace hamburger.Models
{
    public class OrderDetail
    {
        [Key]
        public int Id { get; set; }

        // Khóa ngoại nối tới bảng Order
        [Required]
        public int OrderId { get; set; }

        [ForeignKey("OrderId")]
        public virtual Order Order { get; set; }

        // Khóa ngoại nối tới bảng Burgers (Sản phẩm)
        [Required]
        public int BurgerId { get; set; }

        [ForeignKey("BurgerId")]
        public virtual Burger Burger { get; set; }

        // Lưu lại tên và giá tại thời điểm mua (đề phòng sau này bạn đổi giá Burger)
        [NotMapped]
        public string ProductName { get; set; }

        public decimal Price { get; set; }

        [Required]
        public int Quantity { get; set; }

        // Thành tiền = Giá * Số lượng
        public decimal Total => Price * Quantity;
    }
}