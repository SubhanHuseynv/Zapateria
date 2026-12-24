using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zapateria.Areas.Admin.ViewModels;
using Zapateria.DAL;
using Zapateria.Models;
using Zapateria.Utilities.Extensions;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    public class ProductController : AdminBaseController
    {
        private const int PageSize = 20;
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private string[] ImageRoot => new[] { _env.WebRootPath, "assets", "images", "products" };

        public ProductController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET q, filter (out, sale, inactive), page
        public async Task<IActionResult> Index(string? q, string? filter, int page = 1)
        {
            IQueryable<Product> query = _context.Products;
            if (!string.IsNullOrWhiteSpace(q))
            {
                string pattern = Ui.LikePattern(q);
                query = query.Where(p => EF.Functions.ILike(p.Name, pattern, "\\") || EF.Functions.ILike(p.Sku, pattern, "\\") || EF.Functions.ILike(p.Brand.Name, pattern, "\\"));
            }
            query = filter switch
            {
                "out" => query.Where(p => !p.ProductSizes.Any(ps => ps.InStock)),
                "sale" => query.Where(p => p.OldPrice != null && p.OldPrice > p.Price),
                "inactive" => query.Where(p => !p.IsActive),
                _ => query
            };

            int total = await query.CountAsync();
            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            ProductListVM vm = new()
            {
                Q = q,
                Filter = filter,
                Total = total,
                Page = page,
                TotalPages = totalPages,
                Products = await query.OrderByDescending(p => p.Id)
                    .Skip((page - 1) * PageSize).Take(PageSize)
                    .Select(p => new ProductRowVM
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Sku = p.Sku,
                        BrandName = p.Brand.Name,
                        MainImage = p.MainImage,
                        Gender = p.Gender,
                        CategoryName = p.Category.Name,
                        Price = p.Price,
                        OldPrice = p.OldPrice,
                        IsActive = p.IsActive,
                        IsFeatured = p.IsFeatured,
                        AnyInStock = p.ProductSizes.Any(ps => ps.InStock),
                        OutSizes = p.ProductSizes.Where(ps => !ps.InStock).OrderBy(ps => ps.Size.Eu).Select(ps => ps.Size.Eu).ToList()
                    }).ToListAsync()
            };
            return View(vm);
        }

        public async Task<IActionResult> Create()
        {
            var vm = new ProductFormVM { IsActive = true };
            await FillLookupsAsync(vm, null);
            return View("Form", vm);
        }

        [HttpPost]
        public async Task<IActionResult> Create(ProductFormVM vm)
        {
            if (vm.MainImage is null) ModelState.AddModelError(nameof(vm.MainImage), "Əsas şəkil mütləqdir");
            await ValidateAsync(vm, null);
            if (!ModelState.IsValid)
            {
                await FillLookupsAsync(vm, null);
                return View("Form", vm);
            }

            Product product = new()
            {
                MainImage = await vm.MainImage!.CreateFileAsync(ImageRoot),
            };
            await MapAsync(vm, product);
            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            if (product.Slug.StartsWith("tmp-"))
            {
                product.Slug = $"{Ui.Slugify(product.Name)}-{product.Id}";
                await _context.SaveChangesAsync();
            }

            Success($"“{product.Name}” əlavə olundu.");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id is null or < 1) return BadRequest();
            var product = await LoadAsync(id.Value);
            if (product is null) return NotFound();

            ProductFormVM vm = new()
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                MaterialId = product.MaterialId,
                Sku = product.Sku,
                Slug = product.Slug,
                BrandId = product.BrandId,
                Gender = product.Gender,
                CategoryId = product.CategoryId,
                Origin = product.Origin,
                Price = product.Price,
                OldPrice = product.OldPrice,
                ColorIds = product.ProductColors.Select(pc => pc.ColorId).ToList(),
                IsActive = product.IsActive,
                IsFeatured = product.IsFeatured,
            };
            await FillLookupsAsync(vm, product);
            return View("Form", vm);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(ProductFormVM vm)
        {
            var product = await LoadAsync(vm.Id);
            if (product is null) return NotFound();

            await ValidateAsync(vm, product);
            if (!ModelState.IsValid)
            {
                await FillLookupsAsync(vm, product);
                return View("Form", vm);
            }

            // Köhnə fayllar yalnız baza yadda saxlanandan sonra silinir
            var replaced = new List<string?>();
            if (vm.MainImage != null)
            {
                replaced.Add(product.MainImage);
                product.MainImage = await vm.MainImage.CreateFileAsync(ImageRoot);
            }
            if (vm.HoverImage != null)
            {
                replaced.Add(product.HoverImage);
                product.HoverImage = await vm.HoverImage.CreateFileAsync(ImageRoot);
            }
            // Yeni əlavə şəkillər seçilibsə köhnələri əvəz edir (önizləmə də belə işləyir)
            if (vm.Images is { Count: > 0 })
            {
                replaced.AddRange(product.Images.Select(i => i.Image));
                _context.ProductImages.RemoveRange(product.Images);
                product.Images.Clear();
            }

            await MapAsync(vm, product);
            await _context.SaveChangesAsync();
            await DeleteUnusedImagesAsync(replaced);

            Success("Dəyişikliklər yadda saxlanıldı.");
            return RedirectToAction(nameof(Edit), new { id = product.Id });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
            if (product is null) return NotFound();

            var files = new List<string?> { product.MainImage, product.HoverImage };
            files.AddRange(product.Images.Select(i => i.Image));

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            await DeleteUnusedImagesAsync(files);

            Success($"“{product.Name}” silindi.");
            return RedirectToAction(nameof(Index));
        }

        // Eyni şəkil faylı bir neçə məhsulda istifadə oluna bilər:
        // fayl yalnız heç bir məhsul ona istinad etmirsə diskdən silinir.
        private async Task DeleteUnusedImagesAsync(IEnumerable<string?> fileNames)
        {
            foreach (var name in fileNames.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct())
            {
                bool used = await _context.Products.AnyAsync(p => p.MainImage == name || p.HoverImage == name)
                         || await _context.ProductImages.AnyAsync(i => i.Image == name);
                if (!used) name.DeleteFile(ImageRoot);
            }
        }

        private Task<Product?> LoadAsync(int id) => _context.Products
            .Include(p => p.Images)
            .Include(p => p.ProductSizes)
            .Include(p => p.ProductColors)
            .FirstOrDefaultAsync(p => p.Id == id);

        private async Task ValidateAsync(ProductFormVM vm, Product? existing)
        {
            int id = existing?.Id ?? 0;
            if (vm.OldPrice.HasValue && vm.Price.HasValue && vm.OldPrice <= vm.Price)
                ModelState.AddModelError(nameof(vm.OldPrice), "Köhnə qiymət yeni qiymətdən böyük olmalıdır");
            if (!vm.Sizes.Any(s => s.IsSelected))
                ModelState.AddModelError("", "Ən azı bir ölçü seçin — ölçüsüz məhsul saytda “Bitib” görünür və sifariş verilə bilmir.");
            if (!Ui.Genders.ContainsKey(vm.Gender ?? ""))
                ModelState.AddModelError(nameof(vm.Gender), "Cins düzgün deyil");
            string? currentOrigin = existing?.Origin;
            if (!await _context.Countries.AnyAsync(c => c.Code == vm.Origin && (c.IsActive || c.Code == currentOrigin)))
                ModelState.AddModelError(nameof(vm.Origin), "Ölkə düzgün deyil");
            if (vm.BrandId.HasValue && !await _context.Brands.AnyAsync(b => b.Id == vm.BrandId))
                ModelState.AddModelError(nameof(vm.BrandId), "Belə brend yoxdur");
            if (vm.CategoryId.HasValue && !await _context.Categories.AnyAsync(c => c.Id == vm.CategoryId && c.FilterKey == "style"))
                ModelState.AddModelError(nameof(vm.CategoryId), "Belə kateqoriya yoxdur");
            // Deaktiv material yalnız artıq seçilibsə qala bilər
            int? currentMaterial = existing?.MaterialId;
            if (vm.MaterialId.HasValue && !await _context.Materials.AnyAsync(m => m.Id == vm.MaterialId && (m.IsActive || m.Id == currentMaterial)))
                ModelState.AddModelError(nameof(vm.MaterialId), "Bu material seçilə bilməz");

            if (!string.IsNullOrWhiteSpace(vm.Sku) && await _context.Products.AnyAsync(p => p.Sku == vm.Sku.Trim() && p.Id != id))
                ModelState.AddModelError(nameof(vm.Sku), "Bu SKU artıq istifadə olunur");
            if (!string.IsNullOrWhiteSpace(vm.Slug) && await _context.Products.AnyAsync(p => p.Slug == vm.Slug.Trim() && p.Id != id))
                ModelState.AddModelError(nameof(vm.Slug), "Bu slug artıq istifadə olunur");
            // Bu sözlər /shop/... altında sistem səhifələridir, məhsul ünvanı ola bilməz
            if (vm.Slug?.Trim() is "index" or "details" or "item" or "wishlist")
                ModelState.AddModelError(nameof(vm.Slug), "Bu slug sistem tərəfindən istifadə olunur");

            foreach (var (file, key) in new[] { (vm.MainImage, nameof(vm.MainImage)), (vm.HoverImage, nameof(vm.HoverImage)) })
            {
                string? error = file?.ValidateImage();
                if (error != null) ModelState.AddModelError(key, error);
            }
            foreach (var file in vm.Images ?? new())
            {
                string? error = file.ValidateImage();
                if (error != null) { ModelState.AddModelError(nameof(vm.Images), $"{file.FileName}: {error}"); break; }
            }
        }

        private async Task MapAsync(ProductFormVM vm, Product product)
        {
            product.Name = vm.Name.Trim();
            product.Description = vm.Description.Trim();
            product.MaterialId = vm.MaterialId;
            product.Sku = vm.Sku.Trim();
            product.Slug = string.IsNullOrWhiteSpace(vm.Slug)
                ? (product.Id == 0 ? "tmp-" + Guid.NewGuid().ToString("N") : $"{Ui.Slugify(vm.Name)}-{product.Id}")
                : vm.Slug.Trim();
            product.BrandId = vm.BrandId!.Value;
            product.Gender = vm.Gender;
            product.CategoryId = vm.CategoryId!.Value;
            product.Origin = vm.Origin;
            product.Price = vm.Price!.Value;
            product.OldPrice = vm.OldPrice;
            product.IsActive = vm.IsActive;
            product.IsFeatured = vm.IsFeatured;

            if (vm.HoverImage != null && product.Id == 0)
                product.HoverImage = await vm.HoverImage.CreateFileAsync(ImageRoot);
            foreach (var file in vm.Images ?? new())
                product.Images.Add(new ProductImage { Image = await file.CreateFileAsync(ImageRoot) });

            var validColorIds = await _context.Colors.Where(c => vm.ColorIds.Contains(c.Id)).Select(c => c.Id).ToListAsync();
            product.ProductColors.RemoveAll(pc => !validColorIds.Contains(pc.ColorId));
            foreach (int colorId in validColorIds.Where(cid => !product.ProductColors.Any(pc => pc.ColorId == cid)))
                product.ProductColors.Add(new ProductColor { ColorId = colorId });

            var validSizeIds = await _context.Sizes.Select(s => s.Id).ToListAsync();
            var selected = vm.Sizes.DistinctBy(s => s.SizeId).Where(s => s.IsSelected && validSizeIds.Contains(s.SizeId)).ToList();
            product.ProductSizes.RemoveAll(ps => !selected.Any(s => s.SizeId == ps.SizeId));
            foreach (var s in selected)
            {
                var existing = product.ProductSizes.FirstOrDefault(ps => ps.SizeId == s.SizeId);
                if (existing != null) existing.InStock = s.InStock;
                else product.ProductSizes.Add(new ProductSize { SizeId = s.SizeId, InStock = s.InStock });
            }
        }

        private async Task FillLookupsAsync(ProductFormVM vm, Product? product)
        {
            vm.Brands = await _context.Brands.OrderBy(b => b.Name).ToListAsync();
            // Aktiv ölkələr + məhsulun hazırkı ölkəsi (deaktiv olsa belə)
            string? currentOrigin = product?.Origin;
            vm.Countries = await _context.Countries.Where(c => c.IsActive || c.Code == currentOrigin).OrderBy(c => c.Name).ToListAsync();
            vm.Categories = await _context.Categories.Where(c => c.FilterKey == "style").OrderBy(c => c.DisplayOrder).ToListAsync();
            int? currentMaterial = product?.MaterialId;
            vm.Materials = await _context.Materials.Where(m => m.IsActive || m.Id == currentMaterial).OrderBy(m => m.Name).ToListAsync();
            vm.Colors = await _context.Colors.OrderBy(c => c.Id).ToListAsync();

            if (product != null)
            {
                vm.ExistingMainImage = product.MainImage;
                vm.ExistingHoverImage = product.HoverImage;
                vm.ExistingImages = product.Images.OrderBy(i => i.Id).Select(i => i.Image).ToList();
            }

            // POST-dan qayıdanda seçimləri saxla, yoxsa bazadan doldur
            var posted = vm.Sizes.DistinctBy(s => s.SizeId).ToDictionary(s => s.SizeId);
            var sizes = await _context.Sizes.OrderBy(s => s.Eu).ToListAsync();
            vm.Sizes = sizes.Select(s =>
            {
                if (posted.TryGetValue(s.Id, out var p)) return new ProductSizeInputVM { SizeId = s.Id, Eu = s.Eu, IsSelected = p.IsSelected, InStock = p.InStock };
                var ps = product?.ProductSizes.FirstOrDefault(x => x.SizeId == s.Id);
                return new ProductSizeInputVM { SizeId = s.Id, Eu = s.Eu, IsSelected = ps != null, InStock = ps?.InStock ?? true };
            }).ToList();
        }
    }
}
