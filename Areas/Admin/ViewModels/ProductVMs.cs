using System.ComponentModel.DataAnnotations;
using Zapateria.Models;

namespace Zapateria.Areas.Admin.ViewModels
{
    public class ProductListVM
    {
        public List<ProductRowVM> Products { get; set; } = new();
        public int Total { get; set; }
        public int Page { get; set; }
        public int TotalPages { get; set; }
        public string? Q { get; set; }
        public string? Filter { get; set; }
    }

    public class ProductRowVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Sku { get; set; } = "";
        public string BrandName { get; set; } = "";
        public string MainImage { get; set; } = "";
        public string Gender { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public decimal Price { get; set; }
        public decimal? OldPrice { get; set; }
        public bool IsActive { get; set; }
        public bool IsFeatured { get; set; }
        public List<int> OutSizes { get; set; } = new();
        public bool AnyInStock { get; set; }
    }

    // product-create / product-edit forması (sahə adları şablondakı name atributları ilədir)
    public class ProductFormVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad mütləqdir"), MaxLength(150)]
        public string Name { get; set; } = "";
        [Required(ErrorMessage = "Təsvir mütləqdir")]
        public string Description { get; set; } = "";
        public int? MaterialId { get; set; }
        [Required(ErrorMessage = "SKU mütləqdir"), MaxLength(40)]
        public string Sku { get; set; } = "";
        [MaxLength(180), RegularExpression("[a-z0-9-]+", ErrorMessage = "Slug yalnız kiçik latın hərfləri, rəqəm və tiredən ibarət olmalıdır")]
        public string? Slug { get; set; }
        [Required(ErrorMessage = "Brend seçin")]
        public int? BrandId { get; set; }
        public string Gender { get; set; } = "men";
        [Required(ErrorMessage = "Kateqoriya seçin")]
        public int? CategoryId { get; set; }
        public string Origin { get; set; } = "IT";
        [Required(ErrorMessage = "Qiymət mütləqdir"), Range(0.0, 100000.0, ErrorMessage = "Qiymət düzgün deyil")]
        public decimal? Price { get; set; }
        [Range(0.0, 100000.0, ErrorMessage = "Köhnə qiymət düzgün deyil")]
        public decimal? OldPrice { get; set; }
        public List<int> ColorIds { get; set; } = new();
        public List<ProductSizeInputVM> Sizes { get; set; } = new();
        public IFormFile? MainImage { get; set; }
        public IFormFile? HoverImage { get; set; }
        public List<IFormFile>? Images { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsFeatured { get; set; }

        // Görünüş üçün
        public string? ExistingMainImage { get; set; }
        public string? ExistingHoverImage { get; set; }
        public List<string> ExistingImages { get; set; } = new();
        public List<Brand> Brands { get; set; } = new();
        public List<Country> Countries { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public List<Material> Materials { get; set; } = new();
        public List<Color> Colors { get; set; } = new();
    }

    public class ProductSizeInputVM
    {
        public int SizeId { get; set; }
        public int Eu { get; set; }
        public bool IsSelected { get; set; }
        public bool InStock { get; set; } = true;
    }
}
