using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    public class FaqController : AdminBaseController
    {
        // Məhsul səhifəsi bu slug-lara link verir: /faq#catdirilma, /faq#qaytarma
        private static readonly string[] ProtectedSlugs = { "catdirilma", "qaytarma" };
        private readonly AppDbContext _context;

        public FaqController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index() =>
            View(await _context.Faqs.OrderBy(f => f.DisplayOrder).ThenBy(f => f.Id).ToListAsync());

        public async Task<IActionResult> Create()
        {
            int next = (await _context.Faqs.MaxAsync(f => (int?)f.DisplayOrder) ?? 0) + 1;
            return View("Form", new Faq { DisplayOrder = next });
        }

        [HttpPost]
        public async Task<IActionResult> Create(Faq form)
        {
            form.Slug = await ResolveSlugAsync(form, 0);
            if (!ModelState.IsValid) return View("Form", form);
            form.Id = 0;
            form.CreatedAt = DateTime.Now;
            _context.Faqs.Add(form);
            await _context.SaveChangesAsync();
            Success("Sual əlavə olundu.");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id is null or < 1) return BadRequest();
            var faq = await _context.Faqs.FindAsync(id);
            return faq is null ? NotFound() : View("Form", faq);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Faq form)
        {
            var faq = await _context.Faqs.FindAsync(id);
            if (faq is null) return NotFound();
            form.Id = id;
            form.Slug = await ResolveSlugAsync(form, id);
            if (ProtectedSlugs.Contains(faq.Slug) && form.Slug != faq.Slug)
                ModelState.AddModelError(nameof(form.Slug), $"“{faq.Slug}” məhsul səhifəsindəki linklərdə istifadə olunur, dəyişdirilə bilməz");
            if (!ModelState.IsValid) return View("Form", form);

            faq.Question = form.Question;
            faq.Answer = form.Answer;
            faq.Slug = form.Slug;
            faq.DisplayOrder = form.DisplayOrder;
            faq.IsActive = form.IsActive;
            await _context.SaveChangesAsync();
            Success("Sual yadda saxlanıldı.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var faq = await _context.Faqs.FindAsync(id);
            if (faq is null) return NotFound();
            if (ProtectedSlugs.Contains(faq.Slug))
            {
                Error($"“{faq.Question}” silinmədi: məhsul səhifəsi /faq#{faq.Slug} linkinə istinad edir. Mətni dəyişə bilərsiniz.");
                return RedirectToAction(nameof(Index));
            }
            _context.Faqs.Remove(faq);
            await _context.SaveChangesAsync();
            Success("Sual silindi.");
            return RedirectToAction(nameof(Index));
        }

        // Slug boşdursa sualdan yaradılır və unikal edilir; əl ilə yazılıbsa unikallığı yoxlanılır
        private async Task<string?> ResolveSlugAsync(Faq form, int id)
        {
            if (!string.IsNullOrWhiteSpace(form.Slug))
            {
                string slug = form.Slug.Trim();
                if (await _context.Faqs.AnyAsync(f => f.Slug == slug && f.Id != id))
                    ModelState.AddModelError(nameof(form.Slug), "Bu slug artıq istifadə olunur");
                return slug;
            }

            string baseSlug = Ui.Slugify(form.Question);
            if (baseSlug.Length == 0) baseSlug = "sual";
            string candidate = baseSlug;
            for (int i = 2; await _context.Faqs.AnyAsync(f => f.Slug == candidate && f.Id != id); i++)
                candidate = $"{baseSlug}-{i}";
            return candidate;
        }
    }
}
