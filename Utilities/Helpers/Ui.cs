using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http.Extensions;

namespace Zapateria.Utilities.Helpers
{
    // Görünüşlərdə istifadə olunan kiçik köməkçilər
    public static class Ui
    {
        public static readonly Dictionary<string, string> Origins = new()
        {
            ["IT"] = "İtaliya",
            ["ES"] = "İspaniya",
            ["PT"] = "Portuqaliya",
            ["DE"] = "Almaniya",
            ["FR"] = "Fransa",
            ["DK"] = "Danimarka",
        };

        public static readonly Dictionary<string, string> Genders = new()
        {
            ["men"] = "Kişi",
            ["women"] = "Qadın",
        };

        private static readonly string[] Months =
        {
            "yanvar", "fevral", "mart", "aprel", "may", "iyun",
            "iyul", "avqust", "sentyabr", "oktyabr", "noyabr", "dekabr"
        };

        public static string OriginName(string? code) =>
            code != null && Origins.TryGetValue(code, out var name) ? name : code ?? "";

        public static readonly Dictionary<Zapateria.Models.OrderStatus, string> OrderStatuses = new()
        {
            [Zapateria.Models.OrderStatus.New] = "Yeni",
            [Zapateria.Models.OrderStatus.Confirmed] = "Təsdiqləndi",
            [Zapateria.Models.OrderStatus.Shipped] = "Göndərildi",
            [Zapateria.Models.OrderStatus.Delivered] = "Çatdırıldı",
            [Zapateria.Models.OrderStatus.Cancelled] = "Ləğv edildi",
        };

        public static string OrderStatusName(Zapateria.Models.OrderStatus status) =>
            OrderStatuses.TryGetValue(status, out var name) ? name : status.ToString();

        // Admin siyahısında status nişanının rəngi (style.css-də mövcud siniflər)
        public static string OrderStatusClass(Zapateria.Models.OrderStatus status) => status switch
        {
            Zapateria.Models.OrderStatus.New => "bg-amber-100 text-ink",
            Zapateria.Models.OrderStatus.Confirmed => "bg-mist text-navy",
            Zapateria.Models.OrderStatus.Shipped => "bg-mist text-navy",
            Zapateria.Models.OrderStatus.Delivered => "bg-emerald-100 text-emerald-800",
            _ => "bg-zinc-200 text-zinc-700",
        };

        // Məhsul səhifəsinin ünvanı: /shop/{slug}
        public static string ProductUrl(string slug) => "/shop/" + Uri.EscapeDataString(slug);

        public static string GenderName(string? gender) =>
            gender != null && Genders.TryGetValue(gender, out var name) ? name : gender ?? "";

        public static string Price(decimal price) =>
            price.ToString("0.##", CultureInfo.InvariantCulture) + " ₼";

