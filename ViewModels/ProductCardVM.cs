using Zapateria.Models;

namespace Zapateria.ViewModels
{
    // Məhsul kartı (ana səhifə, kataloq, oxşar məhsullar, istək siyahısı)
    public class ProductCardVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Slug { get; set; } = null!;
        public string BrandName { get; set; } = null!;
        public decimal Price { get; set; }
        public decimal? OldPrice { get; set; }
        public string MainImage { get; set; } = null!;
        public string? HoverImage { get; set; }
        public List<SizeChipVM> Sizes { get; set; } = new();

        public bool SoldOut => !Sizes.Any(s => s.InStock);
        public bool OnSale => OldPrice > Price;
    }

    public class SizeChipVM
    {
        public int Eu { get; set; }
        public bool InStock { get; set; }
    }

    public static class ProductCardQuery
    {
        public static IQueryable<ProductCardVM> ToCards(this IQueryable<Product> query) =>
            query.Select(p => new ProductCardVM
            {
                Id = p.Id,
                Name = p.Name,
                Slug = p.Slug,
                BrandName = p.Brand.Name,
                Price = p.Price,
                OldPrice = p.OldPrice,
                MainImage = p.MainImage,
                HoverImage = p.HoverImage,
                Sizes = p.ProductSizes.OrderBy(ps => ps.Size.Eu)
                    .Select(ps => new SizeChipVM { Eu = ps.Size.Eu, InStock = ps.InStock }).ToList()
            });
    }
}
