using System.Globalization;
using System.IO.Compression;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Services.Implementations;
using Zapateria.Services.Interfaces;
using Zapateria.Utilities.Helpers;

namespace Zapateria
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            // DateTime.Now (Kind=Local) ilə timestamp sütunlarına yazmağa icazə verir
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

            // Serverin dili nəticəyə təsir etməsin: Azərbaycan dilli Windows-da "119.50" qiyməti 11950 kimi oxunurdu
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            // Linux serverlər adətən UTC ilə işləyir: sifariş vaxtları 4 saat geri görünməsin
            if (!OperatingSystem.IsWindows() && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TZ")))
            {
                Environment.SetEnvironmentVariable("TZ", "Asia/Baku");
                TimeZoneInfo.ClearCachedData();
            }

            var builder = WebApplication.CreateBuilder(args);

            // Parollar və gizli dəyərlər: lokalda appsettings.Local.json (git-ə düşmür),
            // serverdə isə mühit dəyişənləri (ConnectionStrings__Default, AdminSeed__Password).
            builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
            builder.Configuration.AddEnvironmentVariables();

            // "Server: Kestrel" başlığı göndərilmir
            builder.WebHost.ConfigureKestrel(opt => opt.AddServerHeader = false);

            // Yalnız öz domenlərimiz (AllowedHosts) qəbul olunur: saxta Host başlığı canonical/sitemap linklərini dəyişə bilməsin.
            // Render öz ünvanını (xxx.onrender.com) mühit dəyişəni ilə verir, siyahıya avtomatik əlavə olunur.
            string allowedHosts = builder.Configuration["AllowedHosts"] ?? "*";
            var renderHost = Environment.GetEnvironmentVariable("RENDER_EXTERNAL_HOSTNAME");
            if (allowedHosts != "*" && !string.IsNullOrWhiteSpace(renderHost))
            {
                allowedHosts += ";" + renderHost;
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["AllowedHosts"] = allowedHosts });
            }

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

            // Bağlantı sətrində göstərilməyibsə: PostgreSQL-in adi 100 bağlantı həddi tək bu saytla dolmasın,
            // donmuş sorğu isə müştərini 15 saniyədən çox gözlətməsin
            var db = new NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Default"));
            var defaults = new NpgsqlConnectionStringBuilder();
            if (db.MaxPoolSize == defaults.MaxPoolSize) db.MaxPoolSize = 50;
            if (db.CommandTimeout == defaults.CommandTimeout) db.CommandTimeout = 15;
            if (db.Timeout == defaults.Timeout) db.Timeout = 10;
            builder.Services.AddDbContextPool<AppDbContext>(options =>
                options.UseNpgsql(db.ConnectionString, npgsql =>
                {
                    // Qısa şəbəkə/baza kəsintisində sorğu özü təkrarlanır
                    npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(2), errorCodesToAdd: null);
                    // Ölçü × rəng × şəkil sətirləri bir-birinə vurulmasın
                    npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                }));

            builder.Services.AddSingleton<CatalogCache>();
            builder.Services.AddSingleton<OrderGuard>();
            builder.Services.AddSingleton<ViewCounter>();
            builder.Services.AddHostedService(sp => sp.GetRequiredService<ViewCounter>());

            // HTML, CSS və JS sıxılmış göndərilir (admin səhifələri istisna, aşağıda UseWhen)
            builder.Services.AddResponseCompression(opt =>
            {
                opt.EnableForHttps = true;
                opt.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[] { "image/svg+xml", "text/javascript" });
            });
            builder.Services.Configure<BrotliCompressionProviderOptions>(opt => opt.Level = CompressionLevel.Fastest);
            builder.Services.Configure<GzipCompressionProviderOptions>(opt => opt.Level = CompressionLevel.Fastest);

            // /health: hostinqin və ya monitorinqin yoxladığı ünvan. 200 = sayt və baza işləyir, 503 = baza cavab vermir
            builder.Services.AddHealthChecks().AddAsyncCheck("database", async ct =>
            {
                try
                {
                    await using var connection = new NpgsqlConnection(db.ConnectionString);
                    await connection.OpenAsync(ct);
                    return HealthCheckResult.Healthy();
                }
                catch (Exception)
                {
                    return HealthCheckResult.Unhealthy();
                }
            }, timeout: TimeSpan.FromSeconds(5));

            builder.Services.AddIdentity<AppUser, IdentityRole>(opt =>
            {
                opt.Password.RequireNonAlphanumeric = false;
                opt.Password.RequiredLength = 12;
                opt.Password.RequiredUniqueChars = 5;
                opt.User.RequireUniqueEmail = true;
                opt.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                opt.Lockout.MaxFailedAccessAttempts = 5;
            }).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();

            builder.Services.ConfigureApplicationCookie(opt =>
            {
                opt.LoginPath = "/admin/account/login";
                opt.AccessDeniedPath = "/admin/account/login";
                opt.Cookie.Name = "zapateria.auth";
                opt.Cookie.HttpOnly = true;
                opt.Cookie.SameSite = SameSiteMode.Strict;
                // Canlı serverdə admin cookie-si heç vaxt şifrəsiz (http) göndərilmir
                opt.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
                // 8 saat fəaliyyətsizlikdən sonra yenidən giriş tələb olunur
                opt.ExpireTimeSpan = TimeSpan.FromHours(8);
                opt.SlidingExpiration = true;
            });
            // Parol və ya 2FA dəyişəndə digər cihazlardakı sessiyalar ən geci 1 dəqiqəyə bağlanır
            builder.Services.Configure<SecurityStampValidatorOptions>(opt => opt.ValidationInterval = TimeSpan.FromMinutes(1));

            builder.Services.AddAntiforgery(opt =>
            {
                opt.Cookie.HttpOnly = true;
                opt.Cookie.SameSite = SameSiteMode.Strict;
                opt.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });
            builder.Services.Configure<CookieTempDataProviderOptions>(opt =>
            {
                opt.Cookie.HttpOnly = true;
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
                    opt.KnownIPNetworks.Clear();
                    opt.KnownProxies.Clear();
                    // Saytın qarşısındakı proksi sayı (məs. Cloudflare + Nginx = 2). Yalnız sondan bu qədər ünvana inanılır.
                    opt.ForwardLimit = Math.Max(1, builder.Configuration.GetValue("Hosting:ForwardLimit", 1));
                    // X-Forwarded-Host də yalnız öz domenlərimiz ola bilər
                    if (allowedHosts != "*")
                        opt.AllowedHosts = allowedHosts.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
                });
            }
            builder.Services.AddHsts(opt => opt.MaxAge = TimeSpan.FromDays(365));

            builder.Services.AddScoped<ILayoutService, LayoutService>();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICartService, CartService>();

            // Checkout: bir IP-dən 10 dəqiqədə ən çox 5 sifariş (spam/saxta sifarişlərə qarşı)
            builder.Services.AddRateLimiter(opt =>
            {
                opt.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                // Ümumi hədd: bir IP-dən dəqiqədə ən çox 600 səhifə sorğusu (şəkil, css və js sayılmır)
                opt.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => RateLimitPartition.GetFixedWindowLimiter(
                    ClientIp.Key(context),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 600, Window = TimeSpan.FromMinutes(1) }));
                // Admin girişi və parol əməliyyatları: bir IP-dən 5 dəqiqədə ən çox 10 cəhd (parol yığmağa qarşı)
                opt.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
                    ClientIp.Key(context),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(5) }));
                opt.AddPolicy("checkout", context => RateLimitPartition.GetFixedWindowLimiter(
                    ClientIp.Key(context),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
                // Əlaqə forması: bir IP-dən 10 dəqiqədə ən çox 3 müraciət
                opt.AddPolicy("contact", context => RateLimitPartition.GetFixedWindowLimiter(
                    ClientIp.Key(context),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 3, Window = TimeSpan.FromMinutes(10) }));
            });

            var app = builder.Build();

            if (behindProxy) app.UseForwardedHeaders();
            else if (!string.IsNullOrEmpty(port))
                app.Logger.LogWarning("Hosting:BehindProxy=false: proksi arxasında bütün müştərilər eyni IP kimi görünür və sorğu hədləri hamı üçün ortaq olur. Hosting__BehindProxy=true təyin edin.");

            // Server yenidən başlayanda baza hələ hazır olmaya bilər: sayt çökmür, 2 dəqiqəyə qədər gözləyir
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    await DbSeeder.SeedAsync(app.Services, app.Configuration, app.Logger);
                    break;
                }
                catch (Exception ex) when (attempt < 24 && IsConnectionProblem(ex))
                {
                    app.Logger.LogWarning("Baza hələ cavab vermir ({Attempt}/24), 5 saniyə sonra yenidən yoxlanılır: {Message}", attempt, ex.GetBaseException().Message);
                    await Task.Delay(TimeSpan.FromSeconds(5));
                }
            }
            WarnIfImagesReadOnly(app);

            // Yönləndirmədən əvvəl: hostinqin daxili http yoxlaması 307 yox, birbaşa cavab alsın
            app.UseHealthChecks("/health");

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/error/500");
                app.UseHsts();
            }
            if (app.Configuration.GetValue("Hosting:HttpsRedirect", true))
                app.UseHttpsRedirection();

            // Əsas təhlükəsizlik başlıqları (clickjacking, MIME sniffing, referer sızması)
            // CSP: skript yalnız öz serverimizdən işləyir; səhifəyə yeridilmiş <script> və onclick brauzer tərəfindən bloklanır.
            // style-src-də 'unsafe-inline' rəng nişanlarının style="background:#..." atributu üçündür.
            bool dev = app.Environment.IsDevelopment();
            string csp = string.Join("; ",
                "default-src 'self'",
                // Development: Visual Studio Browser Link / hot reload skriptləri
                "script-src 'self'" + (dev ? " http://localhost:* https://localhost:*" : ""),
                "connect-src 'self'" + (dev ? " http://localhost:* https://localhost:* ws://localhost:* wss://localhost:*" : ""),
                "style-src 'self' 'unsafe-inline'",
                "img-src 'self' data: blob:",
                "font-src 'self'",
                "object-src 'none'",
                "frame-src 'none'",
                "base-uri 'self'",
                "form-action 'self'",
                "frame-ancestors 'none'");
            app.Use(async (context, next) =>
            {
                var h = context.Response.Headers;
                h["X-Content-Type-Options"] = "nosniff";
                h["X-Frame-Options"] = "DENY";
                h["Content-Security-Policy"] = csp;
                h["Cross-Origin-Opener-Policy"] = "same-origin";
                h["Referrer-Policy"] = "strict-origin-when-cross-origin";
                h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";
                // Admin səhifələri (müştəri məlumatı) brauzer və proksi keşində qalmır, axtarışa düşmür
                if (context.Request.Path.StartsWithSegments("/admin"))
                {
                    h.CacheControl = "no-store";
                    h["X-Robots-Tag"] = "noindex, nofollow";
                }
                await next();
            });
            app.UseWhen(context => !context.Request.Path.StartsWithSegments("/admin"), branch => branch.UseResponseCompression());
            // 404 və digər status kodları üçün öz səhifəmiz
            app.UseStatusCodePagesWithReExecute("/error/{0}");

            // Şəkil və şriftlər brauzerdə 30 gün, versiyalı css/js (?v=...) 1 il keşlənir: fayl dəyişəndə ünvan da dəyişir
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
                        ctx.Context.Response.Headers.CacheControl = ctx.Context.Request.Query.ContainsKey("v")
                            ? "public,max-age=31536000,immutable"
                            : "public,max-age=2592000";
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

        private static bool IsConnectionProblem(Exception ex)
        {
            for (Exception? e = ex; e != null; e = e.InnerException)
            {
                // PostgresException = server cavab verib: yalnız "hazır deyil" (57P..) və "bağlantı çoxdur" (53300) gözləməyə dəyər
                if (e is PostgresException pg) return pg.SqlState.StartsWith("57P") || pg.SqlState == "53300";
                if (e is NpgsqlException or TimeoutException or System.Net.Sockets.SocketException) return true;
            }
            return false;
        }

        // Serverdə yazma icazəsi yoxdursa bunu müştəri şəkil yükləyəndə yox, açılışda bilək
        private static void WarnIfImagesReadOnly(WebApplication app)
        {
            try
            {
                string folder = Path.Combine(app.Environment.WebRootPath, "assets", "images", "products");
                Directory.CreateDirectory(folder);
                string probe = Path.Combine(folder, ".write-test-" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(probe, "");
                File.Delete(probe);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                app.Logger.LogError("wwwroot/assets/images qovluğuna yazmaq olmur, admin paneldən şəkil yüklənməyəcək: {Message}", ex.Message);
            }
        }
    }
}
