using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Services.Implementations;
using Zapateria.Services.Interfaces;

namespace Zapateria
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            // DateTime.Now (Kind=Local) ilə timestamp sütunlarına yazmağa icazə verir
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

            var builder = WebApplication.CreateBuilder(args);

            // Render PORT mühit dəyişənini verir
            var port = Environment.GetEnvironmentVariable("PORT");
            if (!string.IsNullOrEmpty(port))
                builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

            builder.Services.AddControllersWithViews(opt =>
            {
                // Bütün POST formalarında antiforgery token yoxlanılır
                opt.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
                opt.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
            });

            // Linklər kiçik hərflə: /shop/details/1
            builder.Services.AddRouting(opt => opt.LowercaseUrls = true);

            // Azərbaycan hərfləri HTML-də &#x259; kimi deyil, olduğu kimi yazılsın
            builder.Services.AddSingleton(System.Text.Encodings.Web.HtmlEncoder.Create(System.Text.Unicode.UnicodeRanges.All));

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

            builder.Services.AddIdentity<AppUser, IdentityRole>(opt =>
            {
                opt.Password.RequireNonAlphanumeric = false;
                opt.Password.RequiredLength = 8;
                opt.User.RequireUniqueEmail = true;
                opt.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                opt.Lockout.MaxFailedAccessAttempts = 5;
            }).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();

            builder.Services.ConfigureApplicationCookie(opt =>
            {
                opt.LoginPath = "/admin/account/login";
                opt.AccessDeniedPath = "/admin/account/login";
                opt.Cookie.Name = "zapateria.auth";
            });

            builder.Services.AddScoped<ILayoutService, LayoutService>();

            var app = builder.Build();

            await DbSeeder.SeedAsync(app.Services, app.Configuration, app.Logger);

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/error/500");
            }
            // 404 və digər status kodları üçün öz səhifəmiz
            app.UseStatusCodePagesWithReExecute("/error/{0}");

            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
