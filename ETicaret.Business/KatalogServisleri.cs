using ETicaret.DataAccess.Interfaces;
using ETicaret.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ETicaret.Business;

// ---------------- Kategori (FR-07) ----------------
public interface ICategoryService
{
    Task<List<Category>> GetAllAsync();
    Task<Category?> GetAsync(int id);
    Task<Result> SaveAsync(Category model);
    Task<Result> DeleteAsync(int id);
}

public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _uow;
    public CategoryService(IUnitOfWork uow) => _uow = uow;

    public Task<List<Category>> GetAllAsync() => _uow.Categories.GetAllWithDetailsAsync();

    public Task<Category?> GetAsync(int id) => _uow.Categories.GetByIdAsync(id);

    public async Task<Result> SaveAsync(Category model)
    {
        if (string.IsNullOrWhiteSpace(model.Ad)) return Result.Fail("Kategori adı zorunludur.");
        if (model.Id != 0 && model.UstKategoriId == model.Id) return Result.Fail("Kategori kendisinin alt kategorisi olamaz.");

        if (model.Id == 0)
            await _uow.Categories.AddAsync(model);
        else
        {
            var c = await _uow.Categories.GetByIdAsync(model.Id);
            if (c == null) return Result.Fail("Kategori bulunamadı.");
            c.Ad = model.Ad;
            c.UstKategoriId = model.UstKategoriId;
        }
        await _uow.SaveAsync();
        return Result.Success("Kategori kaydedildi.");
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var c = await _uow.Categories.Query().Include(x => x.Products).Include(x => x.AltKategoriler)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return Result.Fail("Kategori bulunamadı.");
        if (c.Products.Any()) return Result.Fail("Bu kategoride ürün var; önce ürünleri taşıyın.");
        if (c.AltKategoriler.Any()) return Result.Fail("Bu kategorinin alt kategorileri var.");
        _uow.Categories.Remove(c);
        await _uow.SaveAsync();
        return Result.Success("Kategori silindi.");
    }
}

// ---------------- Ürün (FR-08..14) ----------------
public class ProductFilter
{
    public string? Q { get; set; }
    public int? KategoriId { get; set; }
    public decimal? MinFiyat { get; set; }
    public decimal? MaxFiyat { get; set; }
    /// <summary>yeni | fiyat-artan | fiyat-azalan | puan</summary>
    public string? Sirala { get; set; }
    /// <summary>Admin: tumu | stokta | kritik | tukendi | pasif</summary>
    public string? StokDurumu { get; set; }
    public int Page { get; set; } = 1;
}

public class ProductCardDto
{
    public Product Product { get; set; } = null!;
    public string KategoriAd { get; set; } = "";
    public double OrtalamaPuan { get; set; }
    public int YorumSayisi { get; set; }
}

public interface IProductService
{
    Task<PagedResult<ProductCardDto>> SearchAsync(ProductFilter f, bool sadeceAktif = true);
    Task<Product?> GetAsync(int id, bool sadeceAktif = true);
    Task<Result> SaveAsync(Product model);
    Task<Result> DeleteAsync(int id);
    Task<List<Product>> CriticalStockAsync();
}

