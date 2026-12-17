using Zapateria.Models;

namespace Zapateria.Areas.Admin.ViewModels
{
    public class OrderListVM
    {
        public OrderStatus? Status { get; set; }
        public string? Q { get; set; }
        public int Page { get; set; }
        public int TotalPages { get; set; }
        public int Total { get; set; }
        public Dictionary<OrderStatus, int> Counts { get; set; } = new();
        public List<OrderRowVM> Orders { get; set; } = new();
    }

    public class OrderRowVM
    {
        public int Id { get; set; }
        public string Number => $"ZP-{Id:D5}";
        public string CustomerName { get; set; } = null!;
        public string Phone { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public OrderStatus Status { get; set; }
        public decimal Total { get; set; }
        public int ItemCount { get; set; }
    }
}
