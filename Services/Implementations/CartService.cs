using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Services.Interfaces;
using Zapateria.ViewModels;

namespace Zapateria.Services.Implementations
{
    // Səbət "cart" cookie-sində saxlanılır: "məhsulId.ölçü.rəngId.say" sətirləri "_" ilə ayrılır (məs. 1.40.2.1_5.41.0.2).
    // Cookie-də qiymət saxlanılmır: məbləğ hər dəfə bazadan hesablanır, ona görə müştəri qiyməti dəyişə bilməz.
    public class CartService : ICartService
    {
        public const string CookieName = "cart";
        public const int MaxQuantity = 10;
        private const int MaxLines = 20;

        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _http;
        private readonly ILayoutService _layout;

        public CartService(AppDbContext context, IHttpContextAccessor http, ILayoutService layout)
        {
            _context = context;
            _http = http;
            _layout = layout;
        }

        private record Line(int ProductId, int Size, int ColorId, int Quantity)
        {
            public string Key => $"{ProductId}.{Size}.{ColorId}";
        }

        private HttpContext Http => _http.HttpContext ?? throw new InvalidOperationException("HttpContext yoxdur");

        private List<Line>? _lines; // sorğu ərzində yazılan dəyişiklikləri də görmək üçün

        private List<Line> Read()
        {
            if (_lines != null) return _lines;
            var lines = new List<Line>();
            string raw = Http.Request.Cookies[CookieName] ?? "";
            foreach (var part in raw.Split('_', StringSplitOptions.RemoveEmptyEntries))
            {
                var n = part.Split('.');
                if (n.Length != 4) continue;
                if (!int.TryParse(n[0], out int p) || !int.TryParse(n[1], out int s) ||
                    !int.TryParse(n[2], out int c) || !int.TryParse(n[3], out int q)) continue;
                if (p < 1 || s < 1 || c < 0 || q < 1) continue;
                var line = new Line(p, s, c, Math.Min(q, MaxQuantity));
                if (lines.All(l => l.Key != line.Key)) lines.Add(line);
                if (lines.Count >= MaxLines) break;
            }
            return _lines = lines;
        }

        private void Write(List<Line> lines)
        {
            _lines = lines;
            if (lines.Count == 0)
            {
                Http.Response.Cookies.Delete(CookieName);
                return;
            }
            string value = string.Join("_", lines.Select(l => string.Join(".", l.ProductId, l.Size, l.ColorId, l.Quantity)));
            Http.Response.Cookies.Append(CookieName, value, new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = Http.Request.IsHttps,
                Expires = DateTimeOffset.Now.AddDays(30)
            });
        }

        public int Count() => Read().Sum(l => l.Quantity);

        public async Task<string?> AddAsync(int productId, int size, int? colorId, int quantity)
        {
            quantity = Math.Clamp(quantity, 1, MaxQuantity);
            var product = await _context.Products
                .Include(p => p.ProductSizes).ThenInclude(ps => ps.Size)
                .Include(p => p.ProductColors)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
            if (product is null) return "Məhsul tapılmadı.";

            var productSize = product.ProductSizes.FirstOrDefault(ps => ps.Size.Eu == size);
            if (productSize is null) return "Ölçü seçin.";
            if (!productSize.InStock) return $"{size} ölçüsü bitib.";

            int color = colorId ?? 0;
            if (product.ProductColors.Count > 0)
            {
                if (!product.ProductColors.Any(pc => pc.ColorId == color)) return "Rəng seçin.";
            }
            else color = 0;

            var lines = Read().ToList();
            var key = new Line(productId, size, color, 0).Key;
            var existing = lines.FirstOrDefault(l => l.Key == key);
            if (existing != null)
            {
                lines[lines.IndexOf(existing)] = existing with { Quantity = Math.Min(MaxQuantity, existing.Quantity + quantity) };
            }
            else
            {
                if (lines.Count >= MaxLines) return $"Səbətdə ən çox {MaxLines} fərqli məhsul ola bilər.";
                lines.Add(new Line(productId, size, color, quantity));
            }
            Write(lines);
            return null;
        }

        public void Update(string key, int quantity)
        {
            var lines = Read().ToList();
            var line = lines.FirstOrDefault(l => l.Key == key);
            if (line is null) return;
            if (quantity < 1) lines.Remove(line);
            else lines[lines.IndexOf(line)] = line with { Quantity = Math.Min(MaxQuantity, quantity) };
            Write(lines);
        }

        public void Remove(string key) => Update(key, 0);

        public void Clear() => Write(new List<Line>());

        public async Task<CartVM> BuildAsync()
        {
            var settings = await _layout.GetSettingAsync();
            decimal.TryParse(settings["DeliveryFee"], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal fee);
            var cart = new CartVM { DeliveryFee = Math.Max(0, fee), DeliveryNote = settings["DeliveryNote"] };

            var lines = Read();
            if (lines.Count == 0) return cart;

            var ids = lines.Select(l => l.ProductId).Distinct().ToList();
            var products = await _context.Products
                .Include(p => p.Brand)
                .Include(p => p.ProductSizes).ThenInclude(ps => ps.Size)
                .Include(p => p.ProductColors).ThenInclude(pc => pc.Color)
                .AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .ToListAsync();

            foreach (var line in lines)
            {
                var p = products.FirstOrDefault(x => x.Id == line.ProductId);
                var item = new CartItemVM
                {
                    Key = line.Key,
                    ProductId = line.ProductId,
                    Size = line.Size,
                    Quantity = line.Quantity,
                    Name = p?.Name ?? "Silinmiş məhsul",
                    Image = p?.MainImage ?? "",
                };
                if (p is null || !p.IsActive)
                {
                    item.Problem = "Bu məhsul artıq satışda deyil.";
                    cart.Items.Add(item);
                    continue;
                }

                item.Slug = p.Slug;
                item.BrandName = p.Brand.Name;
                item.Sku = p.Sku;
                item.UnitPrice = p.Price;

                var ps = p.ProductSizes.FirstOrDefault(x => x.Size.Eu == line.Size);
                if (ps is null || !ps.InStock) item.Problem = $"{line.Size} ölçüsü artıq yoxdur.";

                if (p.ProductColors.Count > 0)
                {
                    var color = p.ProductColors.FirstOrDefault(pc => pc.ColorId == line.ColorId)?.Color;
                    if (color is null) item.Problem ??= "Seçilmiş rəng artıq yoxdur.";
                    else
                    {
                        item.ColorId = color.Id;
                        item.ColorName = color.Name;
                    }
                }
                cart.Items.Add(item);
            }
            return cart;
        }
    }
}
