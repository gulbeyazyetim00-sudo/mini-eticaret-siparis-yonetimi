using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
using ETicaret.Business;
using ETicaret.Web.Infrastructure;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// NFR-23: bağlantı bilgisi kodda değil, appsettings.json / ortam değişkeninde
var conn = builder.Configuration.GetConnectionString("DefaultConnection")
           ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection bulunamadı.");

builder.Services.AddETicaret(conn);

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";
    o.LogoutPath = "/Hesap/Cikis";
    o.AccessDeniedPath = "/Hesap/YetkisizErisim";
    o.ExpireTimeSpan = TimeSpan.FromDays(7);
    o.SlidingExpiration = true;
});

// NFR-11/19: Türkçe arayüz — sayı/para biçimi bilgisayarın dil ayarından bağımsız olarak tr-TR
var tr = new CultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = tr;
CultureInfo.DefaultThreadCurrentUICulture = tr;

builder.Services.AddControllersWithViews(o =>
{
    // NFR-09: tüm POST formlarında CSRF koruması
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    // 199.90 ve 199,90 biçimlerinin ikisini de doğru oku
    o.ModelBinderProviders.Insert(0, new EsnekDecimalModelBinderProvider());
});
// Türkçe karakterler HTML'de &#x15F; gibi kodlanmadan, olduğu gibi yazılsın
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(2);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});

var app = builder.Build();

// NFR-25: ilk çalıştırmada veritabanı + demo veriler
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<DbInitializer>().InitializeAsync();
}

if (!app.Environment.IsDevelopment())
{
    // NFR-14: kullanıcıya genel hata sayfası, ayrıntılar loga
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Home/Durum/{0}");

app.UseHttpsRedirection(); // NFR-10
app.UseStaticFiles();
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(tr),
    SupportedCultures = new[] { tr },
    SupportedUICultures = new[] { tr }
});
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "areas", pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
