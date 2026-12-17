using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    public class SettingController : AdminBaseController
    {
        private readonly AppDbContext _context;

        public SettingController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var values = new Dictionary<string, string>(SettingKeys.Defaults);
            foreach (var s in await _context.Settings.ToListAsync()) values[s.Key] = s.Value;
            return View(values);
        }

        [HttpPost]
        public async Task<IActionResult> Index(IFormCollection form)
        {
            // Yalnız tanınan açarlar qəbul olunur (ValuesTitle "Dəyərlər" səhifəsindən dəyişir)
            var values = new Dictionary<string, string>();
            foreach (var key in SettingKeys.Defaults.Keys.Where(k => k != "ValuesTitle"))
                values[key] = form[key].ToString().Trim();

            if (string.IsNullOrWhiteSpace(values["SiteName"]))
                ModelState.AddModelError("SiteName", "Saytın adı mütləqdir");
            if (!Regex.IsMatch(values["WhatsAppNumber"], "^[0-9]{10,15}$"))
                ModelState.AddModelError("WhatsAppNumber", "WhatsApp nömrəsi 10–15 rəqəmdən ibarət olmalıdır (994…)");
            foreach (var key in new[] { "FacebookUrl", "YoutubeUrl" })
                if (values[key].Length > 0 && !values[key].StartsWith("https://"))
                    ModelState.AddModelError(key, "Link https:// ilə başlamalıdır");
            // Çatdırılma haqqı: 0–1000 ₼, nöqtə və ya vergül ilə
            string fee = values["DeliveryFee"].Replace(',', '.');
            if (fee.Length == 0) fee = "0";
            if (!decimal.TryParse(fee, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out decimal feeValue)
                || feeValue < 0 || feeValue > 1000)
                ModelState.AddModelError("DeliveryFee", "Çatdırılma haqqı 0–1000 arası rəqəm olmalıdır");
            else
                values["DeliveryFee"] = feeValue.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            if (values["PromoButtonUrl"].Length > 0 && !values["PromoButtonUrl"].StartsWith("/") && !values["PromoButtonUrl"].StartsWith("https://"))
                ModelState.AddModelError("PromoButtonUrl", "Link “/” və ya “https://” ilə başlamalıdır");

            if (!ModelState.IsValid)
            {
                values["ValuesTitle"] = (await _context.Settings.FindAsync("ValuesTitle"))?.Value ?? SettingKeys.Defaults["ValuesTitle"];
                return View(values);
            }

            var existing = await _context.Settings.ToDictionaryAsync(s => s.Key);
            foreach (var kv in values)
            {
                if (existing.TryGetValue(kv.Key, out var setting)) setting.Value = kv.Value;
                else _context.Settings.Add(new Setting { Key = kv.Key, Value = kv.Value });
            }
            await _context.SaveChangesAsync();
            Success("Parametrlər yadda saxlanıldı.");
            return RedirectToAction(nameof(Index));
        }
    }
}
