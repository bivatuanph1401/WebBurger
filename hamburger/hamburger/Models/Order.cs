namespace hamburger.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Order
{
    [Key]
    public int Id { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Tên khách hàng là bắt buộc")]
    public string CustomerName { get; set; }

    [Required(ErrorMessage = "Số điện thoại là bắt buộc")]
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
    public string Phone { get; set; }

    public string Address { get; set; } // Bỏ dấu ? vì giao hàng thì phải có địa chỉ

    public decimal TotalAmount { get; set; }

    public int Status { get; set; } = 0;

    public int TableNumber { get; set; } = 0; // Để mặc định là 0 thay vì null

    // Gắn chặt với UserId để quản lý lịch sử đơn hàng
    public int? UserId { get; set; }

    [ForeignKey("UserId")]
    public virtual User User { get; set; }

    // Hình thức thanh toán (COD / Banking)
    public string PaymentMethod { get; set; } = "COD";

    public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
}