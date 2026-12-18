namespace Zapateria.Models
{
    public class Product : BaseEntity
    {
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Sku { get; set; } = null!;
        public string Slug { get; set; } = null!;
        public string Gender { get; set; } = "men";   // "men" / "women"
        public string Origin { get; set; } = "IT";    // ölkə kodu (Country.Code)
        public Country? Country { get; set; }
        public decimal Price { get; set; }
        public decimal? OldPrice { get; set; }
        public string MainImage { get; set; } = null!;
        public string? HoverImage { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsFeatured { get; set; }
        // "Populyar" sıralaması baxış sayına görədir
        public int ViewCount { get; set; }

        //relations
        public int BrandId { get; set; }
        public Brand Brand { get; set; } = null!;
        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;
        public int? MaterialId { get; set; }
        public Material? Material { get; set; }

        public List<ProductImage> Images { get; set; } = new();
        public List<ProductSize> ProductSizes { get; set; } = new();
        public List<ProductColor> ProductColors { get; set; } = new();
    }

    public class ProductImage
    {
        public int Id { get; set; }
        public string Image { get; set; } = null!;
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
    }

    public class ProductSize
    {
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
        public int SizeId { get; set; }
        public Size Size { get; set; } = null!;
        public bool InStock { get; set; } = true;
    }

    public class ProductColor
    {
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;
        public int ColorId { get; set; }
        public Color Color { get; set; } = null!;
    }
}
