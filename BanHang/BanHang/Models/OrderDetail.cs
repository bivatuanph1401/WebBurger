namespace BanHang.Models
{
    public class OrderDetail
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int MatHangId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }
}