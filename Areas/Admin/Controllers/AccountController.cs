using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Zapateria.Areas.Admin.ViewModels;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AccountController : Controller
    {
        // Bütün uğursuz hallarda eyni mətn: hansı e-poçtun admin olduğunu və ya bloklandığını bilmək olmur
        private const string LoginFailed = "E-poçt və ya parol yanlışdır. Çox sayda cəhd etmisinizsə, 15 dəqiqə sonra yenidən yoxlayın.";
        private const string CodeFailed = "Kod yanlışdır. Çox sayda cəhd etmisinizsə, 15 dəqiqə sonra yenidən yoxlayın.";
        private static readonly string DummyHash = new PasswordHasher<AppUser>().HashPassword(new AppUser(), Guid.NewGuid().ToString());

        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly ILogger<AccountController> _logger;

        public AccountController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
        }

        private void Audit(string what) =>
            _logger.LogWarning("AUDIT {What}, istifadəçi {User}, IP {Ip}", what, User.Identity?.Name ?? "-", ClientIp.Key(HttpContext));

        private IActionResult GoTo(string? returnUrl) =>
            !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");

        [HttpGet]
        public IActionResult Login(string? returnUrl)
        {
            if (User.IsInRole(DbSeeder.AdminRole)) return RedirectToAction("Index", "Home");
            return View(new LoginVM { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [EnableRateLimiting("login")]
        [RequestSizeLimit(64 * 1024)]
        public async Task<IActionResult> Login(LoginVM vm)
        {
            if (!ModelState.IsValid) return View(vm);

            AppUser? user = await _userManager.FindByEmailAsync(vm.Email);
            bool allowed = user != null && await _userManager.IsInRoleAsync(user, DbSeeder.AdminRole) && !await _userManager.IsLockedOutAsync(user);
            if (!allowed)
            {
                // Parol yoxlaması qədər vaxt sərf olunur: cavabın sürətindən hesabın olub-olmadığı bilinmir
                _userManager.PasswordHasher.VerifyHashedPassword(new AppUser(), DummyHash, vm.Password);
                Audit("Uğursuz giriş");
                ModelState.AddModelError("", LoginFailed);
                return View(vm);
            }

            var result = await _signInManager.PasswordSignInAsync(user!, vm.Password, vm.RememberMe, lockoutOnFailure: true);
            if (result.RequiresTwoFactor)
                return RedirectToAction(nameof(LoginCode), new { returnUrl = vm.ReturnUrl, rememberMe = vm.RememberMe });
            if (!result.Succeeded)
            {
                Audit(result.IsLockedOut ? "Uğursuz giriş, hesab bloklandı" : "Uğursuz giriş");
                ModelState.AddModelError("", LoginFailed);
                return View(vm);
            }

            Audit("Admin daxil oldu");
            return GoTo(vm.ReturnUrl);
        }

        // Girişin ikinci addımı: tətbiqdəki 6 rəqəmli kod və ya ehtiyat kodu
        [HttpGet]
        public async Task<IActionResult> LoginCode(string? returnUrl, bool rememberMe = false)
        {
            if (await _signInManager.GetTwoFactorAuthenticationUserAsync() is null) return RedirectToAction(nameof(Login));
            return View(new LoginCodeVM { ReturnUrl = returnUrl, RememberMe = rememberMe });
        }

        [HttpPost]
        [EnableRateLimiting("login")]
        [RequestSizeLimit(64 * 1024)]
        public async Task<IActionResult> LoginCode(LoginCodeVM vm)
        {
            var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user is null) return RedirectToAction(nameof(Login));
            if (!ModelState.IsValid) return View(vm);

            string code = vm.Code.Replace(" ", "");
            bool ok = false;
            if (!await _userManager.IsLockedOutAsync(user))
            {
                if (code.Length == 6 && code.All(char.IsAsciiDigit))
                    ok = (await _signInManager.TwoFactorAuthenticatorSignInAsync(code, vm.RememberMe, rememberClient: false)).Succeeded;
                else
                {
                    ok = (await _signInManager.TwoFactorRecoveryCodeSignInAsync(code)).Succeeded;
                    // Identity ehtiyat kodunda səhv cəhdləri saymır
                    if (!ok) await _userManager.AccessFailedAsync(user);
                }
            }
            if (!ok)
            {
                Audit("Uğursuz 2FA kodu");
                ModelState.AddModelError("", CodeFailed);
                return View(vm);
            }
            Audit("Admin daxil oldu (2FA)");
            return GoTo(vm.ReturnUrl);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        [Authorize(Roles = DbSeeder.AdminRole)]
        public IActionResult ChangePassword() => View(new ChangePasswordVM());

        [HttpPost]
        [Authorize(Roles = DbSeeder.AdminRole)]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> ChangePassword(ChangePasswordVM vm)
        {
            if (!ModelState.IsValid) return View(vm);
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return RedirectToAction(nameof(Login));

            var result = await _userManager.ChangePasswordAsync(user, vm.CurrentPassword, vm.NewPassword);
            if (!result.Succeeded)
            {
                Audit("Parol dəyişdirilmədi");
                foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
                return View(vm);
            }
            await _signInManager.RefreshSignInAsync(user);
            Audit("Parol dəyişdirildi");
            TempData["Success"] = "Parol dəyişdirildi.";
            return RedirectToAction("Index", "Home");
        }

        // ───────── İkiaddımlı giriş (2FA) ─────────
        [HttpGet]
        [Authorize(Roles = DbSeeder.AdminRole)]
        public async Task<IActionResult> TwoFactor()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return RedirectToAction(nameof(Login));
            return View(await BuildTwoFactorAsync(user));
        }

        [HttpPost]
        [Authorize(Roles = DbSeeder.AdminRole)]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> EnableTwoFactor(string? password, string? code)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return RedirectToAction(nameof(Login));
            if (user.TwoFactorEnabled) return RedirectToAction(nameof(TwoFactor));

            if (!await _userManager.CheckPasswordAsync(user, password ?? ""))
                ModelState.AddModelError("", "Cari parol yanlışdır.");
            else if (!await _userManager.VerifyTwoFactorTokenAsync(user, _userManager.Options.Tokens.AuthenticatorTokenProvider, (code ?? "").Replace(" ", "")))
                ModelState.AddModelError("", "Kod yanlışdır. Telefonun saatı düzgün olmalıdır.");
            if (!ModelState.IsValid) return View(nameof(TwoFactor), await BuildTwoFactorAsync(user));

            await _userManager.SetTwoFactorEnabledAsync(user, true);
            var codes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
            await _signInManager.RefreshSignInAsync(user);
            Audit("2FA aktiv edildi");
            // Ehtiyat kodları yalnız bu cavabda, bir dəfə göstərilir
            return View(nameof(TwoFactor), new TwoFactorVM { Enabled = true, RecoveryCodes = codes?.ToList() ?? new() });
        }

        [HttpPost]
        [Authorize(Roles = DbSeeder.AdminRole)]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> DisableTwoFactor(string? password)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return RedirectToAction(nameof(Login));
            if (!await _userManager.CheckPasswordAsync(user, password ?? ""))
            {
                ModelState.AddModelError("", "Cari parol yanlışdır.");
                return View(nameof(TwoFactor), await BuildTwoFactorAsync(user));
            }
            await _userManager.SetTwoFactorEnabledAsync(user, false);
            await _userManager.ResetAuthenticatorKeyAsync(user); // köhnə açar bir daha işləmir
            await _signInManager.RefreshSignInAsync(user);
            Audit("2FA söndürüldü");
            TempData["Success"] = "İkiaddımlı giriş söndürüldü.";
            return RedirectToAction(nameof(TwoFactor));
        }

        private async Task<TwoFactorVM> BuildTwoFactorAsync(AppUser user)
        {
            if (user.TwoFactorEnabled)
                return new TwoFactorVM { Enabled = true, RecoveryCodesLeft = await _userManager.CountRecoveryCodesAsync(user) };

            string? key = await _userManager.GetAuthenticatorKeyAsync(user);
            if (string.IsNullOrEmpty(key))
            {
                await _userManager.ResetAuthenticatorKeyAsync(user);
                await _signInManager.RefreshSignInAsync(user);
                key = await _userManager.GetAuthenticatorKeyAsync(user);
            }
            string label = UrlEncoder.Default.Encode($"Zapateria:{user.Email}");
            return new TwoFactorVM
            {
                Key = string.Join(" ", key!.Chunk(4).Select(c => new string(c))),
                AppLink = $"otpauth://totp/{label}?secret={key}&issuer=Zapateria&digits=6"
            };
        }
    }
}
