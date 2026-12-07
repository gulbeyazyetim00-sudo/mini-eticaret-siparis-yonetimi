using ETicaret.DataAccess.Interfaces;
using ETicaret.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ETicaret.Business;

// ---------------- Yorum ve puan (FR-42) ----------------
public interface IReviewService
{
    Task<List<Review>> GetForProductAsync(int productId);
    /// <summary>Kullanıcının bu ürün için yorum yapabileceği (teslim edilmiş ve henüz yorumlanmamış) sipariş kalemi</summary>
    Task<int?> FindReviewableItemAsync(string userId, int productId);
    Task<Result> AddAsync(string userId, int productId, int puan, string yorum);
}

public class ReviewService : IReviewService
{
    private readonly IUnitOfWork _uow;
    public ReviewService(IUnitOfWork uow) => _uow = uow;

    public Task<List<Review>> GetForProductAsync(int productId) => _uow.Reviews.GetForProductAsync(productId);

    public async Task<int?> FindReviewableItemAsync(string userId, int productId)
    {
        var yorumlanmis = _uow.Reviews.Query().Select(r => r.OrderItemId);
        return await _uow.OrderItems.Query()
            .Where(i => i.ProductId == productId
                        && i.Order!.UserId == userId
                        && i.Order.Durum == OrderStatus.TeslimEdildi
                        && !yorumlanmis.Contains(i.Id))
            .Select(i => (int?)i.Id).FirstOrDefaultAsync();
    }

    public async Task<Result> AddAsync(string userId, int productId, int puan, string yorum)
    {
        if (puan < 1 || puan > 5) return Result.Fail("Puan 1 ile 5 arasında olmalıdır.");
        if (string.IsNullOrWhiteSpace(yorum) || yorum.Trim().Length < 5) return Result.Fail("Yorum en az 5 karakter olmalıdır.");

        var itemId = await FindReviewableItemAsync(userId, productId);
        if (itemId == null)
            return Result.Fail("Yalnızca satın alıp teslim aldığınız ürünlere yorum yapabilirsiniz.");

        await _uow.Reviews.AddAsync(new Review
        { ProductId = productId, UserId = userId, OrderItemId = itemId.Value, Puan = puan, Yorum = yorum.Trim() });
        await _uow.SaveAsync();
        return Result.Success("Yorumunuz için teşekkürler!");
    }
}

// ---------------- "Bunu alanlar bunu da aldı" (FR-40) ----------------
public class RecommendationDto
{
    public Product Product { get; set; } = null!;
    /// <summary>Bu ürünle birlikte kaç farklı siparişte alındığı</summary>
    public int BirlikteSiparisSayisi { get; set; }
}

public interface IRecommendationService
{
    Task<List<RecommendationDto>> FrequentlyBoughtTogetherAsync(int productId, int adet = 4);
}

public class RecommendationService : IRecommendationService
{
    private readonly IUnitOfWork _uow;
    public RecommendationService(IUnitOfWork uow) => _uow = uow;

    /// <summary>
    /// Birlikte satın alma analizi (market sepeti analizi):
    /// 1) Bu ürünü içeren (iptal edilmemiş) siparişleri bul.
    /// 2) O siparişlerdeki DİĞER ürünleri say.
    /// 3) En çok birlikte alınan ilk N aktif ve stoktaki ürünü döndür.
    /// En az 1 ortak sipariş yoksa liste boş döner ve arayüzde bölüm gizlenir.
    /// </summary>
    public async Task<List<RecommendationDto>> FrequentlyBoughtTogetherAsync(int productId, int adet = 4)
    {
        var items = _uow.OrderItems.Query();

        var siparisler = items
            .Where(i => i.ProductId == productId && i.Order!.Durum != OrderStatus.Iptal)
            .Select(i => i.OrderId);

        var skorlar = await items
            .Where(i => siparisler.Contains(i.OrderId) && i.ProductId != productId)
            .GroupBy(i => i.ProductId)
            .Select(g => new { ProductId = g.Key, Sayi = g.Select(x => x.OrderId).Distinct().Count() })
            .OrderByDescending(x => x.Sayi)
            .Take(adet * 2)
            .ToListAsync();

        if (skorlar.Count == 0) return new();

        var ids = skorlar.Select(s => s.ProductId).ToList();
        var urunler = await _uow.Products.Query().AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.Aktif && p.StokMiktari > 0).ToListAsync();

