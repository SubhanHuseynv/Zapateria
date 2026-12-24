# Zapatería — ASP.NET Core MVC

`zapateria_themeplate` statik şablonunun MVC versiyası: ASP.NET Core 10, EF Core 10, PostgreSQL, Identity.
Struktur `miniProject MVC` layihəsindəki kimidir: `DAL/AppDbContext`, `Models/Base/BaseEntity`, `Services/LayoutService`,
`Utilities/Extensions/FileHelpers`, `ViewModels`, `Areas/Admin`.

## İşə salmaq

1. `appsettings.Local.example.json` faylını `appsettings.Local.json` adı ilə kopyalayın və PostgreSQL parolunu,
   ilk admin parolunu yazın (lokal PostgreSQL 18 bu kompüterdə **5433** portundadır).
   `appsettings.Local.json` `.gitignore`-dadır — parollar heç vaxt git-ə düşmür.
2. `dotnet run` → http://localhost:5080

İlk açılışda migration-lar avtomatik tətbiq olunur və `Admin` rolu ilə admin istifadəçisi yaradılır.

**Nümunə məlumat:** `SeedDemoData` açarı yalnız `appsettings.Development.json`-da `true`-dur — boş bazada şablondakı
24 məhsul, brendlər, slaydlar, bloq və s. yaradılır. Canlı serverdə (`appsettings.json`, `false`) yalnız ölçülər,
rənglər, materiallar və 4 kateqoriya yaradılır; məhsulları mağaza sahibi özü əlavə edir.

Admin panel: `/admin` (giriş: `/admin/account/login`, e-poçt `admin@zapateriaonline.az`). Girişdən sonra
"Parolu dəyiş" ilə parolu dəyişin və "İkiaddımlı giriş"i aktiv edin.

## Sifarişlər

- Səbət `cart` cookie-sindədir (HttpOnly, yalnız məhsul/ölçü/rəng/say); qiymət və stok hər dəfə bazadan yoxlanılır.
- `/cart` → `/checkout` (ad, telefon, ünvan, qeyd) → `/checkout/success`. Ödəniş çatdırılma zamanı.
- Checkout bir IP-dən 10 dəqiqədə ən çox 5 sorğu qəbul edir (spam qorunması).
- Admin: **Sifarişlər** bölməsi — axtarış, status filtri, status dəyişmə (Yeni → Təsdiqləndi → Göndərildi →
  Çatdırıldı / Ləğv edildi), daxili qeyd, müştəriyə WhatsApp linki. Yalnız ləğv edilmiş sifariş silinə bilər.
- Çatdırılma haqqı və checkout qeydi: Admin → Parametrlər → "Sifariş və çatdırılma".

## Müraciətlər (əlaqə forması)

- `/contact` səhifəsində forma: ad, telefon, e-poçt (istəyə görə), mesaj. Bir IP-dən 10 dəqiqədə ən çox 3 müraciət;
  gizli "honeypot" sahəsi botların mesajını səssizcə atır.
- Admin: **Müraciətlər** bölməsi — oxunmamış sayı menyuda görünür, açanda oxunmuş olur; WhatsApp/telefon linki, silmə.

## Kateqoriyalar və mətnlər

- Menyu və footer-dəki kateqoriyalar bazadan gəlir (Admin → Kateqoriyalar: ad, sıra, aktiv/deaktiv).
- Stil kateqoriyası (İdman, Klassik, ...) əlavə edilə bilər; filtr ünvanı addan yaranır (`Çəkmə` → `?style=cekme`).
  Məhsulu olmayan stil kateqoriyası silinə bilər. Kişi/Qadın (cins) kateqoriyaları silinmir.
- Ana səhifənin "Niyə biz" bəndləri, məhsul səhifəsindəki üstünlüklər, Gizlilik və Şərtlər mətnləri:
  Admin → Parametrlər.

## Şəkil yükləmə

