using ETicaret.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ETicaret.Data;

/// <summary>
/// Veritabanı bağlantı bilgileri. Bağlantı dizesi kodda yazılmaz; appsettings.json'daki
/// "ConnectionStrings:DefaultConnection" değeri buraya verilir (NFR-23).
/// </summary>
public static class DbBaglanti
{
    public const string BaglantiAdi = "DefaultConnection";

    public static IServiceCollection AddETicaretVeritabani(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));
        return services;
    }
}
