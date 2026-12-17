# Zapatería — ASP.NET Core MVC

`zapateria_themeplate` statik şablonunun MVC versiyası: ASP.NET Core 8, EF Core 8, PostgreSQL, Identity.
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
"Parolu dəyiş" ilə parolu dəyişin.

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