Yalnız JPG, PNG, WEBP, GIF qəbul olunur. Format faylın məzmununa (ilk baytlara) görə yoxlanılır, fayl adı və
brauzerin göndərdiyi tip kifayət deyil; SVG/HTML qəbul olunmur. Fayl diskə məzmuna uyğun uzantı ilə yazılır.

## SEO

- Məhsul ünvanı: `/shop/{slug}`. Köhnə `/shop/details/{id}` linkləri 301 ilə yeni ünvana yönlənir.
- `/sitemap.xml` (səhifələr, aktiv məhsullar, dərc olunmuş bloqlar) və `/robots.txt` avtomatik yaranır.
- Hər səhifədə canonical link (utm_*, fbclid, gclid atılır); səbət, checkout, istək siyahısı və xəta səhifələri `noindex`.
- Məhsul səhifəsində Open Graph şəkli məhsulun öz şəklidir və Google üçün `Product` JSON-LD var.

## Serverdə (canlı)

Mühit dəyişənləri: `ConnectionStrings__Default`, `AdminSeed__Email`, `AdminSeed__Password`.

- `ASPNETCORE_ENVIRONMENT=Production`: HSTS və HTTPS yönləndirməsi aktivdir (`Hosting:HttpsRedirect`).
- Nginx/IIS/Cloudflare arxasındadırsa: `Hosting__BehindProxy=true` — əsl IP (rate limit üçün) və https
  `X-Forwarded-*` başlıqlarından oxunur. Birbaşa açıq serverdə bunu `false` saxlayın.
- Giriş cookie-lərini şifrələyən açarlar bazada (`DataProtectionKeys` cədvəli) saxlanılır, restart/deploy-dan sonra
  admin sistemdən çıxmır.
- Yüklənən şəkillər `wwwroot/assets/images/...` qovluqlarındadır: deploy zamanı bu qovluqları silməyin, yedəkləyin.

## Təhlükəsizlik

- **Domenlər:** `AllowedHosts` yalnız `zapateriaonline.az` və `www` ünvanını qəbul edir. Başqa domen üçün
  `AllowedHosts` mühit dəyişəni verin (`;` ilə ayrılır), yoxsa sayt 400 qaytarır. Render ünvanı avtomatik əlavə olunur.
- **Giriş:** parol ən azı 12 simvol; 5 səhv cəhddən sonra hesab 15 dəqiqə bağlanır; bir IP-dən 5 dəqiqədə ən çox 10 cəhd;
  sessiya 8 saat fəaliyyətsizlikdən sonra bitir; ikiaddımlı giriş (TOTP) və 10 ehtiyat kodu var.
- **2FA telefonu və ehtiyat kodları itibsə** (bazada): `UPDATE "AspNetUsers" SET "TwoFactorEnabled" = false WHERE "Email" = '...';`
- **WhatsApp və telefon nömrəsi** yalnız cari parol yenidən yazılanda dəyişir.
- **Jurnal:** girişlər və admindəki dəyişikliklər log-da `AUDIT` sözü ilə yazılır. Log-ların serverdə saxlanmasını təmin edin.
- **CSP:** skriptlər yalnız `/assets/js`-dən işləyir. Səhifəyə inline `<script>`, `onclick` və ya kənar skript
  (Google Analytics, Facebook Pixel) əlavə etsəniz, `Program.cs`-dəki `csp` sətrini də dəyişmək lazımdır.
- **Proksi:** birdən çox proksi varsa (məs. Cloudflare + Nginx) `Hosting__ForwardLimit=2`.
- **Yedəkləmə:** hər gün `pg_dump -Fc zapateria > zapateria_$(date +%F).dump` və `wwwroot/assets/images` qovluğu; nüsxə başqa yerdə saxlanılmalıdır.
- **Zəif paketlər:** `dotnet list package --vulnerable --include-transitive`.

## Sürət və dayanıqlıq

