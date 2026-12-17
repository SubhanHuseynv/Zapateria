using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Controllers
{
    // Axtarış sistemləri üçün: /robots.txt və /sitemap.xml
    public class SeoController : Controller
    {
        private readonly AppDbContext _context;

        public SeoController(AppDbContext context)
        {
            _context = context;
        }

        private string Origin => $"{Request.Scheme}://{Request.Host}";

        [HttpGet("robots.txt")]
        [ResponseCache(Duration = 3600)]
        public IActionResult Robots()
        {
            var sb = new StringBuilder();
            sb.AppendLine("User-agent: *");
            sb.AppendLine("Disallow: /admin/");
            sb.AppendLine("Disallow: /cart");
            sb.AppendLine("Disallow: /checkout");
            sb.AppendLine("Disallow: /wishlist");
            sb.AppendLine();
            sb.AppendLine($"Sitemap: {Origin}/sitemap.xml");
            return Content(sb.ToString(), "text/plain", Encoding.UTF8);
        }

        [HttpGet("sitemap.xml")]
        [ResponseCache(Duration = 3600)]
        public async Task<IActionResult> Sitemap()
        {
            XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
            var urls = new List<XElement>();
            void Add(string path, DateTime? lastMod = null, string? priority = null)
            {
                var el = new XElement(ns + "url", new XElement(ns + "loc", Origin + path));
                if (lastMod.HasValue) el.Add(new XElement(ns + "lastmod", lastMod.Value.ToString("yyyy-MM-dd")));
                if (priority != null) el.Add(new XElement(ns + "priority", priority));
                urls.Add(el);
            }

            Add("/", priority: "1.0");
            Add("/shop", priority: "0.9");
            foreach (var path in new[] { "/blog", "/about", "/contact", "/faq", "/privacy", "/terms" })
                Add(path, priority: "0.5");

            var products = await _context.Products.AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Id)
                .Select(p => new { p.Slug, p.CreatedAt })
                .ToListAsync();
            foreach (var p in products) Add(Ui.ProductUrl(p.Slug), p.CreatedAt, "0.8");

            var today = DateTime.Today;
            var blogs = await _context.Blogs.AsNoTracking()
                .Where(b => b.IsActive && b.PublishedAt.Date <= today)
                .OrderBy(b => b.Id)
                .Select(b => new { b.Id, b.PublishedAt })
                .ToListAsync();
            foreach (var b in blogs) Add($"/blog/details/{b.Id}", b.PublishedAt, "0.6");

            var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement(ns + "urlset", urls));
            return Content(doc.Declaration + "\n" + doc.Root, "application/xml", Encoding.UTF8);
        }
    }
}
