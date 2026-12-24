using Zapateria.Models;
using Zapateria.Utilities.Helpers;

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

        // Ünvan sətrindən gələn dəyərləri məhdudlaşdırır: uzun siyahılar və qəribə simvollar bazaya çatmır
        public void Normalize()
        {
            string q = Ui.CleanText(Q);
            Q = q.Length == 0 ? null : q[..Math.Min(q.Length, 80)];
            Gender = IsKey(Gender) ? Gender : null;
            Style = IsKey(Style) ? Style : null;
            Color = Color.Where(IsKey).Distinct().Take(30).ToList();
            // Naməlum sıralama standart sayılır
            if (Sort is not ("popular" or "price-asc" or "price-desc")) Sort = null;
            Size = Size.Where(s => s is > 0 and < 100).Distinct().Take(30).ToList();
        }

        // Eyni filtr həmişə eyni açarı verir (sıralama və səhifə ayrıca əlavə olunur)
        public string CacheKey() => string.Join("|", Gender, Style, Sale == 1 ? 1 : 0, Min, Max,
            string.Join(",", Size.OrderBy(s => s)), string.Join(",", Color.OrderBy(c => c, StringComparer.Ordinal)), Q?.ToLowerInvariant());

        private static bool IsKey(string? value) =>
            !string.IsNullOrEmpty(value) && value.Length <= 60 && value.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-');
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
