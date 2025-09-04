namespace SmartInventorySystem.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<Product> LowStockProducts { get; set; }
        public List<Order> PendingOrders { get; set; }
    }
}
