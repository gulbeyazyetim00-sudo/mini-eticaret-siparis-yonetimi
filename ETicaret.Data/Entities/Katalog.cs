namespace ETicaret.Data.Entities;

/// <summary>FR-07: Kategori (alt kategori destekli)</summary>
public class Category
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public int? UstKategoriId { get; set; }
    public Category? UstKategori { get; set; }
    public ICollection<Category> AltKategoriler { get; set; } = new List<Category>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

/// <summary>FR-08: Ürün</summary>
public class Product
{
    public int Id { get; set; }
    public int KategoriId { get; set; }
    public Category? Kategori { get; set; }
    public string Ad { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public decimal Fiyat { get; set; }
    public string SKU { get; set; } = "";
    public int StokMiktari { get; set; }
    public int KritikStok { get; set; } = 5;
    public string? GorselUrl { get; set; }
    public bool Aktif { get; set; } = true;
    public DateTime EklenmeTarihi { get; set; } = DateTime.Now;

    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    public bool StoktaVar => StokMiktari > 0;
    public bool KritikSeviyede => StokMiktari <= KritikStok;
}

/// <summary>FR-31/32: Stok hareketi</summary>
public class StockMovement
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public StockMovementType Tur { get; set; }
    /// <summary>Pozitif = stok artışı, negatif = stok azalışı</summary>
    public int Miktar { get; set; }
    public string? Aciklama { get; set; }
    public string? IslemYapanId { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;
}

/// <summary>FR-42: Ürün yorumu ve puanı (sadece satın alıp teslim alan müşteri)</summary>
public class Review
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public string UserId { get; set; } = "";
    public AppUser? User { get; set; }
    public int OrderItemId { get; set; }
    public OrderItem? OrderItem { get; set; }
    public int Puan { get; set; }
    public string Yorum { get; set; } = "";
    public DateTime Tarih { get; set; } = DateTime.Now;
    public bool Onayli { get; set; } = true;
}
