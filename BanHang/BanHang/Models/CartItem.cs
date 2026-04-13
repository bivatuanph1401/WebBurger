namespace BanHang.Models
{
    public class CartItem
    {
        public int MatHangId { get; set; }
        public string TenMatHang { get; set; }
        public decimal Gia { get; set; }
        public int SoLuong { get; set; }
        public decimal TongTien => SoLuong * Gia;
    }
}