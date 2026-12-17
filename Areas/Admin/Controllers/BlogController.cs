using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Extensions;

namespace Zapateria.Areas.Admin.Controllers
{
    public class BlogController : AdminBaseController
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private string[] ImageRoot => new[] { _env.WebRootPath, "assets", "images", "blog" };

        public BlogController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<IActionResult> Index() =>
            View(await _context.Blogs.OrderByDescending(b => b.PublishedAt).ThenByDescending(b => b.Id).ToListAsync());

        public IActionResult Create() => View("Form", new Blog { PublishedAt = DateTime.Today });

        [HttpPost]
        public async Task<IActionResult> Create(Blog form, IFormFile? image)
        {
            if (image is null) ModelState.AddModelError(nameof(form.Image), "Üz şəkli mütləqdir");
            string? error = image?.ValidateImage();
            if (error != null) ModelState.AddModelError(nameof(form.Image), error);
            if (!ModelState.IsValid) return View("Form", form);

            form.Id = 0;
            form.PublishedAt = form.PublishedAt.Date;
            form.Image = await image!.CreateFileAsync(ImageRoot);
            form.CreatedAt = DateTime.Now;
            _context.Blogs.Add(form);
            await _context.SaveChangesAsync();
            Success("Yazı əlavə olundu.");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id is null or < 1) return BadRequest();
            var blog = await _context.Blogs.FindAsync(id);
            return blog is null ? NotFound() : View("Form", blog);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Blog form, IFormFile? image)
        {
            var blog = await _context.Blogs.FindAsync(id);
            if (blog is null) return NotFound();
            string? error = image?.ValidateImage();
            if (error != null) ModelState.AddModelError(nameof(form.Image), error);
            if (!ModelState.IsValid)
            {
                form.Id = id;
                form.Image = blog.Image;
                return View("Form", form);
            }

            if (image != null)
            {
                blog.Image.DeleteFile(ImageRoot);
                blog.Image = await image.CreateFileAsync(ImageRoot);
            }
            blog.Title = form.Title;
            blog.Excerpt = form.Excerpt;
            blog.Content = form.Content;
            blog.PublishedAt = form.PublishedAt.Date;
            blog.IsActive = form.IsActive;
            await _context.SaveChangesAsync();
            Success("Yazı yadda saxlanıldı.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var blog = await _context.Blogs.FindAsync(id);
            if (blog is null) return NotFound();
            blog.Image.DeleteFile(ImageRoot);
            _context.Blogs.Remove(blog);
            await _context.SaveChangesAsync();
            Success("Yazı silindi.");
            return RedirectToAction(nameof(Index));
        }
    }
}
