using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;

namespace Zapateria.Areas.Admin.Controllers
{
    // Əlaqə formasından gələn müraciətlər
    public class MessageController : AdminBaseController
    {
        private const int PageSize = 20;
        private readonly AppDbContext _context;

        public MessageController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(bool unread = false, int page = 1)
        {
            IQueryable<ContactMessage> query = _context.ContactMessages.AsNoTracking();
            if (unread) query = query.Where(m => !m.IsRead);

            int total = await query.CountAsync();
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            ViewBag.Unread = unread;
            ViewBag.Page = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.Total = total;
            var messages = await query.OrderByDescending(m => m.Id)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
            return View(messages);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id is null or < 1) return BadRequest();
            var message = await _context.ContactMessages.FindAsync(id);
            if (message is null) return NotFound();
            if (!message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
            }
            return View(message);
        }

        [HttpPost]
        public async Task<IActionResult> MarkUnread(int id)
        {
            var message = await _context.ContactMessages.FindAsync(id);
            if (message is null) return NotFound();
            message.IsRead = false;
            await _context.SaveChangesAsync();
            Success("Müraciət oxunmamış kimi işarələndi.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var message = await _context.ContactMessages.FindAsync(id);
            if (message is null) return NotFound();
            _context.ContactMessages.Remove(message);
            await _context.SaveChangesAsync();
            Success("Müraciət silindi.");
            return RedirectToAction(nameof(Index));
        }
    }
}
