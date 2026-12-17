using Zapateria.Models;

namespace Zapateria.ViewModels
{
    // Kataloq filtrləri (GET): q, page, gender, style, size, color, min, max, sale=1, sort
    public class ShopFilterVM
    {
        public string? Q { get; set; }
        public int Page { get; set; } = 1;
        public string? Gender { get; set; }
        public string? Style { get; set; }
        public List<int> Size { get; set; } = new();
        public List<string> Color { get; set; } = new();
        public decimal? Min { get; set; }
        public decimal? Max { get; set; }
        public int? Sale { get; set; }
        public string? Sort { get; set; }
    }

    public class ShopVM
    {
        public ShopFilterVM Filter { get; set; } = new();
        public List<ProductCardVM> Products { get; set; } = new();
        public int Total { get; set; }
        public int TotalPages { get; set; }
        public List<Category> GenderCategories { get; set; } = new();
        public List<Category> StyleCategories { get; set; } = new();
        public List<Size> Sizes { get; set; } = new();
        public List<Color> Colors { get; set; } = new();
        public string Title { get; set; } = "Kolleksiya";
    }

    public class ProductDetailVM
    {
        public Product Product { get; set; } = null!;
        public List<string> Images { get; set; } = new();
        public List<ProductCardVM> Related { get; set; } = new();
        public Category? GenderCategory { get; set; }
    }
}
