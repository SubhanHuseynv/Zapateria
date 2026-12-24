using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Zapateria.Models;
using Zapateria.Services.Implementations;

namespace Zapateria.DAL
{
    // IDataProtectionKeyContext: giriş cookie-lərini şifrələyən açarlar bazada saxlanılır,
    // ona görə server yenidən başlayanda və ya yeni deploy-da admin sistemdən çıxmır.
    public class AppDbContext : IdentityDbContext<AppUser>, IDataProtectionKeyContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Product> Products { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<ProductSize> ProductSizes { get; set; }
        public DbSet<ProductColor> ProductColors { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Brand> Brands { get; set; }
        public DbSet<Country> Countries { get; set; }
        public DbSet<Color> Colors { get; set; }
        public DbSet<Size> Sizes { get; set; }
        public DbSet<Material> Materials { get; set; }
        public DbSet<Slide> Slides { get; set; }
        public DbSet<Blog> Blogs { get; set; }
        public DbSet<Faq> Faqs { get; set; }
        public DbSet<CompanyValue> Values { get; set; }
        public DbSet<Setting> Settings { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<ContactMessage> ContactMessages { get; set; }
        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }

        // Saytda görünən məlumat dəyişəndə yaddaşdakı köhnə nüsxə dərhal ləğv olunur
        public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            bool catalogChanged = ChangeTracker.Entries().Any(e =>
                e.State is (EntityState.Added or EntityState.Modified or EntityState.Deleted)
                && e.Entity is (Product or ProductImage or ProductSize or ProductColor or Category or Brand or Color
                    or Size or Material or Slide or Faq or CompanyValue or Setting or Country));
            int count = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            if (catalogChanged) this.GetService<CatalogCache>().Invalidate();
            return count;
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Setting>().HasKey(s => s.Key);

            builder.Entity<Product>(p =>
            {
                p.Property(x => x.Name).HasMaxLength(150);
                p.Property(x => x.Sku).HasMaxLength(40);
                p.Property(x => x.Slug).HasMaxLength(180);
                p.Property(x => x.Gender).HasMaxLength(10);
                p.Property(x => x.Origin).HasMaxLength(2);
                p.Property(x => x.Price).HasPrecision(10, 2);
                p.Property(x => x.OldPrice).HasPrecision(10, 2);
                p.HasIndex(x => x.Sku).IsUnique();
                p.HasIndex(x => x.Slug).IsUnique();
                // İstifadə olunan brend, kateqoriya və material silinə bilməz
                p.HasOne(x => x.Brand).WithMany(b => b.Products).HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
                p.HasOne(x => x.Category).WithMany(c => c.Products).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
                p.HasOne(x => x.Material).WithMany(m => m.Products).HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<ProductSize>().HasKey(x => new { x.ProductId, x.SizeId });
            builder.Entity<ProductColor>().HasKey(x => new { x.ProductId, x.ColorId });

            builder.Entity<Size>().HasIndex(x => x.Eu).IsUnique();
            builder.Entity<Color>().HasIndex(x => x.Key).IsUnique();
            builder.Entity<Material>().HasIndex(x => x.Name).IsUnique();
            builder.Entity<Brand>().HasIndex(x => x.Name).IsUnique();

            // Ölkə kodu alternativ açardır: Brand.Origin və Product.Origin ona xarici açarla bağlanır.
            // İstifadə olunan ölkə silinə bilməz (Restrict).
            builder.Entity<Country>(c =>
            {
                c.Property(x => x.Code).HasMaxLength(2);
                c.Property(x => x.Name).HasMaxLength(60);
                c.HasAlternateKey(x => x.Code);
                c.HasIndex(x => x.Name).IsUnique();
            });
            builder.Entity<Brand>().HasOne(x => x.Country).WithMany().HasForeignKey(x => x.Origin)
                .HasPrincipalKey(c => c.Code).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Product>().HasOne(x => x.Country).WithMany().HasForeignKey(x => x.Origin)
                .HasPrincipalKey(c => c.Code).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Faq>().HasIndex(x => x.Slug).IsUnique();
            builder.Entity<CompanyValue>().ToTable("Values");

            builder.Entity<Order>(o =>
            {
                o.Property(x => x.CustomerName).HasMaxLength(100);
                o.Property(x => x.Phone).HasMaxLength(30);
                o.Property(x => x.Address).HasMaxLength(300);
                o.Property(x => x.Note).HasMaxLength(500);
                o.Property(x => x.AdminNote).HasMaxLength(1000);
                o.Property(x => x.Subtotal).HasPrecision(10, 2);
                o.Property(x => x.DeliveryFee).HasPrecision(10, 2);
                o.Property(x => x.Total).HasPrecision(10, 2);
                o.HasIndex(x => x.Status);
                o.HasMany(x => x.Items).WithOne(i => i.Order).HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
            });
            builder.Entity<OrderItem>(i =>
            {
                i.Property(x => x.ProductName).HasMaxLength(150);
                i.Property(x => x.Sku).HasMaxLength(40);
                i.Property(x => x.ColorName).HasMaxLength(40);
                i.Property(x => x.UnitPrice).HasPrecision(10, 2);
                // Məhsul silinsə sifariş tarixçəsi qalır
                i.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.SetNull);
            });
            builder.Entity<ContactMessage>(m =>
            {
                m.Property(x => x.Name).HasMaxLength(100);
                m.Property(x => x.Phone).HasMaxLength(30);
                m.Property(x => x.Email).HasMaxLength(150);
                m.Property(x => x.Message).HasMaxLength(2000);
                m.HasIndex(x => x.IsRead);
            });
        }
    }
}
