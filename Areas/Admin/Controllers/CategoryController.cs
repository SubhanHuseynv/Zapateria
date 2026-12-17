using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Extensions;

namespace Zapateria.Areas.Admin.Controllers
{
    // Kateqoriyalar menyuya və filtrlərə bağlıdır: yalnız redaktə olunur
    public class CategoryController : AdminBaseController
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private string[] ImageRoot => new[] { _env.WebRootPath, "assets", "images", "categories" };

        public CategoryController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories.OrderBy(c => c.DisplayOrder).ToListAsync();
            var counts = new Dictionary<int, int>();
            foreach (var c in categories)
                counts[c.Id] = c.FilterKey == "gender"
                    ? await _context.Products.CountAsync(p => p.Gender == c.FilterValue)
                    : await _context.Products.CountAsync(p => p.CategoryId == c.Id);
            ViewBag.Counts = counts;
            return View(categories);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id is null or < 1) return BadRequest();
            var category = await _context.Categories.FindAsync(id);
            if (category is null) return NotFound();
            return View(category);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Category form, IFormFile? image)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category is null) return NotFound();

            string? imageError = image?.ValidateImage();
            if (imageError != null) ModelState.AddModelError("Image", imageError);
            if (!ModelState.IsValid)
            {
                form.Id = category.Id;
                form.Image = category.Image;
                form.FilterKey = category.FilterKey;
                form.FilterValue = category.FilterValue;
                return View(form);
            }

            if (image != null)
            {
                category.Image.DeleteFile(ImageRoot);
                category.Image = await image.CreateFileAsync(ImageRoot);
            }
            category.Name = form.Name.Trim();
            category.DisplayOrder = form.DisplayOrder;
            category.IsActive = form.IsActive;
            await _context.SaveChangesAsync();

            Success("Kateqoriya yadda saxlanıldı.");
            return RedirectToAction(nameof(Index));
        }
    }
}