- **Yaddaşda saxlanan məlumat** (`CatalogCache`): parametrlər, menyu, ana səhifə, kataloq və məhsul səhifələri. Admin paneldə
  dəyişiklik edəndə dərhal, birbaşa bazada dəyişəndə ən geci 1 dəqiqəyə yenilənir. Səbət və sifariş həmişə bazadan yoxlanılır.
- **Baza kəsintisi:** sorğu 3 dəfə təkrarlanır; açılışda baza hazır deyilsə sayt 2 dəqiqəyə qədər gözləyir.
- **`/health`:** 200 = sayt və baza işləyir, 503 = baza cavab vermir. Hostinqin "health check" və ya UptimeRobot kimi
  monitorinqin yoxladığı ünvan kimi göstərin.
- **Baxış sayları** 30 saniyədən bir yazılır. Eyni sifariş formasının iki dəfə göndərilməsi bir sifariş yaradır.
- **Şəkillər** admin paneldə seçiləndə brauzerdə ən çox 1600 px WebP-ə çevrilir.
- **Bir server nüsxəsi:** yaddaş, sorğu hədləri və şəkillər bir prosesə aiddir. Saytı bir neçə nüsxədə işlətməzdən əvvəl
  bunları ortaq yerə (Redis, fayl anbarı) keçirmək lazımdır. IIS-də "Maximum Worker Processes" 1 olmalıdır.
- **Diskin qalıcı olması:** Render kimi hostinqlərdə `wwwroot/assets/images` üçün "persistent disk" qoşun, yoxsa yüklənən
  şəkillər hər deploy-da silinir.
- **Saat:** Linux-da avtomatik Bakı vaxtıdır (`TZ` ilə dəyişir); Windows serverdə saat qurşağını özünüz seçin.

## Səhifələr

| Şablon | MVC ünvanı | Controller |
|---|---|---|
| index.html | `/` | Home/Index |
| shop.html | `/shop?gender=&style=&size=&color=&min=&max=&sale=1&sort=&q=&page=` | Shop/Index |
| product-details.html?id= | `/shop/{slug}?size=` (köhnə `/shop/details/{id}` → 301) | Shop/Item |
| wishlist.html | `/wishlist` (cookie `wishlist`) | Shop/Wishlist |
| blog.html, blog-details.html | `/blog`, `/blog/details/{id}` | Blog |
| about, contact, faq, privacy, terms | `/about`, `/contact`, `/faq`, `/privacy`, `/terms` | Home |
| 404.html | istənilən tapılmayan ünvan | Home/Error |
| admin/*.html | `/admin/{order,message,product,category,brand,color,size,material,slide,blog,faq,value,setting}` | Areas/Admin |

## Qərarlar (BACKEND.md-dəki açıq suallar)

- **Populyar** sıralaması məhsul səhifəsinin baxış sayına (`Product.ViewCount`) görədir.
- **Gələcək tarixli bloq** yazısı dərc tarixi gələndə (həmin gün) görünür.
- **Materiallar** artıq bazadadır; `materials-store.js` və `admin-materials.js` silinib. İstifadə olunan material silinmir, deaktiv edilir.
- **FAQ** `catdirilma` və `qaytarma` slug-ları məhsul səhifəsindən link aldığı üçün dəyişdirilmir və silinmir.
- Məhsulda yeni "Əlavə şəkillər" seçmək köhnə əlavə şəkilləri əvəz edir (önizləmə də belə işləyir).
- Brendi məhsulu varsa silmək olmur (deaktiv edin). Rəng və ölçü silinəndə məhsullardan da çıxır.
- Bütün POST formaları antiforgery token ilə yoxlanılır; yüklənən şəkillərin tipi və ölçüsü (2 MB, slayd 4 MB) serverdə yoxlanılır.

## Migration

```
dotnet ef migrations add <Ad> -o DAL/Migrations
```
