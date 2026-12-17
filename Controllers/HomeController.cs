using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Services.Interfaces;
using Zapateria.ViewModels;

namespace Zapateria.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILayoutService _layoutService;

        public HomeController(AppDbContext context, ILayoutService layoutService)
        {
            _context = context;
            _layoutService = layoutService;
        }

        public async Task<IActionResult> Index()
        {
            HomeVM homeVM = new()
            {
                Slides = await _context.Slides.Where(s => s.IsActive).OrderBy(s => s.DisplayOrder).ToListAsync(),
                Categories = await _context.Categories.Where(c => c.IsActive).OrderBy(c => c.DisplayOrder).ToListAsync(),
                Featured = await _context.Products
                    .Where(p => p.IsActive && p.IsFeatured)
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(8)
                    .ToCards()
                    .ToListAsync()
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
                Values = await _context.Values.Where(v => v.IsActive).OrderBy(v => v.DisplayOrder).ThenBy(v => v.Id).ToListAsync()
            };
            return View(vm);
        }

        [HttpGet("contact")]
        public IActionResult Contact() => View(new ContactVM());

        [HttpPost("contact")]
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
                Name = vm.Name.Trim(),
                Phone = vm.Phone!.Trim(),
                Email = string.IsNullOrWhiteSpace(vm.Email) ? null : vm.Email.Trim(),
                Message = vm.Message.Trim()
            });
            await _context.SaveChangesAsync();

            TempData["ContactSent"] = true;
            return RedirectToAction(nameof(Contact));
        }

        [Route("faq")]
        public async Task<IActionResult> Faq()
        {
            var faqs = await _context.Faqs.Where(f => f.IsActive).OrderBy(f => f.DisplayOrder).ThenBy(f => f.Id).ToListAsync();
            return View(faqs);
        }

        [Route("privacy")]
        public IActionResult Privacy() => View();

        [Route("terms")]
        public IActionResult Terms() => View();

        [Route("error/{code:int}")]
        public IActionResult Error(int code)
        {
            Response.StatusCode = code;
            return code == 404 ? View("NotFound") : View("Error");
        }
    }
}
