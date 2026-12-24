using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Services.Implementations;
using Zapateria.Services.Interfaces;
using Zapateria.Utilities.Helpers;
using Zapateria.ViewModels;

namespace Zapateria.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartService _cart;
        private readonly AppDbContext _context;
        private readonly ILayoutService _layout;
        private readonly OrderGuard _orders;

        public CartController(ICartService cart, AppDbContext context, ILayoutService layout, OrderGuard orders)
        {
            _orders = orders;
            _cart = cart;
            _context = context;
            _layout = layout;
        }

        // main.js fetch() sorğularına "X-Requested-With: fetch" başlığını əlavə edir
        private bool IsFetch => Request.Headers["X-Requested-With"] == "fetch";

        [Route("cart")]
        public async Task<IActionResult> Index() => View(await _cart.BuildAsync());

        [HttpPost("cart/add")]
        [RequestSizeLimit(64 * 1024)]
        public async Task<IActionResult> Add(int productId, int size, int? color, int quantity = 1)
        {
            string? error = await _cart.AddAsync(productId, size, color, quantity);

            // fetch() ilə gələn sorğuya səhifə yox, JSON cavab qaytarılır (səhifə yenilənmir)
            if (IsFetch)
            {
                return error != null
                    ? BadRequest(new { ok = false, message = error, count = _cart.Count() })
                    : Json(new { ok = true, message = "Məhsul səbətə əlavə olundu.", count = _cart.Count() });
            }

            if (error != null)
            {
                TempData["CartError"] = error;
                // Birbaşa məhsulun slug ünvanına (köhnə /shop/details/{id} → 301 əlavə yönləndirməsi olmadan)
                string? slug = productId > 0
                    ? await _context.Products.Where(p => p.Id == productId && p.IsActive).Select(p => p.Slug).FirstOrDefaultAsync()
                    : null;
                return slug != null
                    ? Redirect(Ui.ProductUrl(slug) + (size > 0 ? $"?size={size}" : ""))
                    : RedirectToAction(nameof(Index));
            }
            TempData["CartSuccess"] = "Məhsul səbətə əlavə olundu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cart/update")]
        [RequestSizeLimit(64 * 1024)]
        public IActionResult Update(string key, int quantity)
        {
            _cart.Update(key ?? "", quantity);
            if (IsFetch) return Json(new { ok = true, count = _cart.Count() });
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cart/remove")]
        [RequestSizeLimit(64 * 1024)]
        public IActionResult Remove(string key)
        {
            _cart.Remove(key ?? "");
            if (IsFetch) return Json(new { ok = true, count = _cart.Count() });
            return RedirectToAction(nameof(Index));
        }

        [Route("checkout")]
        public async Task<IActionResult> Checkout()
        {
            var cart = await _cart.BuildAsync();
            if (cart.ValidItems.Count == 0 || cart.HasProblems) return RedirectToAction(nameof(Index));
            return View(new CheckoutVM { Cart = cart, FormId = Guid.NewGuid().ToString("N") });
        }

        // Eyni IP-dən qısa müddətdə çoxlu saxta sifarişin qarşısını alır (Program.cs → "checkout" siyasəti)
        [HttpPost("checkout")]
        [RequestSizeLimit(64 * 1024)]
        [EnableRateLimiting("checkout")]
        public async Task<IActionResult> Checkout(CheckoutVM vm)
        {
            var cart = await _cart.BuildAsync();
            if (cart.ValidItems.Count == 0 || cart.HasProblems)
            {
                TempData["CartError"] = "Səbətdə dəyişiklik olub, zəhmət olmasa yoxlayın.";
                return RedirectToAction(nameof(Index));
            }

            string phoneDigits = new string((vm.Phone ?? "").Where(char.IsDigit).ToArray());
            if (phoneDigits.Length is < 9 or > 15)
                ModelState.AddModelError(nameof(vm.Phone), "Telefon nömrəsi düzgün deyil (məs. 055 123 45 67)");

            if (!ModelState.IsValid)
            {
                vm.Cart = cart;
                return View(vm);
            }

            // Qiymət, ad və şəkil bazadan götürülür; formadan gələn yalnız müştəri məlumatıdır
            var order = new Order
            {
                CustomerName = Ui.CleanText(vm.CustomerName),
                Phone = vm.Phone!.Trim(),
                Address = Ui.CleanText(vm.Address),
                Note = string.IsNullOrWhiteSpace(vm.Note) ? null : Ui.CleanText(vm.Note),
                Subtotal = cart.Subtotal,
                DeliveryFee = cart.DeliveryFee,
                Total = cart.Total,
                Items = cart.ValidItems.Select(i => new OrderItem
                {
                    ProductId = i.ProductId,
                    ProductName = i.Name,
                    Sku = i.Sku,
                    Image = i.Image,
                    Size = i.Size,
                    ColorName = i.ColorName,
                    UnitPrice = i.UnitPrice,
                    Quantity = i.Quantity
                }).ToList()
            };
            // İkiqat klik və ya təkrar göndərmə ikinci sifariş yaratmır
            string? once = Guid.TryParse(vm.FormId, out var formId) ? $"{formId:N}|{Request.Cookies[CartService.CookieName]}" : null;
            int orderId = await _orders.RunOnceAsync(once, async () =>
            {
                _context.Orders.Add(order);
                await _context.SaveChangesAsync();
                return order.Id;
            });

            _cart.Clear();
            TempData["OrderId"] = orderId;
            return RedirectToAction(nameof(Success));
        }

        // Nəticə səhifəsi yalnız sifarişi verən brauzerdə bir dəfə açılır (TempData), nömrə ilə başqasının sifarişinə baxmaq olmur
        [Route("checkout/success")]
        public async Task<IActionResult> Success()
        {
            if (TempData["OrderId"] is not int id) return RedirectToAction("Index", "Home");
            var order = await _context.Orders.FindAsync(id);
            if (order is null) return RedirectToAction("Index", "Home");
            await _context.Entry(order).Collection(o => o.Items).LoadAsync();

            var settings = await _layout.GetSettingAsync();
            return View(new OrderSuccessVM
            {
                Number = order.Number,
                Total = order.Total,
                ItemCount = order.Items.Sum(i => i.Quantity),
                WhatsAppNumber = settings["WhatsAppNumber"]
            });
        }
    }
}
