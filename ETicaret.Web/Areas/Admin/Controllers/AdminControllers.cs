using System.Text;
using ETicaret.Business;
using ETicaret.Data.Entities;
using ETicaret.Web.Infrastructure;
using ETicaret.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ETicaret.Web.Areas.Admin.Controllers;

/// <summary>Yönetim paneli: Admin ve Personel girebilir (FR-04). Bazı sayfalar yalnızca Admin.</summary>
[Area("Admin"), Authorize(Roles = Roles.AdminVePersonel)]
public abstract class AdminBaseController : BaseController { }

// ---------------- Dashboard (FR-36/37) ----------------
public class DashboardController : AdminBaseController
{
    private readonly IReportService _reports;
    public DashboardController(IReportService reports) => _reports = reports;
    public async Task<IActionResult> Index() => View(await _reports.DashboardAsync());
}

// ---------------- Ürünler (FR-08..10) ----------------
[Authorize(Roles = Roles.Admin)]
public class UrunlerController : AdminBaseController
{
    private readonly IProductService _products;
    private readonly ICategoryService _categories;
    private readonly IWebHostEnvironment _env;

    public UrunlerController(IProductService products, ICategoryService categories, IWebHostEnvironment env)
    {
        _products = products;
        _categories = categories;
        _env = env;
    }

    public async Task<IActionResult> Index([FromQuery] ProductFilter filtre)
    {
        ViewBag.Kategoriler = await _categories.GetAllAsync();
        ViewBag.Filtre = filtre;
        return View(await _products.SearchAsync(filtre, sadeceAktif: false));
    }

    [HttpGet]
    public async Task<IActionResult> Form(int? id)
    {
        var urun = id.HasValue ? await _products.GetAsync(id.Value, sadeceAktif: false) : new Product();
        if (urun == null) return NotFound();
        return View(new UrunFormViewModel { Urun = urun, Kategoriler = await _categories.GetAllAsync() });
    }

    [HttpPost]
    public async Task<IActionResult> Form([Bind(Prefix = "Urun")] Product urun, IFormFile? gorsel)
    {
        if (gorsel != null && gorsel.Length > 0)
        {
            var uzanti = Path.GetExtension(gorsel.FileName).ToLowerInvariant();
            if (uzanti is not (".jpg" or ".jpeg" or ".png" or ".webp") || gorsel.Length > 2 * 1024 * 1024)
            {
                Hata("Görsel JPG/PNG/WEBP olmalı ve 2 MB'ı geçmemelidir.");
                return View(new UrunFormViewModel { Urun = urun, Kategoriler = await _categories.GetAllAsync() });
            }
            var ad = $"{Guid.NewGuid():N}{uzanti}";
            var klasor = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(klasor);
            await using var fs = System.IO.File.Create(Path.Combine(klasor, ad));
            await gorsel.CopyToAsync(fs);
            urun.GorselUrl = $"/uploads/{ad}";
        }

        var r = await _products.SaveAsync(urun);
        if (!r.Ok)
        {
            Hata(r.Mesaj);
            return View(new UrunFormViewModel { Urun = urun, Kategoriler = await _categories.GetAllAsync() });
        }
        Basari(r.Mesaj);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        Bildir(await _products.DeleteAsync(id));
        return RedirectToAction(nameof(Index));
    }
}

// ---------------- Kategoriler (FR-07) ----------------
[Authorize(Roles = Roles.Admin)]
public class KategorilerController : AdminBaseController
{
    private readonly ICategoryService _categories;
    public KategorilerController(ICategoryService categories) => _categories = categories;

    public async Task<IActionResult> Index(int? duzenle)
    {
        var liste = await _categories.GetAllAsync();
        ViewBag.Duzenlenen = duzenle.HasValue ? liste.FirstOrDefault(c => c.Id == duzenle) : null;
        return View(liste);
    }

    [HttpPost]
    public async Task<IActionResult> Kaydet(int id, string ad, int? ustKategoriId)
    {
        Bildir(await _categories.SaveAsync(new Category { Id = id, Ad = ad?.Trim() ?? "", UstKategoriId = ustKategoriId }));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        Bildir(await _categories.DeleteAsync(id));
        return RedirectToAction(nameof(Index));
    }
}

// ---------------- Siparişler (FR-24..30, FR-39) ----------------
public class SiparislerController : AdminBaseController
{
    private readonly IOrderService _orders;
    public SiparislerController(IOrderService orders) => _orders = orders;

    public async Task<IActionResult> Index([FromQuery] OrderFilter filtre)
    {
        ViewBag.Filtre = filtre;
        return View(await _orders.SearchAsync(filtre));
    }

    public async Task<IActionResult> Detay(int id)
    {
        var o = await _orders.GetDetailAsync(id);
        if (o == null) return NotFound();
        return View(new SiparisDetayViewModel { Siparis = o, SonrakiDurumlar = _orders.AllowedNext(o.Durum) });
    }