        public static string Number(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        public static int DiscountPercent(decimal price, decimal? oldPrice) =>
            oldPrice is > 0 && oldPrice > price ? (int)Math.Round((oldPrice.Value - price) / oldPrice.Value * 100) : 0;

        // 10 noyabr 2026
        public static string AzDate(DateTime date) => $"{date.Day} {Months[date.Month - 1]} {date.Year}";

        // Oxu müddəti: söz sayı / 200, yuxarı yuvarlaq, ən azı 1 dəqiqə
        public static int ReadMinutes(string? content)
        {
            int words = string.IsNullOrWhiteSpace(content) ? 0 : Regex.Matches(content, @"\S+").Count;
            return Math.Max(1, (int)Math.Ceiling(words / 200.0));
        }

        public static IEnumerable<string> Paragraphs(string? content) =>
            (content ?? "").Split('\n').Select(p => p.Trim()).Where(p => p.Length > 0);

        // Admin-in yazdığı link: yalnız sayt daxili (/shop) və ya https://. "//evil.com" və "/\\evil.com" başqa sayta aparır, ona görə qəbul edilmir.
        public static bool IsSafeLink(string? url)
        {
            if (string.IsNullOrWhiteSpace(url) || url.Any(char.IsControl) || url.Contains('\\')) return false;
            if (url[0] == '/') return url.Length == 1 || url[1] != '/';
            return IsHttpsUrl(url);
        }

        public static bool IsHttpsUrl(string? url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && uri.Host.Length > 0;

        // ILIKE üçün axtarış şablonu: % və _ adi simvol kimi axtarılır (EF.Functions.ILike(..., pattern, "\\") ilə istifadə edin)
        public static string LikePattern(string? text)
        {
            string term = CleanText(text);
            if (term.Length > 80) term = term[..80];
            return "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        }

        // İdarəedici simvolları (PostgreSQL-in qəbul etmədiyi 0 baytı daxil) atır, sətir keçidləri qalır
        public static string CleanText(string? text) =>
            new string((text ?? "").Where(c => !char.IsControl(c) || c is '\n' or '\r' or '\t').ToArray()).Trim();

        // "055 442 32 93" → "tel:+994554423293"
        public static string TelHref(string? phone)
        {
            string digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
            if (digits.StartsWith("0")) digits = "994" + digits[1..];
            return "tel:+" + digits;
        }

        // Azərbaycan hərflərini latına çevirib slug yaradır: "Çatdırılma neçəyədir?" → "catdirilma-neceyedir"
        public static string Slugify(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            var map = new Dictionary<char, string>
            {
                ['ə'] = "e", ['ı'] = "i", ['ö'] = "o", ['ü'] = "u", ['ş'] = "s", ['ç'] = "c", ['ğ'] = "g",
                ['Ə'] = "e", ['I'] = "i", ['İ'] = "i", ['Ö'] = "o", ['Ü'] = "u", ['Ş'] = "s", ['Ç'] = "c", ['Ğ'] = "g",
            };
            var sb = new StringBuilder();
            foreach (char c in text.Trim())
                sb.Append(map.TryGetValue(c, out var r) ? r : c.ToString());

            // qalan diakritikləri (á, é, ç…) sil
            string normalized = sb.ToString().Normalize(NormalizationForm.FormD);
            var clean = new StringBuilder();
            foreach (char c in normalized)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) clean.Append(c);

            string slug = Regex.Replace(clean.ToString().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            return slug.Length > 60 ? slug[..60].Trim('-') : slug;
        }

        // Canonical üçün: boş və izləmə parametrlərini (utm_*, fbclid, gclid) atır, page=1-i atır
        public static string CleanQuery(HttpRequest request)
        {
            var qb = new QueryBuilder();
            foreach (var pair in request.Query.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                string key = pair.Key.ToLowerInvariant();
                if (key.StartsWith("utm_") || key is "fbclid" or "gclid") continue;
                foreach (var v in pair.Value)
                {
                    if (string.IsNullOrEmpty(v) || (key == "page" && v == "1")) continue;
                    qb.Add(pair.Key, v!);
                }
            }
            return qb.ToQueryString().Value ?? "";
        }

        // Cari ünvanın query-sini saxlayaraq bir parametri dəyişir (səhifələmə üçün)
        public static string WithQuery(HttpRequest request, string key, string? value)
        {
            var qb = new QueryBuilder();
            foreach (var pair in request.Query)
            {
                if (string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase)) continue;
                foreach (var v in pair.Value)
                    if (!string.IsNullOrEmpty(v)) qb.Add(pair.Key, v!);
            }
            if (!string.IsNullOrEmpty(value)) qb.Add(key, value);
            return request.PathBase + request.Path + qb.ToQueryString();
        }

        // Səhifələmə: 1 … 4 5 6 … 27 (null = "…")
        public static List<int?> PageList(int current, int total)
        {
            var pages = new List<int?>();
            for (int i = 1; i <= total; i++)
            {
                if (i == 1 || i == total || Math.Abs(i - current) <= 1)
                    pages.Add(i);
                else if (pages.Count > 0 && pages[^1] != null)
                    pages.Add(null);
            }
            return pages;
        }
    }
}
