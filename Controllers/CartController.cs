using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Services.Interfaces;
using Zapateria.ViewModels;

namespace Zapateria.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartService _cart;
        private readonly AppDbContext _context;
        private readonly ILayoutService _layout;

        public CartController(ICartService cart, AppDbContext context, ILayoutService layout)
        {
            _cart = cart;
            _context = context;
            _layout = layout;
        }

        [Route("cart")]
        public async Task<IActionResult> Index() => View(await _cart.BuildAsync());

        [HttpPost("cart/add")]
        public async Task<IActionResult> Add(int productId, int size, int? color, int quantity = 1)
        {
            string? error = await _cart.AddAsync(productId, size, color, quantity);
            if (error != null)
            {
                TempData["CartError"] = error;
                return productId > 0
                    ? Redirect(Url.Action("Details", "Shop", new { id = productId }) + (size > 0 ? $"?size={size}" : ""))
                    : RedirectToAction(nameof(Index));
            }
            TempData["CartSuccess"] = "Məhsul səbətə əlavə olundu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cart/update")]
        public IActionResult Update(string key, int quantity)
        {
            _cart.Update(key ?? "", quantity);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cart/remove")]
        public IActionResult Remove(string key)
        {
            _cart.Remove(key ?? "");
            return RedirectToAction(nameof(Index));
        }

        [Route("checkout")]
        public async Task<IActionResult> Checkout()
        {
            var cart = await _cart.BuildAsync();
            if (cart.ValidItems.Count == 0 || cart.HasProblems) return RedirectToAction(nameof(Index));
            return View(new CheckoutVM { Cart = cart });
        }

        // Eyni IP-dən qısa müddətdə çoxlu saxta sifarişin qarşısını alır (Program.cs → "checkout" siyasəti)
        [HttpPost("checkout")]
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
                CustomerName = vm.CustomerName.Trim(),
                Phone = vm.Phone!.Trim(),
                Address = vm.Address.Trim(),
                Note = string.IsNullOrWhiteSpace(vm.Note) ? null : vm.Note.Trim(),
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
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            _cart.Clear();
            TempData["OrderId"] = order.Id;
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
