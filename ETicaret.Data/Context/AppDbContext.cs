using ETicaret.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ETicaret.Data.Context;

/// <summary>Veri katmanı: PostgreSQL bağlamı (EF Core + Npgsql)</summary>
public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Review> Reviews => Set<Review>();

    /// <summary>
    /// Uygulama yerel saat (DateTime.Now) kullanır. PostgreSQL'de bunu "timestamp without time zone"
    /// olarak saklıyoruz; Npgsql'in varsayılanı olan timestamptz yalnızca UTC kabul eder.
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveColumnType("timestamp without time zone");
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<AppUser>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(50).IsRequired();
            e.Property(x => x.Soyad).HasMaxLength(50).IsRequired();
        });

        b.Entity<Category>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(100).IsRequired();
            e.HasOne(x => x.UstKategori).WithMany(x => x.AltKategoriler)
             .HasForeignKey(x => x.UstKategoriId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Product>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(200).IsRequired();
            e.Property(x => x.SKU).HasMaxLength(50).IsRequired();
            e.HasIndex(x => x.SKU).IsUnique();
            e.HasIndex(x => x.Ad); // NFR-03: arama indeksi
            e.Property(x => x.Fiyat).HasPrecision(18, 2);
            e.HasOne(x => x.Kategori).WithMany(x => x.Products)
             .HasForeignKey(x => x.KategoriId).OnDelete(DeleteBehavior.Restrict);
            // NFR-12: stok asla eksiye düşmesin (veritabanı seviyesinde de garanti)
            e.ToTable(t => t.HasCheckConstraint("CK_Product_Stok", "\"StokMiktari\" >= 0"));
        });

        b.Entity<Favorite>(e => e.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique());

        b.Entity<CartItem>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique();
        });

        b.Entity<Order>(e =>
        {
            e.HasIndex(x => x.SiparisNo).IsUnique();
            e.HasIndex(x => x.Tarih);
            e.Property(x => x.AraToplam).HasPrecision(18, 2);
            e.Property(x => x.Indirim).HasPrecision(18, 2);
            e.Property(x => x.Kargo).HasPrecision(18, 2);
            e.Property(x => x.Toplam).HasPrecision(18, 2);
            e.HasOne(x => x.User).WithMany(x => x.Orders).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Payment).WithOne(x => x.Order).HasForeignKey<Payment>(x => x.OrderId);
        });

        b.Entity<OrderItem>(e =>
        {
            e.Property(x => x.BirimFiyat).HasPrecision(18, 2);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Payment>(e => e.Property(x => x.Tutar).HasPrecision(18, 2));

        b.Entity<Coupon>(e =>
        {
            e.HasIndex(x => x.Kod).IsUnique();
            e.Property(x => x.Deger).HasPrecision(18, 2);
            e.Property(x => x.MinSepetTutari).HasPrecision(18, 2);
        });

        b.Entity<Review>(e =>
        {
            e.HasIndex(x => x.OrderItemId).IsUnique(); // her satın alma için tek yorum
            e.HasOne(x => x.OrderItem).WithMany().HasForeignKey(x => x.OrderItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Product).WithMany(x => x.Reviews).HasForeignKey(x => x.ProductId);
            e.ToTable(t => t.HasCheckConstraint("CK_Review_Puan", "\"Puan\" BETWEEN 1 AND 5"));
        });
    }
}