using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;
using Zapateria.Services.Implementations;
using Zapateria.Services.Interfaces;
using Zapateria.ViewModels;

namespace Zapateria.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILayoutService _layoutService;
        private readonly CatalogCache _cache;

        public HomeController(AppDbContext context, ILayoutService layoutService, CatalogCache cache)
        {
            _cache = cache;
            _context = context;
            _layoutService = layoutService;
        }

        public async Task<IActionResult> Index()
        {
            HomeVM homeVM = new()
            {
                Slides = await _cache.GetAsync("slides", () => _context.Slides.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.DisplayOrder).ToListAsync()),
                Categories = await _layoutService.GetMenuCategoriesAsync(),
                Featured = await _cache.GetAsync("featured", () => _context.Products
                    .Where(p => p.IsActive && p.IsFeatured)
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(8)
                    .ToCards()
                    .ToListAsync())
            };
            return View(homeVM);
        }

        [Route("about")]
        public async Task<IActionResult> About()
        {
            var settings = await _layoutService.GetSettingAsync();
            AboutVM vm = new()
            {
                ValuesTitle = settings["ValuesTitle"],
                Values = await _cache.GetAsync("values", () => _context.Values.AsNoTracking().Where(v => v.IsActive).OrderBy(v => v.DisplayOrder).ThenBy(v => v.Id).ToListAsync())
            };
            return View(vm);
        }

        [HttpGet("contact")]
        public IActionResult Contact() => View(new ContactVM());

        [HttpPost("contact")]
        [RequestSizeLimit(64 * 1024)]
        [EnableRateLimiting("contact")]
        public async Task<IActionResult> Contact(ContactVM vm)
        {
            // Bot gizli sahəni doldurubsa: heç nə yazmadan "uğurlu" cavab veririk ki, bot fərqinə varmasın
            if (!string.IsNullOrEmpty(vm.Website))
            {
                TempData["ContactSent"] = true;
                return RedirectToAction(nameof(Contact));
            }

            string phoneDigits = new string((vm.Phone ?? "").Where(char.IsDigit).ToArray());
            if (phoneDigits.Length is < 9 or > 15)
                ModelState.AddModelError(nameof(vm.Phone), "Telefon nömrəsi düzgün deyil (məs. 055 123 45 67)");
            if (!ModelState.IsValid) return View(vm);

            _context.ContactMessages.Add(new ContactMessage
            {
                Name = Ui.CleanText(vm.Name),
                Phone = vm.Phone!.Trim(),
                Email = string.IsNullOrWhiteSpace(vm.Email) ? null : Ui.CleanText(vm.Email),
                Message = Ui.CleanText(vm.Message)
            });
            await _context.SaveChangesAsync();

            TempData["ContactSent"] = true;
            return RedirectToAction(nameof(Contact));
        }

        [Route("faq")]
        public async Task<IActionResult> Faq()
        {
            var faqs = await _cache.GetAsync("faqs", () => _context.Faqs.AsNoTracking().Where(f => f.IsActive).OrderBy(f => f.DisplayOrder).ThenBy(f => f.Id).ToListAsync());
            return View(faqs);
        }

        [Route("privacy")]
        public IActionResult Privacy() => View();

        [Route("terms")]
        public IActionResult Terms() => View();

        // IgnoreAntiforgeryToken: rədd edilmiş POST üçün də xəta səhifəsi göstərilə bilsin (heç nə dəyişdirmir)
        [Route("error/{code:int}")]
        [IgnoreAntiforgeryToken]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Error()
        {
            // Kod birbaşa ünvandan oxunur: pozulmuş və ya çox böyük formada model binding işləmir.
            // 400–599-dan kənar kodlar (birbaşa /error/200) 404 sayılır.
            if (!int.TryParse(RouteData.Values["code"]?.ToString(), out int code) || code is < 400 or > 599) code = 404;
            Response.StatusCode = code;
            return code == 404 ? View("NotFound") : View("Error");
        }
    }
}