public class ProductService : IProductService
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;

    public ProductService(IUnitOfWork uow, IAuditService audit)
    {
        _uow = uow;
        _audit = audit;
    }

    public async Task<PagedResult<ProductCardDto>> SearchAsync(ProductFilter f, bool sadeceAktif = true)
    {
        var q = _uow.Products.Query().Include(p => p.Kategori).AsNoTracking();
        if (sadeceAktif) q = q.Where(p => p.Aktif);

        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var term = f.Q.Trim().ToLower();
            q = q.Where(p => p.Ad.ToLower().Contains(term) || p.SKU.ToLower().Contains(term));
        }
        if (f.KategoriId.HasValue)
            q = q.Where(p => p.KategoriId == f.KategoriId || p.Kategori!.UstKategoriId == f.KategoriId);
        if (f.MinFiyat.HasValue) q = q.Where(p => p.Fiyat >= f.MinFiyat);
        if (f.MaxFiyat.HasValue) q = q.Where(p => p.Fiyat <= f.MaxFiyat);

        q = f.StokDurumu switch
        {
            "stokta" => q.Where(p => p.StokMiktari > p.KritikStok),
            "kritik" => q.Where(p => p.StokMiktari > 0 && p.StokMiktari <= p.KritikStok),
            "tukendi" => q.Where(p => p.StokMiktari == 0),
            "pasif" => q.Where(p => !p.Aktif),
            _ => q
        };

        var dtoQ = q.Select(p => new ProductCardDto
        {
            Product = p,
            KategoriAd = p.Kategori!.Ad,
            OrtalamaPuan = p.Reviews.Where(r => r.Onayli).Select(r => (double?)r.Puan).Average() ?? 0,
            YorumSayisi = p.Reviews.Count(r => r.Onayli)
        });

        dtoQ = f.Sirala switch
        {
            "fiyat-artan" => dtoQ.OrderBy(x => x.Product.Fiyat),
            "fiyat-azalan" => dtoQ.OrderByDescending(x => x.Product.Fiyat),
            "puan" => dtoQ.OrderByDescending(x => x.OrtalamaPuan).ThenByDescending(x => x.YorumSayisi),
            _ => dtoQ.OrderByDescending(x => x.Product.EklenmeTarihi).ThenByDescending(x => x.Product.Id)
        };

        var page = Math.Max(f.Page, 1);
        var total = await q.CountAsync();
        var items = await dtoQ.Skip((page - 1) * Sabitler.SayfaBoyutu).Take(Sabitler.SayfaBoyutu).ToListAsync();
        return new PagedResult<ProductCardDto> { Items = items, Page = page, PageSize = Sabitler.SayfaBoyutu, TotalCount = total };
    }

    public Task<Product?> GetAsync(int id, bool sadeceAktif = true) => _uow.Products.GetWithCategoryAsync(id, sadeceAktif);

    public async Task<Result> SaveAsync(Product model)
    {
        if (string.IsNullOrWhiteSpace(model.Ad)) return Result.Fail("Ürün adı zorunludur.");
        if (model.Fiyat <= 0) return Result.Fail("Fiyat 0'dan büyük olmalıdır.");
        if (model.StokMiktari < 0) return Result.Fail("Stok negatif olamaz.");
        if (await _uow.Products.SkuExistsAsync(model.SKU, model.Id)) return Result.Fail($"'{model.SKU}' stok kodu başka bir üründe kullanılıyor.");

        if (model.Id == 0)
        {
            await _uow.Products.AddAsync(model);
            await _uow.SaveAsync();
            if (model.StokMiktari > 0)
            {
                await _uow.StockMovements.AddAsync(new StockMovement
                { ProductId = model.Id, Tur = StockMovementType.Giris, Miktar = model.StokMiktari, Aciklama = "İlk stok" });
                await _uow.SaveAsync();
            }
            await _audit.LogAsync("Ürün eklendi", "Products", model.Id.ToString(), null, $"{model.Ad} / {model.Fiyat:N2} TL");
            return Result.Success("Ürün eklendi.");
        }

        var p = await _uow.Products.GetByIdAsync(model.Id);
        if (p == null) return Result.Fail("Ürün bulunamadı.");

        if (p.Fiyat != model.Fiyat)
            await _audit.LogAsync("Fiyat değişti", "Products", p.Id.ToString(), $"{p.Fiyat:N2}", $"{model.Fiyat:N2}");

        p.Ad = model.Ad;
        p.Aciklama = model.Aciklama;
        p.Fiyat = model.Fiyat;
        p.KategoriId = model.KategoriId;
        p.SKU = model.SKU;
        p.KritikStok = model.KritikStok;
        p.Aktif = model.Aktif;
        if (!string.IsNullOrEmpty(model.GorselUrl)) p.GorselUrl = model.GorselUrl;
        // Stok miktarı buradan değil, Stok modülünden değişir (hareket kaydı tutulsun diye)
        await _uow.SaveAsync();
        return Result.Success("Ürün güncellendi.");
    }

    /// <summary>FR-09: Siparişi olan ürün silinmez, pasife alınır.</summary>
    public async Task<Result> DeleteAsync(int id)
    {
        var p = await _uow.Products.GetByIdAsync(id);
        if (p == null) return Result.Fail("Ürün bulunamadı.");
        var siparisVar = await _uow.OrderItems.Query().AnyAsync(i => i.ProductId == id);
        if (siparisVar)
        {
            p.Aktif = false;
            await _uow.SaveAsync();
            await _audit.LogAsync("Ürün pasife alındı", "Products", id.ToString(), "Aktif", "Pasif");
            return Result.Success("Ürünün siparişleri olduğu için silinmedi, pasife alındı.");
        }
        foreach (var c in _uow.CartItems.Query().Where(x => x.ProductId == id).ToList()) _uow.CartItems.Remove(c);
        foreach (var m in _uow.StockMovements.Query().Where(x => x.ProductId == id).ToList()) _uow.StockMovements.Remove(m);
        _uow.Products.Remove(p);
        await _uow.SaveAsync();
        await _audit.LogAsync("Ürün silindi", "Products", id.ToString(), p.Ad, null);
        return Result.Success("Ürün silindi.");
    }

    public Task<List<Product>> CriticalStockAsync() => _uow.Products.GetCriticalStockAsync();
}

