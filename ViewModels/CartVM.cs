using System.ComponentModel.DataAnnotations;

namespace Zapateria.ViewModels
{
    public class CartItemVM
    {
        public string Key { get; set; } = null!;
        public int ProductId { get; set; }
        public string Name { get; set; } = null!;
        public string Slug { get; set; } = "";
        public string BrandName { get; set; } = "";
        public string Sku { get; set; } = "";
        public string Image { get; set; } = null!;
        public int Size { get; set; }
        public int? ColorId { get; set; }
        public string? ColorName { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal => UnitPrice * Quantity;

        // Məhsul deaktiv olub, ölçü bitib və s. — belə sətir sifarişə daxil edilmir
        public string? Problem { get; set; }
    }

    public class CartVM
    {
        public List<CartItemVM> Items { get; set; } = new();
        public decimal DeliveryFee { get; set; }
        public string DeliveryNote { get; set; } = "";

        public List<CartItemVM> ValidItems => Items.Where(i => i.Problem == null).ToList();
        public bool HasProblems => Items.Any(i => i.Problem != null);
        public int Count => ValidItems.Sum(i => i.Quantity);
        public decimal Subtotal => ValidItems.Sum(i => i.LineTotal);
        public decimal Total => ValidItems.Count == 0 ? 0 : Subtotal + DeliveryFee;
    }

    public class CheckoutVM
    {
        [Required(ErrorMessage = "Ad və soyadı yazın"), MaxLength(100, ErrorMessage = "Ən çox 100 simvol")]
        public string CustomerName { get; set; } = "";

        [Required(ErrorMessage = "Telefon nömrəsini yazın"), MaxLength(30, ErrorMessage = "Telefon nömrəsi çox uzundur")]
        [RegularExpression(@"^\+?[0-9 ()\-]{9,30}$", ErrorMessage = "Telefon nömrəsi düzgün deyil (məs. 055 123 45 67)")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Çatdırılma ünvanını yazın"), MaxLength(300, ErrorMessage = "Ən çox 300 simvol")]
        public string Address { get; set; } = "";

        [MaxLength(500, ErrorMessage = "Ən çox 500 simvol")]
        public string? Note { get; set; }

        // Formanın birdəfəlik nömrəsi: eyni forma iki dəfə göndərilsə bir sifariş yaranır
        public string? FormId { get; set; }

        public CartVM Cart { get; set; } = new();
    }

    public class OrderSuccessVM
    {
        public string Number { get; set; } = null!;
        public decimal Total { get; set; }
        public int ItemCount { get; set; }
        public string WhatsAppNumber { get; set; } = "";
    }
}
