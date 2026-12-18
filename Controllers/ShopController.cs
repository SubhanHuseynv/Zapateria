using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;
using Zapateria.ViewModels;

namespace Zapateria.Controllers
{
    public class ShopController : Controller
    {
        private const int PageSize = 12;
        private readonly AppDbContext _context;

        public ShopController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index([FromQuery] ShopFilterVM filter)
        {
            IQueryable<Product> query = _context.Products.Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(filter.Q))
            {
                string pattern = $"%{filter.Q.Trim()}%";
                query = query.Where(p => EF.Functions.ILike(p.Name, pattern)
                                      || EF.Functions.ILike(p.Sku, pattern)
                                      || EF.Functions.ILike(p.Brand.Name, pattern));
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

            int total = await query.CountAsync();
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            filter.Page = Math.Clamp(filter.Page, 1, totalPages);

            var categories = await _context.Categories.Where(c => c.IsActive).OrderBy(c => c.DisplayOrder).ToListAsync();

            ShopVM vm = new()
            {
                Filter = filter,
                Total = total,
                TotalPages = totalPages,
                Products = await query.Skip((filter.Page - 1) * PageSize).Take(PageSize).ToCards().ToListAsync(),
                GenderCategories = categories.Where(c => c.FilterKey == "gender").ToList(),
                StyleCategories = categories.Where(c => c.FilterKey == "style").ToList(),
                Sizes = await _context.Sizes.OrderBy(s => s.Eu).ToListAsync(),
                Colors = await _context.Colors.OrderBy(c => c.Id).ToListAsync(),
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
            Product? product = await _context.Products
                .Include(p => p.Brand)
                .Include(p => p.Country)
                .Include(p => p.Category)
                .Include(p => p.Material)
                .Include(p => p.Images)
                .Include(p => p.ProductSizes).ThenInclude(ps => ps.Size)
                .Include(p => p.ProductColors).ThenInclude(pc => pc.Color)
                .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);
            if (product is null) return NotFound();

            // Baxış sayı "Populyar" sıralaması üçündür
            await _context.Products.Where(p => p.Id == product.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.ViewCount, p => p.ViewCount + 1));

            var images = new List<string> { product.MainImage };
            if (!string.IsNullOrEmpty(product.HoverImage)) images.Add(product.HoverImage);
            images.AddRange(product.Images.OrderBy(i => i.Id).Select(i => i.Image));

            ProductDetailVM vm = new()
            {
                Product = product,
                Images = images,
                GenderCategory = await _context.Categories.FirstOrDefaultAsync(c => c.FilterKey == "gender" && c.FilterValue == product.Gender),
                Related = await _context.Products
                    .Where(p => p.IsActive && p.Id != product.Id && p.CategoryId == product.CategoryId && p.Gender == product.Gender)
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(4)
                    .ToCards()
                    .ToListAsync()
            };
            return View("Details", vm);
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
