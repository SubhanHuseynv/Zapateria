using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    // "Haqqımızda" → "Dəyərlərimiz"
    public class ValueController : AdminBaseController
    {
        private readonly AppDbContext _context;

        public ValueController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.ValuesTitle = (await _context.Settings.FindAsync("ValuesTitle"))?.Value ?? SettingKeys.Defaults["ValuesTitle"];
            return View(await _context.Values.OrderBy(v => v.DisplayOrder).ThenBy(v => v.Id).ToListAsync());
        }

        // Bölmə başlığı: Settings.ValuesTitle
        [HttpPost]
        public async Task<IActionResult> Title(string? valuesTitle)
        {
            valuesTitle = valuesTitle?.Trim();
            if (string.IsNullOrEmpty(valuesTitle) || valuesTitle.Length > 80)
            {
                Error("Başlıq boş və ya 80 simvoldan uzun ola bilməz.");
                return RedirectToAction(nameof(Index));
            }
            var setting = await _context.Settings.FindAsync("ValuesTitle");
            if (setting is null) _context.Settings.Add(new Setting { Key = "ValuesTitle", Value = valuesTitle });
            else setting.Value = valuesTitle;
            await _context.SaveChangesAsync();
            Success("Başlıq yadda saxlanıldı.");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Create()
        {
            int next = (await _context.Values.MaxAsync(v => (int?)v.DisplayOrder) ?? 0) + 1;
            return View("Form", new CompanyValue { DisplayOrder = next });
        }

        [HttpPost]
        public async Task<IActionResult> Create(CompanyValue form)
        {
            if (!ModelState.IsValid) return View("Form", form);
            form.Id = 0;
            form.CreatedAt = DateTime.Now;
            _context.Values.Add(form);
            await _context.SaveChangesAsync();
            Success("Dəyər əlavə olundu.");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id is null or < 1) return BadRequest();
            var value = await _context.Values.FindAsync(id);
            return value is null ? NotFound() : View("Form", value);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, CompanyValue form)
        {
            var value = await _context.Values.FindAsync(id);
            if (value is null) return NotFound();
            form.Id = id;
            if (!ModelState.IsValid) return View("Form", form);
            value.Title = form.Title;
            value.DisplayOrder = form.DisplayOrder;
            value.IsActive = form.IsActive;
            await _context.SaveChangesAsync();
            Success("Dəyər yadda saxlanıldı.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var value = await _context.Values.FindAsync(id);
            if (value is null) return NotFound();
            _context.Values.Remove(value);
            await _context.SaveChangesAsync();
            Success("Dəyər silindi.");
            return RedirectToAction(nameof(Index));
        }
    }
}
