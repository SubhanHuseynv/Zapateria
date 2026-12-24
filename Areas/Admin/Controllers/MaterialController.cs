using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    // Materiallar: siyahı, axtarış, əlavə/redaktə (modal), aktiv/deaktiv və silmə
    public class MaterialController : AdminBaseController
    {
        private readonly AppDbContext _context;

        public MaterialController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? q, string? status)
        {
            await FillListAsync(q, status);
            return View(new Material { IsActive = true });
        }

        // Id boşdursa yeni material, yoxsa redaktə
        [HttpPost]
        public async Task<IActionResult> Save(Material form)
        {
            form.Name = (form.Name ?? "").Trim();
            form.Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim();

            if (form.Name.Length > 0)
            {
                string lower = form.Name.ToLower();
                if (await _context.Materials.AnyAsync(m => m.Id != form.Id && m.Name.ToLower() == lower))
                    ModelState.AddModelError(nameof(form.Name), "Bu adda material artıq var.");
            }
            if (!ModelState.IsValid)
            {
                await FillListAsync(null, null);
                ViewBag.OpenDialog = true;
                return View(nameof(Index), form);
            }

            if (form.Id == 0)
            {
                _context.Materials.Add(new Material { Name = form.Name, Description = form.Description, IsActive = form.IsActive });
                Success($"“{form.Name}” əlavə olundu.");
            }
            else
            {
                var material = await _context.Materials.FindAsync(form.Id);
                if (material is null) return NotFound();
                material.Name = form.Name;
                material.Description = form.Description;
                material.IsActive = form.IsActive;
                Success($"“{form.Name}” yadda saxlanıldı.");
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Toggle(int id)
        {
            var material = await _context.Materials.FindAsync(id);
            if (material is null) return NotFound();
            material.IsActive = !material.IsActive;
            await _context.SaveChangesAsync();
            Success($"“{material.Name}” {(material.IsActive ? "aktiv" : "deaktiv")} edildi.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var material = await _context.Materials.FindAsync(id);
            if (material is null) return NotFound();
            if (await _context.Products.AnyAsync(p => p.MaterialId == id))
            {
                Error($"“{material.Name}” məhsullarda istifadə olunur, silinə bilməz. Onu deaktiv edin.");
                return RedirectToAction(nameof(Index));
            }
            _context.Materials.Remove(material);
            await _context.SaveChangesAsync();
            Success($"“{material.Name}” silindi.");
            return RedirectToAction(nameof(Index));
        }

        private async Task FillListAsync(string? q, string? status)
        {
            IQueryable<Material> query = _context.Materials;
            if (!string.IsNullOrWhiteSpace(q))
            {
                string pattern = Ui.LikePattern(q);
                query = query.Where(m => EF.Functions.ILike(m.Name, pattern, "\\"));
            }
            if (status == "active") query = query.Where(m => m.IsActive);
            if (status == "inactive") query = query.Where(m => !m.IsActive);
            ViewBag.Materials = await query.OrderBy(m => m.Name).ToListAsync();
            ViewBag.Total = await _context.Materials.CountAsync();
            ViewBag.Q = q;
            ViewBag.Status = status;
        }
    }
}
