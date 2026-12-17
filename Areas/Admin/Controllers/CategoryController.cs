using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Extensions;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    // Cins kateqoriyaları (Kişi/Qadın) məhsulun Gender sahəsinə bağlıdır: yalnız redaktə olunur.
    // Stil kateqoriyaları (İdman, Klassik, ...) əlavə edilə və məhsulu yoxdursa silinə bilər.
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

        public IActionResult Create()
        {
            return View("Edit", new Category { FilterKey = "style", FilterValue = "", Image = "", IsActive = true });
        }

        [HttpPost]
        public async Task<IActionResult> Create(Category form, IFormFile? image)
        {
            string name = form.Name?.Trim() ?? "";
            string value = Ui.Slugify(name);
            if (name.Length == 0) ModelState.AddModelError("Name", "Ad mütləqdir");
            else if (value.Length == 0) ModelState.AddModelError("Name", "Adda ən azı bir hərf və ya rəqəm olmalıdır");
            else if (await _context.Categories.AnyAsync(c => c.FilterKey == "style" && c.FilterValue == value))
                ModelState.AddModelError("Name", "Bu adda kateqoriya artıq var");

            if (image is null) ModelState.AddModelError("Image", "Şəkil mütləqdir");
            else if (image.ValidateImage() is string imageError) ModelState.AddModelError("Image", imageError);

            if (!ModelState.IsValid)
            {
                form.FilterKey = "style";
                form.FilterValue = "";
                form.Image = "";
                return View("Edit", form);
            }

            var category = new Category
            {
                Name = name,
                FilterKey = "style",
                FilterValue = value,
                DisplayOrder = form.DisplayOrder,
                IsActive = form.IsActive,
                Image = await image!.CreateFileAsync(ImageRoot)
            };
            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            Success($"“{category.Name}” əlavə olundu.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category is null) return NotFound();
            if (category.FilterKey != "style")
            {
                Error($"“{category.Name}” cins kateqoriyasıdır, silinə bilməz. Onu deaktiv edə bilərsiniz.");
                return RedirectToAction(nameof(Index));
            }
            if (await _context.Products.AnyAsync(p => p.CategoryId == id))
            {
                Error($"“{category.Name}” kateqoriyasında məhsul var. Əvvəlcə məhsulları başqa kateqoriyaya keçirin və ya deaktiv edin.");
                return RedirectToAction(nameof(Index));
            }
            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            // Şəkil başqa kateqoriyada istifadə olunmursa diskdən silinir
            if (!await _context.Categories.AnyAsync(c => c.Image == category.Image))
                category.Image.DeleteFile(ImageRoot);

            Success($"“{category.Name}” silindi.");
            return RedirectToAction(nameof(Index));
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