// ---------------- Stok (FR-31..33) ----------------
public interface IStockService
{
    Task<Result> StockInAsync(int productId, int miktar, string? aciklama, string? userId);
    Task<Result> AdjustAsync(int productId, int yeniMiktar, string? aciklama, string? userId);
    Task<PagedResult<StockMovement>> MovementsAsync(int? productId, int page);
}

public class StockService : IStockService
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditService _audit;

    public StockService(IUnitOfWork uow, IAuditService audit)
    {
        _uow = uow;
        _audit = audit;
    }

    public async Task<Result> StockInAsync(int productId, int miktar, string? aciklama, string? userId)
    {
        if (miktar <= 0) return Result.Fail("Miktar 0'dan büyük olmalıdır.");
        var p = await _uow.Products.Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == productId);
        if (p == null) return Result.Fail("Ürün bulunamadı.");

        await using var tx = await _uow.BeginTransactionAsync();
        await _uow.Products.IncreaseStockAsync(productId, miktar);
        await _uow.StockMovements.AddAsync(new StockMovement
        { ProductId = productId, Tur = StockMovementType.Giris, Miktar = miktar, Aciklama = aciklama ?? "Mal kabul", IslemYapanId = userId });
        await _uow.SaveAsync();
        await tx.CommitAsync();

        await _audit.LogAsync("Stok girişi", "Products", productId.ToString(), p.StokMiktari.ToString(), (p.StokMiktari + miktar).ToString());
        return Result.Success($"{p.Ad} için {miktar} adet stok girişi yapıldı.");
    }

    public async Task<Result> AdjustAsync(int productId, int yeniMiktar, string? aciklama, string? userId)
    {
        if (yeniMiktar < 0) return Result.Fail("Stok negatif olamaz.");
        var p = await _uow.Products.GetByIdAsync(productId);
        if (p == null) return Result.Fail("Ürün bulunamadı.");
        var fark = yeniMiktar - p.StokMiktari;
        if (fark == 0) return Result.Fail("Stok miktarı aynı.");

        var eski = p.StokMiktari;
        p.StokMiktari = yeniMiktar;
        await _uow.StockMovements.AddAsync(new StockMovement
        { ProductId = productId, Tur = StockMovementType.Duzeltme, Miktar = fark, Aciklama = aciklama ?? "Sayım düzeltmesi", IslemYapanId = userId });
        await _uow.SaveAsync();
        await _audit.LogAsync("Stok düzeltme", "Products", productId.ToString(), eski.ToString(), yeniMiktar.ToString());
        return Result.Success("Stok düzeltildi.");
    }

    public async Task<PagedResult<StockMovement>> MovementsAsync(int? productId, int page)
    {
        var q = _uow.StockMovements.Query().Include(m => m.Product).AsNoTracking();
        if (productId.HasValue) q = q.Where(m => m.ProductId == productId);
        page = Math.Max(page, 1);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(m => m.Tarih).ThenByDescending(m => m.Id)
            .Skip((page - 1) * Sabitler.SayfaBoyutu).Take(Sabitler.SayfaBoyutu).ToListAsync();
        return new PagedResult<StockMovement> { Items = items, Page = page, PageSize = Sabitler.SayfaBoyutu, TotalCount = total };
    }
}
