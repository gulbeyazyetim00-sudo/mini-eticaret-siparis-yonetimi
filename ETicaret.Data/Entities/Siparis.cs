namespace ETicaret.Data.Entities;

/// <summary>FR-15..18: Sepet kalemi (giriş yapan müşterinin sepeti veritabanında saklanır)</summary>
public class CartItem
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public AppUser? User { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int Adet { get; set; }
    public DateTime EklenmeTarihi { get; set; } = DateTime.Now;
}

/// <summary>FR-43: Favoriler / istek listesi</summary>
public class Favorite
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public AppUser? User { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public DateTime EklenmeTarihi { get; set; } = DateTime.Now;
}

/// <summary>FR-19..30: Sipariş</summary>
public class Order
{
    public int Id { get; set; }
    public string SiparisNo { get; set; } = "";
    public string UserId { get; set; } = "";
    public AppUser? User { get; set; }

    // Teslimat adresi sipariş anındaki haliyle kopyalanır
    public string TeslimatAdSoyad { get; set; } = "";
    public string TeslimatTelefon { get; set; } = "";
    public string TeslimatAdresi { get; set; } = "";

    public OrderStatus Durum { get; set; } = OrderStatus.Beklemede;
    public decimal AraToplam { get; set; }
    public decimal Indirim { get; set; }
    public decimal Kargo { get; set; }
    public decimal Toplam { get; set; }

    public int? CouponId { get; set; }
    public Coupon? Coupon { get; set; }

    public string? KargoTakipNo { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = new List<OrderStatusHistory>();
    public Payment? Payment { get; set; }

    /// <summary>FR-28: Kargolanmamış sipariş iptal edilebilir</summary>
    public bool IptalEdilebilir => Durum is OrderStatus.Beklemede or OrderStatus.Onaylandi or OrderStatus.Hazirlaniyor;
}

/// <summary>FR-22: Sipariş anındaki birim fiyat saklanır</summary>
public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public string UrunAdi { get; set; } = "";
    public int Adet { get; set; }
    public decimal BirimFiyat { get; set; }
    public decimal SatirToplami => Adet * BirimFiyat;
}

/// <summary>FR-30: Durum geçmişi</summary>
public class OrderStatusHistory
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public OrderStatus? EskiDurum { get; set; }
    public OrderStatus YeniDurum { get; set; }
    public string? Not { get; set; }
    public string IslemYapan { get; set; } = "";
    public DateTime Tarih { get; set; } = DateTime.Now;
}

/// <summary>FR-20: Ödeme simülasyonu</summary>
public class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public decimal Tutar { get; set; }
    public string Yontem { get; set; } = "Kredi Kartı (Simülasyon)";
    public string KartSon4 { get; set; } = "";
    public bool Basarili { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;
}

/// <summary>FR-41: Kupon / indirim kodu</summary>
public class Coupon
{
    public int Id { get; set; }
    public string Kod { get; set; } = "";
    public DiscountType IndirimTuru { get; set; }
    public decimal Deger { get; set; }
    public decimal MinSepetTutari { get; set; }
    public DateTime BaslangicTarihi { get; set; } = DateTime.Today;
    public DateTime BitisTarihi { get; set; } = DateTime.Today.AddMonths(1);
    public int KullanimLimiti { get; set; } = 100;
    public int KullanimSayisi { get; set; }
    public bool Aktif { get; set; } = true;
}