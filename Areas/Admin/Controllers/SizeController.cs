using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;

namespace Zapateria.Areas.Admin.Controllers
{
    public class SizeController : AdminBaseController
    {
        private readonly AppDbContext _context;

        public SizeController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index() => View(await _context.Sizes.OrderBy(s => s.Eu).ToListAsync());

        public IActionResult Create() => View("Form", new Size { Eu = 40 });

        [HttpPost]
        public async Task<IActionResult> Create(Size form)
        {
            await ValidateAsync(form);
            if (!ModelState.IsValid) return View("Form", form);
            _context.Sizes.Add(new Size { Eu = form.Eu });
            await _context.SaveChangesAsync();
            Success($"EU {form.Eu} əlavə olundu.");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id is null or < 1) return BadRequest();
            var size = await _context.Sizes.FindAsync(id);
            return size is null ? NotFound() : View("Form", size);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Size form)
        {
            var size = await _context.Sizes.FindAsync(id);
            if (size is null) return NotFound();
            form.Id = id;
            await ValidateAsync(form);
            if (!ModelState.IsValid) return View("Form", form);
            size.Eu = form.Eu;
            await _context.SaveChangesAsync();
            Success("Ölçü yadda saxlanıldı.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var size = await _context.Sizes.FindAsync(id);
            if (size is null) return NotFound();
            _context.Sizes.Remove(size); // məhsullardakı bu ölçü də silinir
            await _context.SaveChangesAsync();
            Success($"EU {size.Eu} silindi.");
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateAsync(Size form)
        {
            if (await _context.Sizes.AnyAsync(s => s.Eu == form.Eu && s.Id != form.Id))
                ModelState.AddModelError(nameof(form.Eu), "Bu ölçü artıq var");
        }
    }
}
