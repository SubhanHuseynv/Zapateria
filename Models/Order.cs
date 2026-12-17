using System.ComponentModel.DataAnnotations.Schema;

namespace Zapateria.Models
{
    public enum OrderStatus
    {
        New = 0,        // Yeni
        Confirmed = 1,  // Təsdiqləndi
        Shipped = 2,    // Göndərildi
        Delivered = 3,  // Çatdırıldı
        Cancelled = 4   // Ləğv edildi
    }

    public class Order : BaseEntity
    {
        public string CustomerName { get; set; } = null!;
        public string Phone { get; set; } = null!;
        public string Address { get; set; } = null!;
        public string? Note { get; set; }          // müştərinin qeydi
        public string? AdminNote { get; set; }     // yalnız admində görünür

        public OrderStatus Status { get; set; } = OrderStatus.New;
        public DateTime? UpdatedAt { get; set; }

        // Məbləğlər sifariş anında serverdə hesablanır və sabit saxlanılır
        public decimal Subtotal { get; set; }
        public decimal DeliveryFee { get; set; }
        public decimal Total { get; set; }

        public List<OrderItem> Items { get; set; } = new();

        [NotMapped]
        public string Number => $"ZP-{Id:D5}";
    }

    // Məhsul sonradan dəyişsə və ya silinsə də sifarişdə o anki ad, qiymət və şəkil qalır
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;

        public int? ProductId { get; set; }
        public Product? Product { get; set; }

        public string ProductName { get; set; } = null!;
        public string Sku { get; set; } = null!;
        public string Image { get; set; } = null!;
        public int Size { get; set; }
        public string? ColorName { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }

        [NotMapped]
        public decimal LineTotal => UnitPrice * Quantity;
    }
}
