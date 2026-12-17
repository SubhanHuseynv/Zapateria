using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Zapateria.Areas.Admin.ViewModels;
using Zapateria.DAL;
using Zapateria.Models;

namespace Zapateria.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AccountController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;

        public AccountController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public IActionResult Login(string? returnUrl)
        {
            if (User.IsInRole(DbSeeder.AdminRole)) return RedirectToAction("Index", "Home");
            return View(new LoginVM { ReturnUrl = returnUrl });
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginVM vm)
        {
            if (!ModelState.IsValid) return View(vm);

            AppUser? user = await _userManager.FindByEmailAsync(vm.Email);
            if (user is null || !await _userManager.IsInRoleAsync(user, DbSeeder.AdminRole))
            {
                ModelState.AddModelError("", "E-poçt və ya parol yanlışdır.");
                return View(vm);
            }

            var result = await _signInManager.PasswordSignInAsync(user, vm.Password, vm.RememberMe, lockoutOnFailure: true);
            if (result.IsLockedOut)
            {
                ModelState.AddModelError("", "Çox sayda uğursuz cəhd. Bir neçə dəqiqə sonra yenidən yoxlayın.");
                return View(vm);
            }
            if (!result.Succeeded)
            {
                ModelState.AddModelError("", "E-poçt və ya parol yanlışdır.");
                return View(vm);
            }

            if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
                return LocalRedirect(vm.ReturnUrl);
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [Authorize(Roles = DbSeeder.AdminRole)]
        public IActionResult ChangePassword() => View(new ChangePasswordVM());

        [HttpPost]
        [Authorize(Roles = DbSeeder.AdminRole)]
        public async Task<IActionResult> ChangePassword(ChangePasswordVM vm)
        {
            if (!ModelState.IsValid) return View(vm);
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return RedirectToAction(nameof(Login));

            var result = await _userManager.ChangePasswordAsync(user, vm.CurrentPassword, vm.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
                return View(vm);
            }
            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = "Parol dəyişdirildi.";
            return RedirectToAction("Index", "Home");
        }
    }
}