    [HttpPost]
    public async Task<IActionResult> DurumGuncelle(int id, OrderStatus durum, string? kargoTakipNo, string? not)
    {
        // İade onayı yalnızca Admin (FR-29)
        if (durum == OrderStatus.IadeEdildi && !User.IsInRole(Roles.Admin))
        {
            Hata("İadeyi yalnızca Admin onaylayabilir.");
            return RedirectToAction(nameof(Detay), new { id });
        }
        var kim = User.Identity?.Name ?? "Personel";
        Bildir(await _orders.UpdateStatusAsync(id, durum, kargoTakipNo, not, kim));
        return RedirectToAction(nameof(Detay), new { id });
    }

    public async Task<IActionResult> Fatura(int id)
    {
        var o = await _orders.GetDetailAsync(id);
        if (o == null) return NotFound();
        return View(o);
    }
}

// ---------------- Stok (FR-31..33) ----------------
public class StokController : AdminBaseController
{
    private readonly IProductService _products;
    private readonly IStockService _stock;
    private readonly ICategoryService _categories;

    public StokController(IProductService products, IStockService stock, ICategoryService categories)
    {
        _products = products;
        _stock = stock;
        _categories = categories;
    }

    public async Task<IActionResult> Index([FromQuery] ProductFilter filtre)
    {
        ViewBag.Filtre = filtre;
        ViewBag.Kategoriler = await _categories.GetAllAsync();
        return View(await _products.SearchAsync(filtre, sadeceAktif: false));
    }

    [HttpPost]
    public async Task<IActionResult> Giris(int productId, int miktar, string? aciklama)
    {
        Bildir(await _stock.StockInAsync(productId, miktar, aciklama, UserId));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Duzeltme(int productId, int yeniMiktar, string? aciklama)
    {
        Bildir(await _stock.AdjustAsync(productId, yeniMiktar, aciklama, UserId));
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Hareketler(int? productId, int page = 1)
    {
        ViewBag.ProductId = productId;
        return View(await _stock.MovementsAsync(productId, page));
    }
}

// ---------------- Kuponlar (FR-41) ----------------
[Authorize(Roles = Roles.Admin)]
public class KuponlarController : AdminBaseController
{
    private readonly ICouponService _coupons;
    public KuponlarController(ICouponService coupons) => _coupons = coupons;

    public async Task<IActionResult> Index() => View(await _coupons.GetAllAsync());

    [HttpGet]
    public async Task<IActionResult> Form(int? id)
    {
        var c = id.HasValue ? await _coupons.GetAsync(id.Value) : new Coupon();
        if (c == null) return NotFound();
        return View(c);
    }

    [HttpPost]
    public async Task<IActionResult> Form(Coupon model)
    {
        var r = await _coupons.SaveAsync(model);
        if (!r.Ok) { Hata(r.Mesaj); return View(model); }
        Basari(r.Mesaj);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        Bildir(await _coupons.DeleteAsync(id));
        return RedirectToAction(nameof(Index));
    }
}

// ---------------- Müşteriler (FR-34) ----------------
[Authorize(Roles = Roles.Admin)]
public class MusterilerController : AdminBaseController
{
    private readonly ICustomerService _customers;
    private readonly IOrderService _orders;
    private readonly UserManager<AppUser> _users;

    public MusterilerController(ICustomerService customers, IOrderService orders, UserManager<AppUser> users)
    {
        _customers = customers;
        _orders = orders;
        _users = users;
    }

    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        ViewBag.Q = q;
        var musteriler = (await _users.GetUsersInRoleAsync(Roles.Musteri)).Select(u => u.Id);
        return View(await _customers.SearchAsync(q, page, musteriler));
    }

    public async Task<IActionResult> Detay(string id)
    {
        var u = await _users.FindByIdAsync(id);
        if (u == null) return NotFound();
        ViewBag.Musteri = u;
        return View(await _orders.GetMyOrdersAsync(id));
    }
}

// ---------------- Kullanıcı ve rol yönetimi (FR-05) ----------------
[Authorize(Roles = Roles.Admin)]
public class KullanicilarController : AdminBaseController
{
    private readonly UserManager<AppUser> _users;
    public KullanicilarController(UserManager<AppUser> users) => _users = users;

    public async Task<IActionResult> Index(string? q)
    {
        var sorgu = _users.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim().ToLower();
            sorgu = sorgu.Where(u => u.Email!.ToLower().Contains(t) || (u.Ad + " " + u.Soyad).ToLower().Contains(t));
        }
        var liste = await sorgu.OrderBy(u => u.Ad).Take(200).ToListAsync();
        var satirlar = new List<KullaniciSatiri>();
        foreach (var u in liste)
            satirlar.Add(new KullaniciSatiri
            {
                User = u,
                Rol = (await _users.GetRolesAsync(u)).FirstOrDefault() ?? "-",
                Kilitli = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.Now
            });
        ViewBag.Q = q;
        return View(satirlar);
    }

