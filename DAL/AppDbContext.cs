using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Zapateria.Models;

namespace Zapateria.DAL
{
    public class AppDbContext : IdentityDbContext<AppUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Product> Products { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<ProductSize> ProductSizes { get; set; }
        public DbSet<ProductColor> ProductColors { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Brand> Brands { get; set; }
        public DbSet<Color> Colors { get; set; }
        public DbSet<Size> Sizes { get; set; }
        public DbSet<Material> Materials { get; set; }
        public DbSet<Slide> Slides { get; set; }
        public DbSet<Blog> Blogs { get; set; }
        public DbSet<Faq> Faqs { get; set; }
        public DbSet<CompanyValue> Values { get; set; }
        public DbSet<Setting> Settings { get; set; }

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
            builder.Entity<Faq>().HasIndex(x => x.Slug).IsUnique();
            builder.Entity<CompanyValue>().ToTable("Values");
        }
    }
}
