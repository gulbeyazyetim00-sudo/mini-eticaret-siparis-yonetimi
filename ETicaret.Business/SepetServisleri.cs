using ETicaret.DataAccess.Interfaces;
using ETicaret.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ETicaret.Business;

// ---------------- Kupon (FR-41) ----------------
public class CouponCheck
{
    public Coupon? Coupon { get; set; }
    public decimal Indirim { get; set; }
    public string Mesaj { get; set; } = "";
    public bool Gecerli => Coupon != null;
}

public interface ICouponService
{
    Task<CouponCheck> ValidateAsync(string? kod, decimal araToplam);
    Task<List<Coupon>> GetAllAsync();
    Task<Coupon?> GetAsync(int id);
    Task<Result> SaveAsync(Coupon model);
    Task<Result> DeleteAsync(int id);
}

public class CouponService : ICouponService
{
    private readonly IUnitOfWork _uow;
    public CouponService(IUnitOfWork uow) => _uow = uow;

    public async Task<CouponCheck> ValidateAsync(string? kod, decimal araToplam)
    {
        if (string.IsNullOrWhiteSpace(kod)) return new CouponCheck();
        kod = kod.Trim().ToUpperInvariant();
        var c = await _uow.Coupons.GetByCodeAsync(kod);

        if (c == null || !c.Aktif) return new CouponCheck { Mesaj = "Kupon kodu geçersiz." };
        var bugun = DateTime.Now;
        if (bugun < c.BaslangicTarihi) return new CouponCheck { Mesaj = "Bu kupon henüz başlamadı." };
        if (bugun.Date > c.BitisTarihi.Date) return new CouponCheck { Mesaj = "Bu kuponun süresi dolmuş." };
        if (c.KullanimSayisi >= c.KullanimLimiti) return new CouponCheck { Mesaj = "Bu kuponun kullanım limiti dolmuş." };
        if (araToplam < c.MinSepetTutari)
            return new CouponCheck { Mesaj = $"Bu kupon en az {c.MinSepetTutari:N2} TL'lik sepette geçerlidir." };

        var indirim = c.IndirimTuru == DiscountType.Yuzde
            ? Math.Round(araToplam * c.Deger / 100m, 2)
            : c.Deger;
        indirim = Math.Min(indirim, araToplam); // toplam eksiye düşmesin

        var aciklama = c.IndirimTuru == DiscountType.Yuzde ? $"%{c.Deger:0.##}" : $"{c.Deger:N2} TL";
        return new CouponCheck { Coupon = c, Indirim = indirim, Mesaj = $"{c.Kod} uygulandı ({aciklama} indirim)." };
    }

    public Task<List<Coupon>> GetAllAsync() =>
        _uow.Coupons.Query().OrderByDescending(c => c.BitisTarihi).ToListAsync();

    public Task<Coupon?> GetAsync(int id) => _uow.Coupons.GetByIdAsync(id);

    public async Task<Result> SaveAsync(Coupon model)
    {
        model.Kod = (model.Kod ?? "").Trim().ToUpperInvariant();
        if (model.Kod.Length < 3) return Result.Fail("Kupon kodu en az 3 karakter olmalıdır.");
        if (model.Deger <= 0) return Result.Fail("İndirim değeri 0'dan büyük olmalıdır.");
        if (model.IndirimTuru == DiscountType.Yuzde && model.Deger > 100) return Result.Fail("Yüzde indirim 100'ü geçemez.");
        if (model.BitisTarihi < model.BaslangicTarihi) return Result.Fail("Bitiş tarihi başlangıçtan önce olamaz.");
        if (await _uow.Coupons.CodeExistsAsync(model.Kod, model.Id))
            return Result.Fail("Bu kupon kodu zaten var.");

        if (model.Id == 0) await _uow.Coupons.AddAsync(model);
        else
        {
            var c = await _uow.Coupons.GetByIdAsync(model.Id);
            if (c == null) return Result.Fail("Kupon bulunamadı.");
            c.Kod = model.Kod; c.IndirimTuru = model.IndirimTuru; c.Deger = model.Deger;
            c.MinSepetTutari = model.MinSepetTutari; c.BaslangicTarihi = model.BaslangicTarihi;
            c.BitisTarihi = model.BitisTarihi; c.KullanimLimiti = model.KullanimLimiti; c.Aktif = model.Aktif;
        }
        await _uow.SaveAsync();
        return Result.Success("Kupon kaydedildi.");
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var c = await _uow.Coupons.GetByIdAsync(id);
        if (c == null) return Result.Fail("Kupon bulunamadı.");
        if (await _uow.Orders.Query().AnyAsync(o => o.CouponId == id))
        {
            c.Aktif = false;
            await _uow.SaveAsync();
            return Result.Success("Kupon siparişlerde kullanıldığı için pasife alındı.");
        }
        _uow.Coupons.Remove(c);
        await _uow.SaveAsync();
        return Result.Success("Kupon silindi.");
    }
}

