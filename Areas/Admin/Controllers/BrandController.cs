using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Extensions;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    public class BrandController : AdminBaseController
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private string[] ImageRoot => new[] { _env.WebRootPath, "assets", "images", "brands" };

        public BrandController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Counts = await _context.Products.GroupBy(p => p.BrandId)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
            return View(await _context.Brands.Include(b => b.Country).OrderBy(b => b.Name).ToListAsync());
        }

        public async Task<IActionResult> Create()
        {
            await FillCountriesAsync(null);
            return View("Form", new Brand());
        }

        [HttpPost]
        public async Task<IActionResult> Create(Brand form, IFormFile? logo)
        {
            await ValidateAsync(form, logo, null);
            if (!ModelState.IsValid)
            {
                await FillCountriesAsync(null);
                return View("Form", form);
            }

            Brand brand = new() { Name = form.Name.Trim(), Origin = form.Origin, IsActive = form.IsActive };
            if (logo != null) brand.Logo = await logo.CreateFileAsync(ImageRoot);
            _context.Brands.Add(brand);
            await _context.SaveChangesAsync();
            Success($"“{brand.Name}” əlavə olundu.");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id is null or < 1) return BadRequest();
            var brand = await _context.Brands.FindAsync(id);
            if (brand is null) return NotFound();
            await FillCountriesAsync(brand.Origin);
            return View("Form", brand);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Brand form, IFormFile? logo)
        {
            var brand = await _context.Brands.FindAsync(id);
            if (brand is null) return NotFound();

            form.Id = id;
            await ValidateAsync(form, logo, brand.Origin);
            if (!ModelState.IsValid)
            {
                form.Logo = brand.Logo;
                await FillCountriesAsync(brand.Origin);
                return View("Form", form);
            }

            if (logo != null)
            {
                brand.Logo.DeleteFile(ImageRoot);
                brand.Logo = await logo.CreateFileAsync(ImageRoot);
            }
            brand.Name = form.Name.Trim();
            brand.Origin = form.Origin;
            brand.IsActive = form.IsActive;
            await _context.SaveChangesAsync();
            Success("Brend yadda saxlanıldı.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var brand = await _context.Brands.FindAsync(id);
            if (brand is null) return NotFound();
            if (await _context.Products.AnyAsync(p => p.BrandId == id))
            {
                Error($"“{brand.Name}” silinmədi: bu brendə aid məhsullar var. Brendi deaktiv edə bilərsiniz.");
                return RedirectToAction(nameof(Index));
            }
            brand.Logo.DeleteFile(ImageRoot);
            _context.Brands.Remove(brand);
            await _context.SaveChangesAsync();
            Success($"“{brand.Name}” silindi.");
            return RedirectToAction(nameof(Index));
        }

        // Seçimdə aktiv ölkələr + brendin hazırkı ölkəsi (deaktiv olsa belə) göstərilir
        private async Task FillCountriesAsync(string? current) =>
            ViewBag.Countries = await _context.Countries.Where(c => c.IsActive || c.Code == current).OrderBy(c => c.Name).ToListAsync();

        private async Task ValidateAsync(Brand form, IFormFile? logo, string? currentOrigin)
        {
            if (!await _context.Countries.AnyAsync(c => c.Code == form.Origin && (c.IsActive || c.Code == currentOrigin)))
                ModelState.AddModelError(nameof(form.Origin), "Ölkə düzgün deyil");
            if (!string.IsNullOrWhiteSpace(form.Name) && await _context.Brands.AnyAsync(b => b.Name == form.Name.Trim() && b.Id != form.Id))
                ModelState.AddModelError(nameof(form.Name), "Bu adda brend artıq var");
            string? error = logo?.ValidateImage();
            if (error != null) ModelState.AddModelError(nameof(form.Logo), error);
        }
    }
}
