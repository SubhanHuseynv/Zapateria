using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    // İstehsal ölkələri: siyahı, axtarış, əlavə/redaktə (modal), aktiv/deaktiv və silmə.
    // Brend və məhsullar ölkəni koduna görə saxlayır, ona görə istifadə olunan ölkənin kodu dəyişdirilə və ölkə silinə bilməz.
    public class CountryController : AdminBaseController
    {
        private readonly AppDbContext _context;

        public CountryController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? q, string? status)
        {
            await FillListAsync(q, status);
            return View(new Country { IsActive = true });
        }

        // Id boşdursa yeni ölkə, yoxsa redaktə
        [HttpPost]
        public async Task<IActionResult> Save(Country form)
        {
            form.Name = (form.Name ?? "").Trim();
            form.Code = (form.Code ?? "").Trim().ToUpperInvariant();

            Country? country = null;
            if (form.Id != 0)
            {
                country = await _context.Countries.FindAsync(form.Id);
                if (country is null) return NotFound();
            }

            if (form.Name.Length > 0)
            {
                string lower = form.Name.ToLower();
                if (await _context.Countries.AnyAsync(c => c.Id != form.Id && c.Name.ToLower() == lower))
                    ModelState.AddModelError(nameof(form.Name), "Bu adda ölkə artıq var.");
            }
            if (form.Code.Length > 0)
            {
                if (await _context.Countries.AnyAsync(c => c.Id != form.Id && c.Code == form.Code))
                    ModelState.AddModelError(nameof(form.Code), "Bu kodla ölkə artıq var.");
                else if (country != null && country.Code != form.Code && await IsUsedAsync(country.Code))
                    ModelState.AddModelError(nameof(form.Code), "Kod dəyişdirilə bilməz: bu ölkə brend və ya məhsullarda istifadə olunur.");
            }
            if (!ModelState.IsValid)
            {
                await FillListAsync(null, null);
                ViewBag.OpenDialog = true;
                return View(nameof(Index), form);
            }

            if (country is null)
            {
                _context.Countries.Add(new Country { Code = form.Code, Name = form.Name, IsActive = form.IsActive });
                Success($"“{form.Name}” əlavə olundu.");
            }
            else
            {
                if (country.Code != form.Code)
                {
                    // Code alternativ açardır: EF izlədiyi obyektdə onu dəyişməyə icazə vermir, ona görə birbaşa bazada yenilənir
                    await _context.Countries.Where(c => c.Id == form.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.Code, form.Code));
                    _context.Entry(country).State = EntityState.Detached;
                    country = await _context.Countries.FindAsync(form.Id);
                    if (country is null) return NotFound();
                }
                country.Name = form.Name;
                country.IsActive = form.IsActive;
                Success($"“{form.Name}” yadda saxlanıldı.");
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Toggle(int id)
        {
            var country = await _context.Countries.FindAsync(id);
            if (country is null) return NotFound();
            country.IsActive = !country.IsActive;
            await _context.SaveChangesAsync();
            Success($"“{country.Name}” {(country.IsActive ? "aktiv" : "deaktiv")} edildi.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var country = await _context.Countries.FindAsync(id);
            if (country is null) return NotFound();
            if (await IsUsedAsync(country.Code))
            {
                Error($"“{country.Name}” brend və ya məhsullarda istifadə olunur, silinə bilməz. Onu deaktiv edin.");
                return RedirectToAction(nameof(Index));
            }
            _context.Countries.Remove(country);
            await _context.SaveChangesAsync();
            Success($"“{country.Name}” silindi.");
            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> IsUsedAsync(string code) =>
            await _context.Brands.AnyAsync(b => b.Origin == code) || await _context.Products.AnyAsync(p => p.Origin == code);

        private async Task FillListAsync(string? q, string? status)
        {
            IQueryable<Country> query = _context.Countries;
            if (!string.IsNullOrWhiteSpace(q))
            {
                string term = Ui.LikePattern(q);
                query = query.Where(c => EF.Functions.ILike(c.Name, term, "\\") || EF.Functions.ILike(c.Code, term, "\\"));
            }
            if (status == "active") query = query.Where(c => c.IsActive);
            if (status == "inactive") query = query.Where(c => !c.IsActive);
            ViewBag.Countries = await query.OrderBy(c => c.Name).ToListAsync();
            ViewBag.Total = await _context.Countries.CountAsync();
            // Hər ölkədə neçə brend və məhsul var (siyahıda göstərilir, silmə düyməsi buna görə qərar verir)
            ViewBag.BrandCounts = await _context.Brands.GroupBy(b => b.Origin).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            ViewBag.ProductCounts = await _context.Products.GroupBy(p => p.Origin).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            ViewBag.Q = q;
            ViewBag.Status = status;
        }
    }
}
