using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    public class SettingController : AdminBaseController
    {
        // Sifarişlərin getdiyi nömrələr: dəyişmək üçün cari parol yenidən tələb olunur
        private static readonly string[] ProtectedKeys = { "WhatsAppNumber", "Phone" };
        private static readonly string[] LongKeys = { "PrivacyText", "TermsText", "AboutText" };

        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly ILogger<SettingController> _logger;

        public SettingController(AppDbContext context, UserManager<AppUser> userManager, ILogger<SettingController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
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
                values[key] = Ui.CleanText(form[key].ToString());

            foreach (var kv in values)
            {
                int max = LongKeys.Contains(kv.Key) ? 20000 : 500;
                if (kv.Value.Length > max) ModelState.AddModelError("", $"{kv.Key}: ən çox {max} simvol");
            }
            if (string.IsNullOrWhiteSpace(values["SiteName"]))
                ModelState.AddModelError("SiteName", "Saytın adı mütləqdir");
            if (!Regex.IsMatch(values["WhatsAppNumber"], @"\A[0-9]{10,15}\z"))
                ModelState.AddModelError("WhatsAppNumber", "WhatsApp nömrəsi 10–15 rəqəmdən ibarət olmalıdır (994…)");
            foreach (var key in new[] { "FacebookUrl", "YoutubeUrl" })
                if (values[key].Length > 0 && !Ui.IsHttpsUrl(values[key]))
                    ModelState.AddModelError(key, "Link https:// ilə başlamalıdır");
            // Çatdırılma haqqı: 0–1000 ₼, nöqtə və ya vergül ilə
            string fee = values["DeliveryFee"].Replace(',', '.');
            if (fee.Length == 0) fee = "0";
            if (!decimal.TryParse(fee, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out decimal feeValue)
                || feeValue < 0 || feeValue > 1000)
                ModelState.AddModelError("DeliveryFee", "Çatdırılma haqqı 0–1000 arası rəqəm olmalıdır");
            else
                values["DeliveryFee"] = feeValue.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            if (values["PromoButtonUrl"].Length > 0 && !Ui.IsSafeLink(values["PromoButtonUrl"]))
                ModelState.AddModelError("PromoButtonUrl", "Link “/” və ya “https://” ilə başlamalıdır");

            var existing = await _context.Settings.ToDictionaryAsync(s => s.Key);
            string Current(string key) => existing.TryGetValue(key, out var s) ? s.Value : SettingKeys.Defaults[key];
            var changedNumbers = ProtectedKeys.Where(k => Current(k) != values[k]).ToList();
            if (ModelState.IsValid && changedNumbers.Count > 0 && !await ConfirmPasswordAsync(form["CurrentPassword"].ToString()))
                ModelState.AddModelError("CurrentPassword", "WhatsApp və ya telefon nömrəsini dəyişmək üçün cari parolunuzu düzgün yazın");

            if (!ModelState.IsValid)
            {
                values["ValuesTitle"] = (await _context.Settings.FindAsync("ValuesTitle"))?.Value ?? SettingKeys.Defaults["ValuesTitle"];
                return View(values);
            }

            foreach (var key in changedNumbers)
                _logger.LogWarning("AUDIT {Key} dəyişdirildi: {Old} -> {New}, istifadəçi {User}, IP {Ip}",
                    key, Current(key), values[key], User.Identity?.Name, ClientIp.Key(HttpContext));
            foreach (var kv in values)
            {
                if (existing.TryGetValue(kv.Key, out var setting)) setting.Value = kv.Value;
                else _context.Settings.Add(new Setting { Key = kv.Key, Value = kv.Value });
            }
            await _context.SaveChangesAsync();
            Success("Parametrlər yadda saxlanıldı.");
            return RedirectToAction(nameof(Index));
        }

        // Açıq qalmış sessiya ilə nömrənin dəyişdirilməsinə qarşı. Səhv parollar girişdəki kimi sayılır və hesabı bloklayır.
        private async Task<bool> ConfirmPasswordAsync(string password)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null || password.Length == 0 || await _userManager.IsLockedOutAsync(user)) return false;
            if (await _userManager.CheckPasswordAsync(user, password))
            {
                await _userManager.ResetAccessFailedCountAsync(user);
                return true;
            }
            await _userManager.AccessFailedAsync(user);
            return false;
        }
    }
}
