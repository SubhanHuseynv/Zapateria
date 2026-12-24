using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Zapateria.Models;
using Zapateria.Utilities.Helpers;

namespace Zapateria.DAL
{
    // Proqram açılanda: migration-ları tətbiq edir, admin istifadəçisini və ilkin məlumatı (şablondakı nümunələr) yaradır.
    public static class DbSeeder
    {
        public const string AdminRole = "Admin";

        public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            // Cədvəl dəyişiklikləri böyük bazada adi sorğudan uzun çəkə bilər
            db.Database.SetCommandTimeout(TimeSpan.FromMinutes(5));
            await db.Database.MigrateAsync();
            db.Database.SetCommandTimeout((int?)null);

            await SeedAdminAsync(scope.ServiceProvider, config, logger);
            await SeedSettingsAsync(db);

            // Şablondakı nümunə məhsullar, bloq, slaydlar və s. yalnız "SeedDemoData": true olanda yaradılır.
            // Canlı (Production) bazada bu açar false qalmalıdır ki, müştərinin mağazasına saxta məlumat düşməsin.
            if (config.GetValue<bool>("SeedDemoData"))
            {
                if (!await db.Sizes.AnyAsync()) await SeedCatalogAsync(db);
                if (!await db.Slides.AnyAsync()) await SeedContentAsync(db);
            }
            else if (!await db.Sizes.AnyAsync())
            {
                // Boş mağaza üçün yalnız ölçü cədvəli və kateqoriyalar lazımdır (məhsul formu və menyu bunlarsız işləmir)
                await SeedBaseCatalogAsync(db);
            }
        }

        private static async Task SeedAdminAsync(IServiceProvider sp, IConfiguration config, ILogger logger)
        {
            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = sp.GetRequiredService<UserManager<AppUser>>();

            if (!await roleManager.RoleExistsAsync(AdminRole))
                await roleManager.CreateAsync(new IdentityRole(AdminRole));

            string? email = config["AdminSeed:Email"];
            string? password = config["AdminSeed:Password"];
            if (string.IsNullOrWhiteSpace(email)) return;
            if (await userManager.FindByEmailAsync(email) != null) return;

            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("Admin istifadəçisi yaradılmadı: AdminSeed:Password təyin olunmayıb.");
                return;
            }

