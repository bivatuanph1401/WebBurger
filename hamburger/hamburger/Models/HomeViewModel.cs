using System.Collections.Generic;

namespace hamburger.Models
{
    public class HomeViewModel
    {
        // Danh sách các món mới ra lò
        public List<Burger> NewArrivals { get; set; } = new List<Burger>();

        // Danh sách các món bán chạy nhất
        public List<Burger> BestSellers { get; set; } = new List<Burger>();

        // Danh sách các gói Combo tiết kiệm
        public List<Burger> Combos { get; set; } = new List<Burger>();
    }
}