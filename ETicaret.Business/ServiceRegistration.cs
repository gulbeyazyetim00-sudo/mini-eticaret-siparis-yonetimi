using ETicaret.Data;
using ETicaret.Data.Context;
using ETicaret.DataAccess.Interfaces;
using ETicaret.DataAccess.Repositories;
using ETicaret.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ETicaret.Business;

/// <summary>
/// Katmanların bağlandığı yer. Sunum katmanı yalnızca bu metodu çağırır;
/// Veri katmanını (DbContext, Npgsql) doğrudan tanımaz (NFR-20).
/// </summary>
public static class ServiceRegistration
{
    public static IServiceCollection AddETicaret(this IServiceCollection services, string connectionString)
    {
        // DATA: bağlantı bilgisi + DbContext
        services.AddETicaretVeritabani(connectionString);

        services.AddIdentity<AppUser, IdentityRole>(o =>
        {
            // NFR-06: Şifre politikası
            o.Password.RequiredLength = 8;
            o.Password.RequireUppercase = true;
            o.Password.RequireLowercase = true;
            o.Password.RequireDigit = true;
            o.Password.RequireNonAlphanumeric = false;
            // NFR-07: 5 hatalı denemede 15 dk kilit
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            o.Lockout.AllowedForNewUsers = true;
            o.User.RequireUniqueEmail = true;
        })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<TurkceIdentityHatalari>();

        services.AddHttpContextAccessor();
        // DATA ACCESS: arayüz → repository eşlemeleri
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ICartItemRepository, CartItemRepository>();
        services.AddScoped<IFavoriteRepository, FavoriteRepository>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IAddressRepository, AddressRepository>();

        // BUSINESS: servisler

        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IEmailService, FileEmailService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IStockService, StockService>();
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IFavoriteService, FavoriteService>();
        services.AddScoped<IAddressService, AddressService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IRecommendationService, RecommendationService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<DbInitializer>();
        return services;
    }
}

/// <summary>NFR-19: Identity hata mesajları Türkçe</summary>
public class TurkceIdentityHatalari : IdentityErrorDescriber
{
    public override IdentityError PasswordTooShort(int length) => new() { Code = nameof(PasswordTooShort), Description = $"Şifre en az {length} karakter olmalıdır." };
    public override IdentityError PasswordRequiresUpper() => new() { Code = nameof(PasswordRequiresUpper), Description = "Şifre en az bir büyük harf içermelidir." };
    public override IdentityError PasswordRequiresLower() => new() { Code = nameof(PasswordRequiresLower), Description = "Şifre en az bir küçük harf içermelidir." };
    public override IdentityError PasswordRequiresDigit() => new() { Code = nameof(PasswordRequiresDigit), Description = "Şifre en az bir rakam içermelidir." };
    public override IdentityError DuplicateEmail(string email) => new() { Code = nameof(DuplicateEmail), Description = $"'{email}' adresi zaten kayıtlı." };
    public override IdentityError DuplicateUserName(string userName) => new() { Code = nameof(DuplicateUserName), Description = $"'{userName}' zaten kayıtlı." };
    public override IdentityError InvalidEmail(string? email) => new() { Code = nameof(InvalidEmail), Description = "Geçerli bir e-posta adresi girin." };
    public override IdentityError PasswordMismatch() => new() { Code = nameof(PasswordMismatch), Description = "Mevcut şifre hatalı." };
    public override IdentityError InvalidToken() => new() { Code = nameof(InvalidToken), Description = "Bağlantı geçersiz veya süresi dolmuş." };
}