        return skorlar
            .Join(urunler, s => s.ProductId, p => p.Id, (s, p) => new RecommendationDto { Product = p, BirlikteSiparisSayisi = s.Sayi })
            .Take(adet)
            .ToList();
    }
}

// ---------------- Dashboard ve raporlar (FR-36..39) ----------------
public class DashboardDto
{
    public decimal ToplamCiro { get; set; }
    public int SiparisSayisi { get; set; }
    public int MusteriSayisi { get; set; }
    public int KritikStokSayisi { get; set; }
    public int BekleyenSiparis { get; set; }
    public List<(string Etiket, decimal Tutar)> GunlukSatis { get; set; } = new();
    public List<(string Etiket, decimal Tutar)> AylikSatis { get; set; } = new();
    public List<(string Urun, int Adet)> EnCokSatanlar { get; set; } = new();
    public List<Product> KritikStoklar { get; set; } = new();
    public List<Order> SonSiparisler { get; set; } = new();
}

public class SalesReportRow
{
    public DateTime Gun { get; set; }
    public int SiparisSayisi { get; set; }
    public decimal AraToplam { get; set; }
    public decimal Indirim { get; set; }
    public decimal Kargo { get; set; }
    public decimal Ciro { get; set; }
}

public class ProductSalesRow
{
    public string Urun { get; set; } = "";
    public int Adet { get; set; }
    public decimal Tutar { get; set; }
}

public interface IReportService
{
    Task<DashboardDto> DashboardAsync();
    Task<List<SalesReportRow>> SalesByDayAsync(DateTime bas, DateTime bit);
    Task<List<ProductSalesRow>> ProductSalesAsync(DateTime bas, DateTime bit);
    Task<List<Product>> StockReportAsync();
}

public class ReportService : IReportService
{
    private readonly IUnitOfWork _uow;
    private static readonly string[] Aylar = { "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara" };

    public ReportService(IUnitOfWork uow) => _uow = uow;

    /// <summary>Ciroya iptal ve iade edilen siparişler dahil edilmez.</summary>
    private IQueryable<Order> GecerliSiparisler() =>
        _uow.Orders.Query().Where(o => o.Durum != OrderStatus.Iptal && o.Durum != OrderStatus.IadeEdildi);

    public async Task<DashboardDto> DashboardAsync()
    {
        var d = new DashboardDto
        {
            ToplamCiro = await GecerliSiparisler().SumAsync(o => (decimal?)o.Toplam) ?? 0,
            SiparisSayisi = await _uow.Orders.Query().CountAsync(),
            BekleyenSiparis = await _uow.Orders.Query().CountAsync(o => o.Durum == OrderStatus.Beklemede),
            MusteriSayisi = await _uow.Orders.Query().Select(o => o.UserId).Distinct().CountAsync(),
            KritikStoklar = await _uow.Products.Query().AsNoTracking()
                .Where(p => p.Aktif && p.StokMiktari <= p.KritikStok).OrderBy(p => p.StokMiktari).Take(8).ToListAsync(),
            SonSiparisler = await _uow.Orders.Query().Include(o => o.User).AsNoTracking()
                .OrderByDescending(o => o.Tarih).Take(6).ToListAsync()
        };
        d.KritikStokSayisi = await _uow.Products.Query().CountAsync(p => p.Aktif && p.StokMiktari <= p.KritikStok);

        // Son 14 gün (haftalık görünüm)
        var bas = DateTime.Today.AddDays(-13);
        var gunluk = await GecerliSiparisler().Where(o => o.Tarih >= bas)
            .GroupBy(o => o.Tarih.Date).Select(g => new { Gun = g.Key, Tutar = g.Sum(o => o.Toplam) }).ToListAsync();
        for (var g = bas; g <= DateTime.Today; g = g.AddDays(1))
            d.GunlukSatis.Add(($"{g:dd.MM}", gunluk.FirstOrDefault(x => x.Gun == g)?.Tutar ?? 0));

        // Son 6 ay
        var ayBas = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var aylik = await GecerliSiparisler().Where(o => o.Tarih >= ayBas)
            .GroupBy(o => new { o.Tarih.Year, o.Tarih.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Tutar = g.Sum(o => o.Toplam) }).ToListAsync();
        for (var a = ayBas; a <= DateTime.Today; a = a.AddMonths(1))
            d.AylikSatis.Add(($"{Aylar[a.Month - 1]} {a:yy}", aylik.FirstOrDefault(x => x.Year == a.Year && x.Month == a.Month)?.Tutar ?? 0));

        d.EnCokSatanlar = (await _uow.OrderItems.Query()
                .Where(i => i.Order!.Durum != OrderStatus.Iptal && i.Order.Durum != OrderStatus.IadeEdildi)
                .GroupBy(i => i.UrunAdi).Select(g => new { Urun = g.Key, Adet = g.Sum(i => i.Adet) })
                .OrderByDescending(x => x.Adet).Take(5).ToListAsync())
            .Select(x => (x.Urun, x.Adet)).ToList();
        return d;
    }

