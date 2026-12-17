using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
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

            // Parollar və gizli dəyərlər: lokalda appsettings.Local.json (git-ə düşmür),
            // serverdə isə mühit dəyişənləri (ConnectionStrings__Default, AdminSeed__Password).
            builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
            builder.Configuration.AddEnvironmentVariables();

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
                opt.Cookie.HttpOnly = true;
                opt.Cookie.SameSite = SameSiteMode.Lax;
                opt.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });

            // Şifrələmə açarları bazada: restart/deploy-dan sonra giriş və forma tokenləri etibarlı qalır
            builder.Services.AddDataProtection()
                .SetApplicationName("Zapateria")
                .PersistKeysToDbContext<AppDbContext>();

            // Nginx, IIS (out-of-process), Cloudflare və s. arxasında: əsl IP və https sxemi X-Forwarded-* başlıqlarından oxunur.
            // Yalnız "Hosting:BehindProxy": true olanda aktivdir, çünki birbaşa açıq serverdə bu başlıqları hər kəs saxtalaşdıra bilər.
            bool behindProxy = builder.Configuration.GetValue<bool>("Hosting:BehindProxy");
            if (behindProxy)
            {
                builder.Services.Configure<ForwardedHeadersOptions>(opt =>
                {
                    opt.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
                    opt.KnownNetworks.Clear();
                    opt.KnownProxies.Clear();
                });
            }
            builder.Services.AddHsts(opt => opt.MaxAge = TimeSpan.FromDays(180));

            builder.Services.AddScoped<ILayoutService, LayoutService>();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICartService, CartService>();

            // Checkout: bir IP-dən 10 dəqiqədə ən çox 5 sifariş (spam/saxta sifarişlərə qarşı)
            builder.Services.AddRateLimiter(opt =>
            {
                opt.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                opt.AddPolicy("checkout", context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
                // Əlaqə forması: bir IP-dən 10 dəqiqədə ən çox 3 müraciət
                opt.AddPolicy("contact", context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 3, Window = TimeSpan.FromMinutes(10) }));
            });

            var app = builder.Build();

            if (behindProxy) app.UseForwardedHeaders();

            await DbSeeder.SeedAsync(app.Services, app.Configuration, app.Logger);

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/error/500");
                app.UseHsts();
            }
            if (app.Configuration.GetValue("Hosting:HttpsRedirect", true))
                app.UseHttpsRedirection();

            // Əsas təhlükəsizlik başlıqları (clickjacking, MIME sniffing, referer sızması)
            app.Use(async (context, next) =>
            {
                var h = context.Response.Headers;
                h["X-Content-Type-Options"] = "nosniff";
                h["X-Frame-Options"] = "SAMEORIGIN";
                h["Referrer-Policy"] = "strict-origin-when-cross-origin";
                h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
                await next();
            });
            // 404 və digər status kodları üçün öz səhifəmiz
            app.UseStatusCodePagesWithReExecute("/error/{0}");

            // Şəkil və şriftlər brauzerdə 7 gün keşlənir (css/js asp-append-version ilə versiyalanır)
            // .js və .css faylları charset=utf-8 ilə göndərilir (içindəki Azərbaycan mətnləri hər brauzerdə düzgün oxunsun)
            var contentTypes = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
            contentTypes.Mappings[".js"] = "text/javascript; charset=utf-8";
            contentTypes.Mappings[".css"] = "text/css; charset=utf-8";
            app.UseStaticFiles(new StaticFileOptions
            {
                ContentTypeProvider = contentTypes,
                OnPrepareResponse = ctx =>
                {
                    if (ctx.Context.Request.Path.StartsWithSegments("/assets"))
                        ctx.Context.Response.Headers.CacheControl = "public,max-age=604800";
                }
            });
            app.UseRouting();
            app.UseRateLimiter();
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
