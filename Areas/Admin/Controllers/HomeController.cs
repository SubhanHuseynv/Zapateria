using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.Areas.Admin.ViewModels;
using Zapateria.DAL;

namespace Zapateria.Areas.Admin.Controllers
{
    public class HomeController : AdminBaseController
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var products = _context.Products;
            DashboardVM vm = new()
            {
                TotalProducts = await products.CountAsync(),
                ActiveProducts = await products.CountAsync(p => p.IsActive),
                InStock = await products.CountAsync(p => p.ProductSizes.Any(ps => ps.InStock)),
                SoldOut = await products.CountAsync(p => !p.ProductSizes.Any(ps => ps.InStock)),
                OnSale = await products.CountAsync(p => p.OldPrice != null && p.OldPrice > p.Price),
                Brands = await _context.Brands.CountAsync(),
                Blogs = await _context.Blogs.CountAsync(),
                NewOrders = await _context.Orders.CountAsync(o => o.Status == Zapateria.Models.OrderStatus.New),
            };

            // Bu ay çatdırılmış sifarişlərin məbləği
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            vm.MonthRevenue = await _context.Orders
                .Where(o => o.Status == Zapateria.Models.OrderStatus.Delivered && o.CreatedAt >= monthStart)
                .SumAsync(o => (decimal?)o.Total) ?? 0;

            vm.ByBrand = (await _context.Brands
                    .Select(b => new { b.Name, Count = b.Products.Count })
                    .OrderByDescending(x => x.Count).ToListAsync())
                .Select(x => (x.Name, x.Count)).ToList();

            var categories = await _context.Categories.OrderBy(c => c.DisplayOrder).ToListAsync();
            foreach (var c in categories)
            {
                int count = c.FilterKey == "gender"
                    ? await products.CountAsync(p => p.Gender == c.FilterValue)
                    : await products.CountAsync(p => p.CategoryId == c.Id);
                vm.ByCategory.Add((c.Name, count));
            }

            vm.OutOfStock = await products
                .Where(p => p.ProductSizes.Any(ps => !ps.InStock))
                .OrderBy(p => p.Id)
                .Take(12)
                .Select(p => new OutOfStockRow
                {
                    Id = p.Id,
                    Sku = p.Sku,
                    Name = p.Name,
                    Sizes = p.ProductSizes.Where(ps => !ps.InStock).OrderBy(ps => ps.Size.Eu).Select(ps => ps.Size.Eu).ToList(),
                    All = !p.ProductSizes.Any(ps => ps.InStock)
                }).ToListAsync();

            return View(vm);
        }
    }
}
