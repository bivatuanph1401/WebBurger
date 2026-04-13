namespace hamburger.Models
{
    public class MenuViewModel
    {
        // Gán giá trị mặc định cho List để tránh lỗi NullReference
        public List<Burger> AllBurgers { get; set; } = new List<Burger>();
        public List<Category> Categories { get; set; } = new List<Category>();
    }
}