            var admin = new AppUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "Admin" };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                logger.LogError("Admin yaradılmadı: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
                return;
            }
            await userManager.AddToRoleAsync(admin, AdminRole);
        }

        private static async Task SeedSettingsAsync(AppDbContext db)
        {
            var existing = await db.Settings.Select(s => s.Key).ToListAsync();
            foreach (var kv in SettingKeys.Defaults.Where(d => !existing.Contains(d.Key)))
                db.Settings.Add(new Setting { Key = kv.Key, Value = kv.Value });
            await db.SaveChangesAsync();
        }

        // Boş mağaza üçün də lazım olan əsas sorğu cədvəlləri: ölçülər, rənglər, materiallar, kateqoriyalar
        private static async Task SeedBaseCatalogAsync(AppDbContext db)
        {
            var sizes = Enumerable.Range(35, 12).Select(eu => new Size { Eu = eu }).ToList();
            db.Sizes.AddRange(sizes);

            var colors = new List<Color>
            {
                new() { Name = "Qara", Key = "black", Hex = "#111111" },
                new() { Name = "Ağ", Key = "white", Hex = "#F5F5F2" },
                new() { Name = "Tünd göy", Key = "navy", Hex = "#0A1F44" },
                new() { Name = "Qəhvəyi", Key = "brown", Hex = "#6B4226" },
                new() { Name = "Bej", Key = "beige", Hex = "#D8C7A8" },
                new() { Name = "Boz", Key = "grey", Hex = "#8D9096" },
                new() { Name = "Qırmızı", Key = "red", Hex = "#B3261E" },
                new() { Name = "Bordo", Key = "burgundy", Hex = "#6D1A2A" },
            };
            db.Colors.AddRange(colors);

            var materials = new List<Material>
            {
                new() { Name = "Təbii dəri", Description = "Yumşaq, nəfəs alan və uzunömürlü inək dərisi." },
                new() { Name = "Nubuk", Description = "Üzü cilalanmış, məxmər toxunuşlu dəri." },
                new() { Name = "Zamşa", Description = "Dərinin iç üzündən hazırlanan yumşaq material." },
                new() { Name = "Tekstil", Description = "Yüngül, nəfəs alan parça — idman modelləri üçün." },
                new() { Name = "Süni dəri", Description = "Asan təmizlənən, sərfəli alternativ." },
                new() { Name = "Lak dəri", Description = "Parlaq örtüklü dəri — klassik və gecə modelləri üçün.", IsActive = false },
            };
            db.Materials.AddRange(materials);

            var men = new Category { Name = "Kişi", FilterKey = "gender", FilterValue = "men", DisplayOrder = 1, Image = "category-men.jpg" };
            var women = new Category { Name = "Qadın", FilterKey = "gender", FilterValue = "women", DisplayOrder = 2, Image = "category-women.jpg" };
            var sport = new Category { Name = "İdman", FilterKey = "style", FilterValue = "sport", DisplayOrder = 3, Image = "category-sport.jpg" };
            var classic = new Category { Name = "Klassik", FilterKey = "style", FilterValue = "classic", DisplayOrder = 4, Image = "category-classic.jpg" };
            db.Categories.AddRange(men, women, sport, classic);
            await db.SaveChangesAsync();
        }

        private static async Task SeedCatalogAsync(AppDbContext db)
        {
            await SeedBaseCatalogAsync(db);
            var sizes = await db.Sizes.ToListAsync();
            var colors = await db.Colors.ToListAsync();
            var materials = await db.Materials.ToListAsync();
            var sport = await db.Categories.FirstAsync(c => c.FilterValue == "sport");
            var classic = await db.Categories.FirstAsync(c => c.FilterValue == "classic");

            var brands = new List<Brand>
            {
                new() { Name = "Valenti Milano", Origin = "IT" },
                new() { Name = "Casa Ribera", Origin = "ES" },
                new() { Name = "Lusitano", Origin = "PT" },
                new() { Name = "Bergmann", Origin = "DE" },
                new() { Name = "Maison Corvel", Origin = "FR" },
                new() { Name = "Nordvik", Origin = "DK" },
                new() { Name = "Alba Firenze", Origin = "IT" },
                new() { Name = "Porto Calçado", Origin = "PT" },
            };
            db.Brands.AddRange(brands);

            await db.SaveChangesAsync();

            Brand B(string name) => brands.First(b => b.Name == name);
            Material M(string name) => materials.First(m => m.Name == name);
            Color C(string key) => colors.First(c => c.Key == key);

            // name, brand, gender, style, price, oldPrice, main, hover, extra images, material, colors, sold-out sizes
            var data = new (string Name, string Brand, string Gender, string Style, decimal Price, decimal? Old, string Main, string Hover, string[] Extra, string Mat, string[] Colors, int[]? Out)[]
            {
                ("Qaçış krossovkası Valenti Milano Siena", "Valenti Milano", "men", "sport", 119, null, "men-sport-1.jpg", "men-sport-2.jpg", new[] { "men-sport-3.jpg" }, "Tekstil", new[] { "black", "white" }, new[] { 43, 44, 46 }),
                ("Qaçış krossovkası Casa Ribera Verona", "Casa Ribera", "women", "sport", 199, null, "women-sport-2.jpg", "women-sport-3.jpg", new[] { "women-sport-1.jpg" }, "Tekstil", new[] { "white", "grey" }, new[] { 38 }),
                ("Oksford Lusitano Ronda", "Lusitano", "men", "classic", 199, null, "men-classic-3.jpg", "men-classic-4.jpg", new[] { "men-classic-5.jpg" }, "Təbii dəri", new[] { "black", "brown" }, new[] { 39, 40, 41, 43, 45, 46 }),
                ("Klassik tufli Bergmann Lisboa", "Bergmann", "women", "classic", 179, 250, "women-classic-4.jpg", "women-classic-5.jpg", new[] { "women-classic-6.jpg", "women-classic-1.jpg" }, "Nubuk", new[] { "navy", "brown" }, new[] { 36, 39 }),
                ("Kort krossovkası Nordvik Bari", "Nordvik", "men", "sport", 159, null, "men-sport-6.jpg", "men-sport-1.jpg", Array.Empty<string>(), "Süni dəri", new[] { "white", "navy" }, null),
                ("Kort krossovkası Alba Firenze Cádiz", "Alba Firenze", "women", "sport", 179, null, "women-sport-1.jpg", "women-sport-2.jpg", Array.Empty<string>(), "Süni dəri", new[] { "white", "beige" }, new[] { 35, 36, 37, 38, 39, 40, 41 }),
                ("Derbi Porto Calçado Braga", "Porto Calçado", "men", "classic", 259, 320, "men-classic-2.jpg", "men-classic-3.jpg", new[] { "men-classic-1.jpg" }, "Təbii dəri", new[] { "brown", "burgundy" }, null),
                ("Lofer Valenti Milano Nantes", "Valenti Milano", "women", "classic", 259, null, "women-classic-3.jpg", "women-classic-4.jpg", Array.Empty<string>(), "Zamşa", new[] { "beige", "black" }, new[] { 35, 38 }),
                ("Qaçış krossovkası Nordvik Aarhus", "Nordvik", "men", "sport", 139, null, "men-sport-3.jpg", "men-sport-2.jpg", Array.Empty<string>(), "Tekstil", new[] { "grey", "black" }, new[] { 45 }),
                ("Gündəlik krossovka Casa Ribera Toledo", "Casa Ribera", "men", "sport", 129, 165, "men-sport-2.jpg", "men-sport-6.jpg", Array.Empty<string>(), "Tekstil", new[] { "white", "red" }, new[] { 40, 46 }),
                ("Oksford Maison Corvel Lyon", "Maison Corvel", "men", "classic", 289, null, "men-classic-1.jpg", "men-classic-2.jpg", Array.Empty<string>(), "Təbii dəri", new[] { "black" }, null),
                ("Lofer Alba Firenze Pisa", "Alba Firenze", "men", "classic", 219, null, "men-classic-5.jpg", "men-classic-6.jpg", Array.Empty<string>(), "Zamşa", new[] { "brown", "navy" }, new[] { 39 }),
                ("Derbi Bergmann Hamburg", "Bergmann", "men", "classic", 239, 299, "men-classic-6.jpg", "men-classic-1.jpg", Array.Empty<string>(), "Təbii dəri", new[] { "black", "burgundy" }, new[] { 44, 45 }),
                ("Monk Lusitano Évora", "Lusitano", "men", "classic", 269, null, "men-classic-4.jpg", "men-classic-5.jpg", Array.Empty<string>(), "Təbii dəri", new[] { "brown" }, null),
                ("Kort krossovkası Porto Calçado Faro", "Porto Calçado", "men", "sport", 149, null, "men-sport-1.jpg", "men-sport-3.jpg", Array.Empty<string>(), "Süni dəri", new[] { "white" }, new[] { 41 }),
                ("Qaçış krossovkası Bergmann Köln", "Bergmann", "women", "sport", 169, null, "women-sport-3.jpg", "women-sport-1.jpg", Array.Empty<string>(), "Tekstil", new[] { "grey", "white" }, null),
                ("Gündəlik krossovka Nordvik Odense", "Nordvik", "women", "sport", 139, 175, "women-sport-2.jpg", "women-sport-1.jpg", Array.Empty<string>(), "Tekstil", new[] { "beige", "white" }, new[] { 35 }),
                ("Balerina Maison Corvel Nice", "Maison Corvel", "women", "classic", 189, null, "women-classic-1.jpg", "women-classic-3.jpg", Array.Empty<string>(), "Təbii dəri", new[] { "black", "red" }, new[] { 41 }),
                ("Yarımbot Casa Ribera Sevilla", "Casa Ribera", "women", "classic", 249, null, "women-classic-5.jpg", "women-classic-6.jpg", Array.Empty<string>(), "Zamşa", new[] { "brown", "black" }, null),
                ("Klassik tufli Alba Firenze Lucca", "Alba Firenze", "women", "classic", 229, 289, "women-classic-6.jpg", "women-classic-4.jpg", Array.Empty<string>(), "Təbii dəri", new[] { "burgundy", "black" }, new[] { 37 }),
                ("Lofer Lusitano Coimbra", "Lusitano", "women", "classic", 199, null, "women-classic-3.jpg", "women-classic-5.jpg", Array.Empty<string>(), "Nubuk", new[] { "navy" }, null),
                ("Kort krossovkası Valenti Milano Como", "Valenti Milano", "women", "sport", 159, null, "women-sport-1.jpg", "women-sport-3.jpg", Array.Empty<string>(), "Süni dəri", new[] { "white", "red" }, new[] { 36, 40 }),
                ("Derbi Valenti Milano Torino", "Valenti Milano", "men", "classic", 279, null, "men-classic-2.jpg", "men-classic-4.jpg", Array.Empty<string>(), "Təbii dəri", new[] { "brown", "black" }, null),
                ("Qaçış krossovkası Alba Firenze Rimini", "Alba Firenze", "men", "sport", 129, null, "men-sport-6.jpg", "men-sport-3.jpg", Array.Empty<string>(), "Tekstil", new[] { "black", "grey" }, new[] { 42, 43 }),
            };

            // Ölkələr AddCountries migration-ı ilə yaradılır (admin → Ölkələr bölməsindən idarə olunur)
            var countryNames = await db.Countries.ToDictionaryAsync(c => c.Code, c => c.Name);

            for (int i = 0; i < data.Length; i++)
            {
                var d = data[i];
                int number = i + 1;
                var brand = B(d.Brand);
                var range = d.Gender == "men" ? Enumerable.Range(39, 8) : Enumerable.Range(35, 7);
                var product = new Product
                {
                    Name = d.Name,
                    Description = $"{countryNames.GetValueOrDefault(brand.Origin, brand.Origin)} emalatxanasında əl ilə hazırlanmış model. Material: {M(d.Mat).Name.ToLowerInvariant()}. Yüngül, rahat və uzunömürlü — hər addımda premium hiss.",
                    Sku = $"ZP-{number:0000}",
                    Slug = $"{Ui.Slugify(d.Name)}-{number}",
                    Gender = d.Gender,
                    Origin = brand.Origin,
                    Price = d.Price,
                    OldPrice = d.Old,
                    MainImage = d.Main,
                    HoverImage = d.Hover,
                    IsActive = true,
                    IsFeatured = number <= 8,
                    ViewCount = (number * 37) % 100,
                    CreatedAt = DateTime.Now.AddDays(-number),
                    Brand = brand,
                    Category = d.Style == "sport" ? sport : classic,
                    Material = M(d.Mat),
                    Images = d.Extra.Select(img => new ProductImage { Image = img }).ToList(),
                    ProductColors = d.Colors.Select(k => new ProductColor { Color = C(k) }).ToList(),
                    ProductSizes = range.Select(eu => new ProductSize
                    {
                        Size = sizes.First(s => s.Eu == eu),
                        InStock = d.Out == null || !d.Out.Contains(eu)
                    }).ToList(),
                };
                db.Products.Add(product);
            }
            await db.SaveChangesAsync();
        }

        private static async Task SeedContentAsync(AppDbContext db)
        {
            db.Slides.AddRange(
                new Slide { Eyebrow = "2026-cı ildən · 100% Avropa istehsalı", Title = "Cada paso, una historia.", TitleLang = "es", Text = "Avropanın ən yaxşı emalatxanalarından gələn idman və klassik ayaqqabılar. Hər cüt — öz hekayəsi olan bir addım.", Button1Text = "İndi al", Button1Url = "/shop", Button2Text = "Kolleksiyaya bax", Button2Url = "/shop?sort=popular", Image = "slide-1.jpg", DisplayOrder = 1 },
                new Slide { Eyebrow = "Kişi · Klassik", Title = "Əl işi dəri klassika", Text = "İtaliya və Portuqaliya emalatxanalarından oksford, derbi və loferlər — toydan ofisə qədər hər gün üçün.", Button1Text = "Kişi modelləri", Button1Url = "/shop?gender=men&style=classic", Button2Text = "Kolleksiyaya bax", Button2Url = "/shop?sort=popular", Image = "slide-2.jpg", DisplayOrder = 2 },
                new Slide { Eyebrow = "Qadın · Klassik", Title = "Zərif addımlar, rahat gün", Text = "Tufli, balerina və yarımbotlar: yumşaq dəri, düşünülmüş daban hündürlüyü və gün boyu rahatlıq.", Button1Text = "Qadın modelləri", Button1Url = "/shop?gender=women&style=classic", Button2Text = "Kolleksiyaya bax", Button2Url = "/shop?sort=popular", Image = "slide-3.jpg", DisplayOrder = 3 },
                new Slide { Eyebrow = "Yeni il 2027", Title = "Yeni ildə endirimlər", Text = "Seçilmiş modellərdə xüsusi qiymətlər. Ölçünüz bitməmiş seçiminizi edin.", Button1Text = "Endirimlərə bax", Button1Url = "/shop?sale=1", Button2Text = "İdman modelləri", Button2Url = "/shop?style=sport", Image = "slide-4.jpg", DisplayOrder = 4 }
            );

            db.Blogs.AddRange(
                new Blog
                {
                    Title = "Klassik dəri ayaqqabıya necə qulluq etməli",
                    Excerpt = "Düzgün qulluq Avropa dərisinin ömrünü illərlə uzadır. Beş sadə vərdiş.",
                    Content = "Hər geyimdən sonra ayaqqabının içinə taxta qəlib qoyun — o, nəmi çəkir və formanı qoruyur.\nDərini ayda bir dəfə yumşaq kremlə qidalandırın, sonra at tükü fırçası ilə parlaq edin.\nEyni cütü ardıcıl iki gün geyinməyin: dəriyə 24 saat istirahət lazımdır.\nYaş ayaqqabını batareyanın yanında qurutmayın: içinə kağız qoyun və otaq temperaturunda saxlayın.\nGeyinəndə çəkəcəkdən istifadə edin, bağcığı isə hər dəfə açın — daban hissəsi formasını itirməz.",
                    PublishedAt = new DateTime(2026, 11, 10), Image = "blog-1.jpg"
                },
                new Blog
                {
                    Title = "İdman ayaqqabısı seçərkən 5 əsas qayda",
                    Excerpt = "Qaçış, məşq və gündəlik geyim üçün fərqli dəstək lazımdır. Düzgün seçim belə edilir.",
                    Content = "Əvvəlcə ayaqqabını nə üçün aldığınızı müəyyən edin: qaçış, zal məşqi və gündəlik geyim fərqli dəstək tələb edir.\nAyaqqabını axşam ölçün — gün ərzində ayaq bir qədər böyüyür.\nBarmaqların ucunda təxminən bir barmaq eni boşluq qalmalıdır.\nDaban hissəsi ayağı möhkəm tutmalı, yeriyəndə sürüşməməlidir.\nNəfəs alan tekstil üst hissə yayda, dəri və ya süni dəri isə soyuq havada daha rahatdır.",
                    PublishedAt = new DateTime(2026, 10, 22), Image = "blog-2.jpg"
                },
                new Blog
                {
                    Title = "Avropa istehsalı niyə fərqlidir?",
                    Excerpt = "Material seçimindən tikiş texnikasına qədər — keyfiyyətin arxasındakı detallar.",
                    Content = "Avropa emalatxanaları dərini sertifikatlı aşılama zavodlarından alır və hər partiyanı əl ilə yoxlayır.\nGoodyear və Blake kimi tikiş üsulları altlığın dəyişdirilməsinə imkan verir — ayaqqabı illərlə xidmət edir.\nQəliblər onilliklər ərzində təkmilləşdirilib, ona görə də forma ayağa daha yaxşı oturur.\nNəticədə qiymət bir az yüksək olsa da, bir cüt bir neçə ucuz cütün yerini verir.",
                    PublishedAt = new DateTime(2026, 9, 30), Image = "blog-3.jpg"
                },
                new Blog
                {
                    Title = "Süet ayaqqabını necə təmizləməli",
                    Excerpt = "Quru fırça, silgi və bir az səbir: süetin rəngini və toxumasını belə qoruyun.",
                    Content = "Süeti heç vaxt su ilə yumayın: ləkəni əvvəlcə quru fırça ilə bir istiqamətdə təmizləyin.\nİnadkar ləkələr üçün xüsusi süet silgisindən istifadə edin.\nTəmizlikdən sonra suyadavamlı sprey çəkin və 24 saat qurumağa qoyun.\nSaxlayarkən ayaqqabını parça torbaya qoyun ki, toz yığılmasın.",
                    PublishedAt = new DateTime(2026, 9, 12), Image = "blog-4.jpg"
                },
                new Blog
                {
                    Title = "Oksford, yoxsa derbi: fərq nədir?",
                    Excerpt = "İki klassik model arasındakı əsas fərq bağcıq hissəsindədir. Hansını harada geyinməli?",
                    Content = "Oksfordda bağcıq hissəsi qapalıdır: yan panellər üst hissənin altına tikilir. Görünüş daha sadə və rəsmidir.\nDerbidə bağcıq panelləri üstə tikilir və açıq qalır — ayaq daha rahat yerləşir.\nToy, rəsmi görüş və klassik kostyum üçün qara oksford seçin.\nOfis, cins və gündəlik geyim üçün derbi daha çevikdir.",
                    PublishedAt = new DateTime(2026, 8, 25), Image = "blog-5.jpg"
                }
            );

            db.Faqs.AddRange(
                new Faq { Question = "Məhsullar orijinaldırmı?", Answer = "Bəli. Bütün məhsullar Avropada (İtaliya, İspaniya, Portuqaliya, Almaniya, Fransa, Danimarka) istehsal olunur.", Slug = "orijinal", DisplayOrder = 1 },
                new Faq { Question = "Necə sifariş verə bilərəm?", Answer = "Məhsul səhifəsində rəng və ölçünü seçin, “WhatsApp ilə sifariş et” düyməsinə toxunun. Hazır mesaj açılacaq — göndərin, operatorumuz sifarişi sizinlə təsdiqləsin.", Slug = "sifaris", DisplayOrder = 2 },
                new Faq { Question = "Çatdırılma neçəyədir?", Answer = "Metro ərazilərinə çatdırılma pulsuzdur. 50 km-ə qədər məsafəyə 5–10 ₼, 50 km-dən uzaq ərazilərə (ölkə daxili) 20–50 ₼.", Slug = "catdirilma", DisplayOrder = 3 },
                new Faq { Question = "Necə ödəyə bilərəm?", Answer = "Saytda onlayn ödəniş yoxdur. Məbləği məhsulu təhvil alarkən qapıda nağd ödəyirsiniz.", Slug = "odenis", DisplayOrder = 4 },
                new Faq { Question = "Qaytarma mümkündürmü?", Answer = "Əgər məhsulun keyfiyyətsizliyinə qənaət gətirilərsə, 3 iş günü ərzində qaytarılma qəbul olunur. Məhsul orijinal qutusunda və geyilmə izi olmadan təqdim edilməlidir. Təsdiqdən sonra məbləğ nağd qaytarılır.", Slug = "qaytarma", DisplayOrder = 5 },
                new Faq { Question = "Məhsulu necə qaytara bilərəm?", Answer = "055 442 32 93 nömrəsinə zəng edin və ya WhatsApp-a yazın. Operatorumuz qaytarmanı sizinlə razılaşdıracaq.", Slug = "qaytarma-qaydasi", DisplayOrder = 6 },
                new Faq { Question = "Ölçümü necə seçim?", Answer = "Ölçülər Avropa (EU) standartındadır. Adətən geyindiyiniz EU ölçünü seçin. İki ölçü arasındasınızsa, böyüyünü seçin. Əmin deyilsinizsə, WhatsApp-a yazın, operatorumuz kömək edəcək.", Slug = "olcu", DisplayOrder = 7 }
            );

            db.Values.AddRange(
                new CompanyValue { Title = "Yalnız Avropa istehsalı", DisplayOrder = 1 },
                new CompanyValue { Title = "Şəffaf qiymət və çatdırılma", DisplayOrder = 2 },
                new CompanyValue { Title = "Gecə-gündüz insan dəstəyi", DisplayOrder = 3 }
            );

            await db.SaveChangesAsync();
        }
    }
}