    public async Task<List<SalesReportRow>> SalesByDayAsync(DateTime bas, DateTime bit)
    {
        var son = bit.Date.AddDays(1);
        return await GecerliSiparisler().Where(o => o.Tarih >= bas.Date && o.Tarih < son)
            .GroupBy(o => o.Tarih.Date)
            .Select(g => new SalesReportRow
            {
                Gun = g.Key,
                SiparisSayisi = g.Count(),
                AraToplam = g.Sum(o => o.AraToplam),
                Indirim = g.Sum(o => o.Indirim),
                Kargo = g.Sum(o => o.Kargo),
                Ciro = g.Sum(o => o.Toplam)
            })
            .OrderBy(r => r.Gun).ToListAsync();
    }

    public async Task<List<ProductSalesRow>> ProductSalesAsync(DateTime bas, DateTime bit)
    {
        var son = bit.Date.AddDays(1);
        return await _uow.OrderItems.Query()
            .Where(i => i.Order!.Tarih >= bas.Date && i.Order.Tarih < son
                        && i.Order.Durum != OrderStatus.Iptal && i.Order.Durum != OrderStatus.IadeEdildi)
            .GroupBy(i => i.UrunAdi)
            .Select(g => new ProductSalesRow { Urun = g.Key, Adet = g.Sum(i => i.Adet), Tutar = g.Sum(i => i.Adet * i.BirimFiyat) })
            .OrderByDescending(r => r.Tutar).ToListAsync();
    }

    public Task<List<Product>> StockReportAsync() =>
        _uow.Products.Query().Include(p => p.Kategori).AsNoTracking()
            .OrderBy(p => p.StokMiktari).ThenBy(p => p.Ad).ToListAsync();
}

// ---------------- Müşteriler (FR-34) ----------------
public class CustomerRow
{
    public AppUser User { get; set; } = null!;
    public int SiparisSayisi { get; set; }
    public decimal ToplamHarcama { get; set; }
}

public interface ICustomerService
{
    Task<PagedResult<CustomerRow>> SearchAsync(string? q, int page, IEnumerable<string> musteriIdleri);
}

public class CustomerService : ICustomerService
{
    private readonly IUnitOfWork _uow;
    public CustomerService(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResult<CustomerRow>> SearchAsync(string? q, int page, IEnumerable<string> musteriIdleri)
    {
        var ids = musteriIdleri.ToList();
        var users = _uow.Users.Query().AsNoTracking().Where(u => ids.Contains(u.Id));
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim().ToLower();
            users = users.Where(u => (u.Ad + " " + u.Soyad).ToLower().Contains(t) || u.Email!.ToLower().Contains(t));
        }
        page = Math.Max(page, 1);
        var total = await users.CountAsync();
        var rows = await users.OrderBy(u => u.Ad).ThenBy(u => u.Soyad)
            .Skip((page - 1) * Sabitler.SayfaBoyutu).Take(Sabitler.SayfaBoyutu)
            .Select(u => new CustomerRow
            {
                User = u,
                SiparisSayisi = u.Orders.Count,
                ToplamHarcama = u.Orders.Where(o => o.Durum != OrderStatus.Iptal && o.Durum != OrderStatus.IadeEdildi).Sum(o => (decimal?)o.Toplam) ?? 0
            }).ToListAsync();
        return new PagedResult<CustomerRow> { Items = rows, Page = page, PageSize = Sabitler.SayfaBoyutu, TotalCount = total };
    }
}
