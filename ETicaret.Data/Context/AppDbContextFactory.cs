using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace ETicaret.Data.Context;

/// <summary>
/// Tasarım zamanı fabrikası: Add-Migration, Update-Database ve EF Core Power Tools (diyagram)
/// gibi araçlar AppDbContext'i bu sınıfla oluşturur. Uygulama çalışırken kullanılmaz.
/// Bağlantı dizesi kodda yazılmaz; ETicaret.Web/appsettings.json dosyasından okunur (NFR-23).
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    private const string VarsayilanBaglanti = "Host=localhost;Port=5432;Database=eticaret;Username=postgres;Password=postgres";

    public AppDbContext CreateDbContext(string[] args)
    {
        var baglanti = AppsettingsBaglantisiniBul() ?? VarsayilanBaglanti;
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(baglanti).Options;
        return new AppDbContext(options);
    }

    /// <summary>Çalışma klasöründen yukarı doğru appsettings.json (veya ETicaret.Web/appsettings.json) arar.</summary>
    private static string? AppsettingsBaglantisiniBul()
    {
        foreach (var baslangic in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var klasor = new DirectoryInfo(baslangic);
            while (klasor != null)
            {
                foreach (var aday in new[]
                         {
                             Path.Combine(klasor.FullName, "appsettings.json"),
                             Path.Combine(klasor.FullName, "ETicaret.Web", "appsettings.json")
                         })
                {
                    if (!File.Exists(aday)) continue;
                    var ayarlar = new ConfigurationBuilder().AddJsonFile(aday, optional: true).Build();
                    var baglanti = ayarlar.GetConnectionString(DbBaglanti.BaglantiAdi);
                    if (!string.IsNullOrEmpty(baglanti)) return baglanti;
                }
                klasor = klasor.Parent;
            }
        }
        return null;
    }
}