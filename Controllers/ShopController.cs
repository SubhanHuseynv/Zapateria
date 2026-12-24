using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Services.Implementations;
using Zapateria.Services.Interfaces;
using Zapateria.Utilities.Helpers;
using Zapateria.ViewModels;

namespace Zapateria.Controllers
{
    public class ShopController : Controller
    {
        private const int PageSize = 12;
        private readonly AppDbContext _context;

        private readonly CatalogCache _cache;
        private readonly ViewCounter _views;
        private readonly ILayoutService _layout;

        public ShopController(AppDbContext context, CatalogCache cache, ViewCounter views, ILayoutService layout)
        {
            _context = context;
            _cache = cache;
            _views = views;
            _layout = layout;
        }

        public async Task<IActionResult> Index([FromQuery] ShopFilterVM filter)
        {
            filter.Normalize();
            IQueryable<Product> query = _context.Products.Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(filter.Q))
            {
                string pattern = Ui.LikePattern(filter.Q);
                query = query.Where(p => EF.Functions.ILike(p.Name, pattern, "\\")
                                      || EF.Functions.ILike(p.Sku, pattern, "\\")
                                      || EF.Functions.ILike(p.Brand.Name, pattern, "\\"));
            }
            if (!string.IsNullOrEmpty(filter.Gender))
                query = query.Where(p => p.Gender == filter.Gender);
            if (!string.IsNullOrEmpty(filter.Style))
                query = query.Where(p => p.Category.FilterValue == filter.Style);
            if (filter.Size.Count > 0)
                query = query.Where(p => p.ProductSizes.Any(ps => ps.InStock && filter.Size.Contains(ps.Size.Eu)));
            if (filter.Color.Count > 0)
                query = query.Where(p => p.ProductColors.Any(pc => filter.Color.Contains(pc.Color.Key)));
            if (filter.Min.HasValue)
                query = query.Where(p => p.Price >= filter.Min);
            if (filter.Max.HasValue)
                query = query.Where(p => p.Price <= filter.Max);
            if (filter.Sale == 1)
                query = query.Where(p => p.OldPrice != null && p.OldPrice > p.Price);

            query = filter.Sort switch
            {
                "popular" => query.OrderByDescending(p => p.ViewCount).ThenByDescending(p => p.Id),
                "price-asc" => query.OrderBy(p => p.Price).ThenByDescending(p => p.Id),
                "price-desc" => query.OrderByDescending(p => p.Price).ThenByDescending(p => p.Id),
                _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
            };

            string cacheKey = filter.CacheKey();
            int total = int.Parse(await _cache.GetAsync("shop-total:" + cacheKey, async () => (await query.CountAsync()).ToString()));
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            filter.Page = Math.Clamp(filter.Page, 1, totalPages);

            var categories = await _layout.GetMenuCategoriesAsync();

            ShopVM vm = new()
            {
                Filter = filter,
                Total = total,
                TotalPages = totalPages,
                Products = await _cache.GetAsync($"shop:{cacheKey}|{filter.Sort}|{filter.Page}", () =>
                    query.Skip((filter.Page - 1) * PageSize).Take(PageSize).ToCards().ToListAsync()),
                GenderCategories = categories.Where(c => c.FilterKey == "gender").ToList(),
                StyleCategories = categories.Where(c => c.FilterKey == "style").ToList(),
                Sizes = await _cache.GetAsync("sizes", () => _context.Sizes.AsNoTracking().OrderBy(s => s.Eu).ToListAsync()),
                Colors = await _cache.GetAsync("colors", () => _context.Colors.AsNoTracking().OrderBy(c => c.Id).ToListAsync()),
            };
            vm.Title = filter.Sale == 1 ? "Endirimlər"
                : categories.FirstOrDefault(c => c.FilterValue == filter.Style && c.FilterKey == "style" && string.IsNullOrEmpty(filter.Gender))?.Name
                ?? categories.FirstOrDefault(c => c.FilterValue == filter.Gender && c.FilterKey == "gender" && string.IsNullOrEmpty(filter.Style))?.Name
                ?? "Kolleksiya";
            return View(vm);
        }

        // Köhnə ünvan /shop/details/{id} → 301 ilə /shop/{slug} (axtarış sistemləri və paylaşılmış linklər üçün)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id < 1) return BadRequest();
            string? slug = await _context.Products.Where(p => p.Id == id && p.IsActive).Select(p => p.Slug).FirstOrDefaultAsync();
            if (slug is null) return NotFound();
            return RedirectPermanent(Ui.ProductUrl(slug) + Request.QueryString);
        }

        [HttpGet("shop/{slug:regex(^[[a-z0-9-]]+$)}")]
        public async Task<IActionResult> Item(string slug)
        {
            ProductDetailVM[] found = await _cache.GetAsync("product:" + slug, () => LoadDetailAsync(slug));
            if (found.Length == 0) return NotFound();

            // Baxış sayı "Populyar" sıralaması üçündür
            _views.Add(found[0].Product.Id);
            return View("Details", found[0]);
        }

        // Tapılmayan məhsul üçün boş massiv qaytarır (nəticə yaddaşda saxlanılır)
        private async Task<ProductDetailVM[]> LoadDetailAsync(string slug)
        {
            Product? product = await _context.Products.AsNoTracking()
                .Include(p => p.Brand)
                .Include(p => p.Country)
                .Include(p => p.Category)
                .Include(p => p.Material)
                .Include(p => p.Images)
                .Include(p => p.ProductSizes).ThenInclude(ps => ps.Size)
                .Include(p => p.ProductColors).ThenInclude(pc => pc.Color)
                .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);
            if (product is null) return Array.Empty<ProductDetailVM>();

            var images = new List<string> { product.MainImage };
            if (!string.IsNullOrEmpty(product.HoverImage)) images.Add(product.HoverImage);
            images.AddRange(product.Images.OrderBy(i => i.Id).Select(i => i.Image));

            ProductDetailVM vm = new()
            {
                Product = product,
                Images = images,
                GenderCategory = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.FilterKey == "gender" && c.FilterValue == product.Gender),
                Related = await _context.Products
                    .Where(p => p.IsActive && p.Id != product.Id && p.CategoryId == product.CategoryId && p.Gender == product.Gender)
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(4)
                    .ToCards()
                    .ToListAsync()
            };
            return new[] { vm };
        }

        // İstək siyahısı: "wishlist" cookie-sindəki id-lər (məs. 1-4-7)
        [Route("wishlist")]
        public async Task<IActionResult> Wishlist()
        {
            var ids = (Request.Cookies["wishlist"] ?? "")
                .Split('-', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => int.TryParse(x, out int n) ? n : 0)
                .Where(n => n > 0)
                .Distinct()
                .Take(100)
                .ToList();

            var products = ids.Count == 0
                ? new List<ProductCardVM>()
                : await _context.Products.Where(p => p.IsActive && ids.Contains(p.Id)).ToCards().ToListAsync();

            // cookie-dəki sıra ilə (son əlavə olunan birinci)
            products = products.OrderBy(p => ids.IndexOf(p.Id)).ToList();
            return View(products);
        }
    }
}
