using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;
using Zapateria.Utilities.Extensions;

namespace Zapateria.Areas.Admin.Controllers
{
    public class SlideController : AdminBaseController
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private string[] ImageRoot => new[] { _env.WebRootPath, "assets", "images", "slides" };

        public SlideController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<IActionResult> Index() =>
            View(await _context.Slides.OrderBy(s => s.DisplayOrder).ThenBy(s => s.Id).ToListAsync());

        public async Task<IActionResult> Create()
        {
            int next = (await _context.Slides.MaxAsync(s => (int?)s.DisplayOrder) ?? 0) + 1;
            return View("Form", new Slide { DisplayOrder = next });
        }

        [HttpPost]
        public async Task<IActionResult> Create(Slide form, IFormFile? image)
        {
            if (image is null) ModelState.AddModelError(nameof(form.Image), "Şəkil mütləqdir");
            Validate(form, image);
            if (!ModelState.IsValid) return View("Form", form);

            form.Id = 0;
            form.Image = await image!.CreateFileAsync(ImageRoot);
            form.CreatedAt = DateTime.Now;
            _context.Slides.Add(form);
            await _context.SaveChangesAsync();
            Success("Slayd əlavə olundu.");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id is null or < 1) return BadRequest();
            var slide = await _context.Slides.FindAsync(id);
            return slide is null ? NotFound() : View("Form", slide);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Slide form, IFormFile? image)
        {
            var slide = await _context.Slides.FindAsync(id);
            if (slide is null) return NotFound();
            Validate(form, image);
            if (!ModelState.IsValid)
            {
                form.Id = id;
                form.Image = slide.Image;
                return View("Form", form);
            }

            if (image != null)
            {
                slide.Image.DeleteFile(ImageRoot);
                slide.Image = await image.CreateFileAsync(ImageRoot);
            }
            slide.Eyebrow = form.Eyebrow;
            slide.Title = form.Title;
            slide.TitleLang = form.TitleLang;
            slide.Text = form.Text;
            slide.Button1Text = form.Button1Text;
            slide.Button1Url = form.Button1Url;
            slide.Button2Text = form.Button2Text;
            slide.Button2Url = form.Button2Url;
            slide.DisplayOrder = form.DisplayOrder;
            slide.IsActive = form.IsActive;
            await _context.SaveChangesAsync();
            Success("Slayd yadda saxlanıldı.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var slide = await _context.Slides.FindAsync(id);
            if (slide is null) return NotFound();
            slide.Image.DeleteFile(ImageRoot);
            _context.Slides.Remove(slide);
            await _context.SaveChangesAsync();
            Success("Slayd silindi.");
            return RedirectToAction(nameof(Index));
        }

        private void Validate(Slide form, IFormFile? image)
        {
            if (form.TitleLang is not ("az" or "es")) form.TitleLang = "az";
            string? error = image?.ValidateImage(4);
            if (error != null) ModelState.AddModelError(nameof(form.Image), error);
            // Yalnız daxili (/...) və ya https linkləri
            foreach (var (url, key) in new[] { (form.Button1Url, nameof(form.Button1Url)), (form.Button2Url, nameof(form.Button2Url)) })
                if (!string.IsNullOrWhiteSpace(url) && !Ui.IsSafeLink(url))
                    ModelState.AddModelError(key, "Link “/” və ya “https://” ilə başlamalıdır");
        }
    }
}
