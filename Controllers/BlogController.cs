using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.ViewModels;

namespace Zapateria.Controllers
{
    public class BlogController : Controller
    {
        private const int PageSize = 9;
        private readonly AppDbContext _context;

        public BlogController(AppDbContext context)
        {
            _context = context;
        }

        // Yalnız dərc olunmuş yazılar; gələcək tarixli yazı həmin gün görünür
        private IQueryable<Blog> Published()
        {
            var today = DateTime.Today;
            return _context.Blogs.AsNoTracking().Where(b => b.IsActive && b.PublishedAt.Date <= today);
        }

        public async Task<IActionResult> Index(int page = 1)
        {
            var query = Published().OrderByDescending(b => b.PublishedAt).ThenByDescending(b => b.Id);
            int total = await query.CountAsync();
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            BlogListVM vm = new()
            {
                Blogs = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
                Page = page,
                TotalPages = totalPages
            };
            return View(vm);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id < 1) return BadRequest();
            Blog? blog = await Published().FirstOrDefaultAsync(b => b.Id == id);
            if (blog is null) return NotFound();

            BlogDetailVM vm = new()
            {
                Blog = blog,
                Others = await Published().Where(b => b.Id != blog.Id)
                    .OrderByDescending(b => b.PublishedAt).ThenByDescending(b => b.Id)
                    .Take(3).ToListAsync()
            };
            return View(vm);
        }
    }
}
