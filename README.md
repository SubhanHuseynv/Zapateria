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

## Serverdə (canlı)

Mühit dəyişənləri: `ConnectionStrings__Default`, `AdminSeed__Email`, `AdminSeed__Password`.

## Səhifələr

| Şablon | MVC ünvanı | Controller |
|---|---|---|
| index.html | `/` | Home/Index |
| shop.html | `/shop?gender=&style=&size=&color=&min=&max=&sale=1&sort=&q=&page=` | Shop/Index |
| product-details.html?id= | `/shop/details/{id}?size=` | Shop/Details |
| wishlist.html | `/wishlist` (cookie `wishlist`) | Shop/Wishlist |
| blog.html, blog-details.html | `/blog`, `/blog/details/{id}` | Blog |
| about, contact, faq, privacy, terms | `/about`, `/contact`, `/faq`, `/privacy`, `/terms` | Home |
| 404.html | istənilən tapılmayan ünvan | Home/Error |
| admin/*.html | `/admin/{product,category,brand,color,size,material,slide,blog,faq,value,setting}` | Areas/Admin |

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
