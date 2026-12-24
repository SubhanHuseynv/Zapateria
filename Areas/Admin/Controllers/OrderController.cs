using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.Areas.Admin.ViewModels;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    public class OrderController : AdminBaseController
    {
        private const int PageSize = 20;
        private readonly AppDbContext _context;

        public OrderController(AppDbContext context)
        {
            _context = context;
        }

        // GET status, q (nömrə, ad, telefon), page
        public async Task<IActionResult> Index(OrderStatus? status, string? q, int page = 1)
        {
            IQueryable<Order> query = _context.Orders;
            if (status.HasValue) query = query.Where(o => o.Status == status);
            if (!string.IsNullOrWhiteSpace(q))
            {
                string term = q.Trim();
                // "ZP-00012" və ya "12" kimi nömrə ilə axtarış
                string digits = new string(term.Where(char.IsDigit).ToArray());
                int.TryParse(digits.Length is > 0 and <= 9 ? digits : "0", out int id);
                string pattern = Ui.LikePattern(term);
                query = query.Where(o => o.Id == id
                                      || EF.Functions.ILike(o.CustomerName, pattern, "\\")
                                      || EF.Functions.ILike(o.Phone, pattern, "\\"));
            }

            int total = await query.CountAsync();
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            var counts = await _context.Orders.GroupBy(o => o.Status)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            OrderListVM vm = new()
            {
                Status = status,
                Q = q,
                Page = page,
                TotalPages = totalPages,
                Total = total,
                Counts = counts,
                Orders = await query.OrderByDescending(o => o.Id)
                    .Skip((page - 1) * PageSize).Take(PageSize)
                    .Select(o => new OrderRowVM
                    {
                        Id = o.Id,
                        CustomerName = o.CustomerName,
                        Phone = o.Phone,
                        CreatedAt = o.CreatedAt,
                        Status = o.Status,
                        Total = o.Total,
                        ItemCount = o.Items.Sum(i => i.Quantity)
                    }).ToListAsync()
            };
            return View(vm);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id is null or < 1) return BadRequest();
            var order = await _context.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound();
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Update(int id, OrderStatus status, string? adminNote)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order is null) return NotFound();
            if (!Enum.IsDefined(status))
            {
                Error("Status düzgün deyil.");
                return RedirectToAction(nameof(Details), new { id });
            }
            if (adminNote?.Length > 1000)
            {
                Error("Qeyd ən çox 1000 simvol ola bilər.");
                return RedirectToAction(nameof(Details), new { id });
            }

            order.Status = status;
            order.AdminNote = string.IsNullOrWhiteSpace(adminNote) ? null : adminNote.Trim();
            order.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            Success($"{order.Number}: status “{Ui.OrderStatusName(status)}” oldu.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // Yalnız ləğv edilmiş sifariş silinə bilər (spam/test sifarişləri üçün); qalanlar tarixçədə qalır
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order is null) return NotFound();
            if (order.Status != OrderStatus.Cancelled)
            {
                Error("Yalnız ləğv edilmiş sifarişi silmək olar.");
                return RedirectToAction(nameof(Details), new { id });
            }
            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();
            Success($"{order.Number} silindi.");
            return RedirectToAction(nameof(Index));
        }
    }
}