// ---------------- Sepet (FR-15..18) ----------------
public class CartSummary
{
    public List<CartItem> Items { get; set; } = new();
    public decimal AraToplam { get; set; }
    public decimal Indirim { get; set; }
    public decimal Kargo { get; set; }
    public decimal Toplam { get; set; }
    public CouponCheck Kupon { get; set; } = new();
    public int UrunAdedi => Items.Sum(i => i.Adet);
    public bool Bos => Items.Count == 0;
}

public interface ICartService
{
    Task<CartSummary> GetSummaryAsync(string userId, string? kuponKodu = null);
    Task<Result> AddAsync(string userId, int productId, int adet);
    Task<Result> UpdateAsync(string userId, int cartItemId, int adet);
    Task RemoveAsync(string userId, int cartItemId);
    Task<int> CountAsync(string userId);
}

public class CartService : ICartService
{
    private readonly IUnitOfWork _uow;
    private readonly ICouponService _coupons;

    public CartService(IUnitOfWork uow, ICouponService coupons)
    {
        _uow = uow;
        _coupons = coupons;
    }

    /// <summary>FR-17: ara toplam, kargo, indirim ve genel toplam otomatik hesaplanır.</summary>
    public async Task<CartSummary> GetSummaryAsync(string userId, string? kuponKodu = null)
    {
        var items = await _uow.CartItems.GetByUserAsync(userId);

        var s = new CartSummary { Items = items };
        s.AraToplam = items.Sum(i => i.Adet * i.Product!.Fiyat);
        s.Kupon = await _coupons.ValidateAsync(kuponKodu, s.AraToplam);
        s.Indirim = s.Kupon.Indirim;
        var indirimli = s.AraToplam - s.Indirim;
        s.Kargo = items.Count == 0 || indirimli >= Sabitler.UcretsizKargoLimiti ? 0 : Sabitler.KargoUcreti;
        s.Toplam = indirimli + s.Kargo;
        return s;
    }

    public async Task<Result> AddAsync(string userId, int productId, int adet)
    {
        if (adet < 1) adet = 1;
        var p = await _uow.Products.Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == productId && x.Aktif);
        if (p == null) return Result.Fail("Ürün bulunamadı.");
        if (p.StokMiktari == 0) return Result.Fail("Ürün tükendi.");

        var item = await _uow.CartItems.FindAsync(userId, productId);
        var yeniAdet = (item?.Adet ?? 0) + adet;
        // FR-16: sepetteki adet stoku aşamaz
        if (yeniAdet > p.StokMiktari)
            return Result.Fail($"Stokta yalnızca {p.StokMiktari} adet var (sepetinizde {item?.Adet ?? 0} adet).");

