using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;

namespace Zapateria.Areas.Admin.Controllers
{
    public class ColorController : AdminBaseController
    {
        private readonly AppDbContext _context;

        public ColorController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index() => View(await _context.Colors.OrderBy(c => c.Id).ToListAsync());

        public IActionResult Create() => View("Form", new Color());

        [HttpPost]
        public async Task<IActionResult> Create(Color form)
        {
            await ValidateAsync(form);
            if (!ModelState.IsValid) return View("Form", form);
            _context.Colors.Add(new Color { Name = form.Name.Trim(), Key = form.Key.Trim(), Hex = form.Hex.ToUpperInvariant() });
            await _context.SaveChangesAsync();
            Success($"“{form.Name}” əlavə olundu.");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id is null or < 1) return BadRequest();
            var color = await _context.Colors.FindAsync(id);
            return color is null ? NotFound() : View("Form", color);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Color form)
        {
            var color = await _context.Colors.FindAsync(id);
            if (color is null) return NotFound();
            form.Id = id;
            await ValidateAsync(form);
            if (!ModelState.IsValid) return View("Form", form);

            color.Name = form.Name.Trim();
            color.Key = form.Key.Trim();
            color.Hex = form.Hex.ToUpperInvariant();
            await _context.SaveChangesAsync();
            Success("Rəng yadda saxlanıldı.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var color = await _context.Colors.FindAsync(id);
            if (color is null) return NotFound();
            _context.Colors.Remove(color); // məhsullardakı bu rəng də silinir
            await _context.SaveChangesAsync();
            Success($"“{color.Name}” silindi.");
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateAsync(Color form)
        {
            if (!string.IsNullOrWhiteSpace(form.Key) && await _context.Colors.AnyAsync(c => c.Key == form.Key.Trim() && c.Id != form.Id))
                ModelState.AddModelError(nameof(form.Key), "Bu açar artıq istifadə olunur");
        }
    }
}