    [HttpGet]
    public IActionResult Yeni() => View(new PersonelFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Yeni(PersonelFormViewModel m)
    {
        if (!ModelState.IsValid) return View(m);
        if (m.Rol is not (Roles.Admin or Roles.Personel or Roles.Musteri)) m.Rol = Roles.Personel;
        var u = new AppUser { UserName = m.Email, Email = m.Email, EmailConfirmed = true, Ad = m.Ad, Soyad = m.Soyad };
        var r = await _users.CreateAsync(u, m.Sifre);
        if (!r.Succeeded)
        {
            foreach (var e in r.Errors) ModelState.AddModelError("", e.Description);
            return View(m);
        }
        await _users.AddToRoleAsync(u, m.Rol);
        Basari($"{u.AdSoyad} ({m.Rol}) oluşturuldu.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> AktifPasif(string id)
    {
        var u = await _users.FindByIdAsync(id);
        if (u == null) return NotFound();
        if (u.Id == UserId) { Hata("Kendi hesabınızı pasife alamazsınız."); return RedirectToAction(nameof(Index)); }
        u.Aktif = !u.Aktif;
        await _users.UpdateAsync(u);
        await _users.UpdateSecurityStampAsync(u); // pasife alınan kullanıcının oturumu düşer
        Basari($"{u.AdSoyad} {(u.Aktif ? "aktif" : "pasif")} yapıldı.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> RolDegistir(string id, string rol)
    {
        var u = await _users.FindByIdAsync(id);
        if (u == null || rol is not (Roles.Admin or Roles.Personel or Roles.Musteri)) return BadRequest();
        if (u.Id == UserId) { Hata("Kendi rolünüzü değiştiremezsiniz."); return RedirectToAction(nameof(Index)); }
        await _users.RemoveFromRolesAsync(u, await _users.GetRolesAsync(u));
        await _users.AddToRoleAsync(u, rol);
        Basari($"{u.AdSoyad} artık {rol}.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> KilidiAc(string id)
    {
        var u = await _users.FindByIdAsync(id);
        if (u == null) return NotFound();
        await _users.SetLockoutEndDateAsync(u, null);
        await _users.ResetAccessFailedCountAsync(u);
        Basari("Hesap kilidi açıldı.");
        return RedirectToAction(nameof(Index));
    }
}

// ---------------- Raporlar (FR-38) ----------------
[Authorize(Roles = Roles.Admin)]
public class RaporlarController : AdminBaseController
{
    private readonly IReportService _reports;
    public RaporlarController(IReportService reports) => _reports = reports;

    public async Task<IActionResult> Index(DateTime? baslangic, DateTime? bitis)
    {
        var bas = baslangic ?? DateTime.Today.AddDays(-29);
        var bit = bitis ?? DateTime.Today;
        return View(new RaporViewModel
        {
            Baslangic = bas,
            Bitis = bit,
            Gunluk = await _reports.SalesByDayAsync(bas, bit),
            Urunler = await _reports.ProductSalesAsync(bas, bit)
        });
    }

    /// <summary>Excel'de açılabilen CSV (UTF-8 BOM, noktalı virgül ayraçlı)</summary>
    public async Task<IActionResult> SatisCsv(DateTime baslangic, DateTime bitis)
    {
        var rows = await _reports.SalesByDayAsync(baslangic, bitis);
        var sb = new StringBuilder("Tarih;Sipariş Sayısı;Ara Toplam;İndirim;Kargo;Ciro\n");
        foreach (var r in rows)
            sb.AppendLine($"{r.Gun:dd.MM.yyyy};{r.SiparisSayisi};{r.AraToplam:0.00};{r.Indirim:0.00};{r.Kargo:0.00};{r.Ciro:0.00}");
        return Csv(sb, $"satis_{baslangic:yyyyMMdd}_{bitis:yyyyMMdd}.csv");
    }

    public async Task<IActionResult> StokCsv()
    {
        var rows = await _reports.StockReportAsync();
        var sb = new StringBuilder("SKU;Ürün;Kategori;Stok;Kritik Seviye;Fiyat;Durum\n");
        foreach (var p in rows)
            sb.AppendLine($"{p.SKU};{p.Ad};{p.Kategori?.Ad};{p.StokMiktari};{p.KritikStok};{p.Fiyat:0.00};{(p.StokMiktari == 0 ? "Tükendi" : p.KritikSeviyede ? "Kritik" : "Normal")}");
        return Csv(sb, $"stok_{DateTime.Today:yyyyMMdd}.csv");
    }

    public async Task<IActionResult> Stok() => View(await _reports.StockReportAsync());

    private FileContentResult Csv(StringBuilder sb, string ad)
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", ad);
    }
}