        if (item == null)
            await _uow.CartItems.AddAsync(new CartItem { UserId = userId, ProductId = productId, Adet = adet });
        else
            item.Adet = yeniAdet;
        await _uow.SaveAsync();
        return Result.Success($"{p.Ad} sepete eklendi.");
    }

    public async Task<Result> UpdateAsync(string userId, int cartItemId, int adet)
    {
        var item = await _uow.CartItems.Query().Include(c => c.Product)
            .FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId);
        if (item == null) return Result.Fail("Sepet kalemi bulunamadı.");
        if (adet <= 0)
        {
            _uow.CartItems.Remove(item);
            await _uow.SaveAsync();
            return Result.Success("Ürün sepetten çıkarıldı.");
        }
        if (adet > item.Product!.StokMiktari)
            return Result.Fail($"{item.Product.Ad} için stokta yalnızca {item.Product.StokMiktari} adet var.");
        item.Adet = adet;
        await _uow.SaveAsync();
        return Result.Success("Sepet güncellendi.");
    }

    public async Task RemoveAsync(string userId, int cartItemId)
    {
        var item = await _uow.CartItems.Query().FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId);
        if (item == null) return;
        _uow.CartItems.Remove(item);
        await _uow.SaveAsync();
    }

    public Task<int> CountAsync(string userId) => _uow.CartItems.CountAsync(userId);
}

// ---------------- Favoriler (FR-43) ----------------
public interface IFavoriteService
{
    /// <summary>Ürün favorideyse çıkarır, değilse ekler. Data = true → eklendi.</summary>
    Task<Result<bool>> ToggleAsync(string userId, int productId);
    Task<List<Favorite>> GetAllAsync(string userId);
    Task<HashSet<int>> GetIdsAsync(string userId);
}

public class FavoriteService : IFavoriteService
{
    private readonly IUnitOfWork _uow;
    public FavoriteService(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<bool>> ToggleAsync(string userId, int productId)
    {
        var p = await _uow.Products.GetWithCategoryAsync(productId, sadeceAktif: true);
        if (p == null) return Result<bool>.Fail("Ürün bulunamadı.");
        var f = await _uow.Favorites.FindAsync(userId, productId);
        if (f != null)
        {
            _uow.Favorites.Remove(f);
            await _uow.SaveAsync();
            return Result<bool>.Success(false, $"{p.Ad} favorilerden çıkarıldı.");
        }
        await _uow.Favorites.AddAsync(new Favorite { UserId = userId, ProductId = productId });
        await _uow.SaveAsync();
        return Result<bool>.Success(true, $"{p.Ad} favorilere eklendi.");
    }

    public Task<List<Favorite>> GetAllAsync(string userId) => _uow.Favorites.GetByUserAsync(userId);
    public Task<HashSet<int>> GetIdsAsync(string userId) => _uow.Favorites.GetProductIdsAsync(userId);
}

// ---------------- Adres (FR-35) ----------------
public interface IAddressService
{
    Task<List<Address>> GetAllAsync(string userId);
    Task<Result> AddAsync(Address a);
    Task<Result> DeleteAsync(string userId, int id);
}

public class AddressService : IAddressService
{
    private readonly IUnitOfWork _uow;
    public AddressService(IUnitOfWork uow) => _uow = uow;

    public Task<List<Address>> GetAllAsync(string userId) => _uow.Addresses.GetByUserAsync(userId);

    public async Task<Result> AddAsync(Address a)
    {
        if (string.IsNullOrWhiteSpace(a.Il) || string.IsNullOrWhiteSpace(a.Ilce) || string.IsNullOrWhiteSpace(a.AcikAdres))
            return Result.Fail("İl, ilçe ve açık adres zorunludur.");
        if (string.IsNullOrWhiteSpace(a.Baslik)) a.Baslik = "Adresim";
        await _uow.Addresses.AddAsync(a);
        await _uow.SaveAsync();
        return Result.Success("Adres eklendi.");
    }

    public async Task<Result> DeleteAsync(string userId, int id)
    {
        var a = await _uow.Addresses.GetUserAddressAsync(userId, id);
        if (a == null) return Result.Fail("Adres bulunamadı.");
        _uow.Addresses.Remove(a);
        await _uow.SaveAsync();
        return Result.Success("Adres silindi.");
    }
}