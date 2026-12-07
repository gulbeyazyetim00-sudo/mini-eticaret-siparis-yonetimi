namespace ETicaret.Common;

/// <summary>FR-24: Sipariş durumları</summary>
public enum OrderStatus
{
    Beklemede = 0,
    Onaylandi = 1,
    Hazirlaniyor = 2,
    Kargolandi = 3,
    TeslimEdildi = 4,
    Iptal = 5,
    IadeTalebi = 6,
    IadeEdildi = 7
}

/// <summary>FR-32: Stok hareket türleri</summary>
public enum StockMovementType
{
    Giris = 0,
    Satis = 1,
    Iptal = 2,
    Iade = 3,
    Duzeltme = 4
}

/// <summary>FR-41: Kupon indirim türü</summary>
public enum DiscountType
{
    Yuzde = 0,
    Tutar = 1
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Personel = "Personel";
    public const string Musteri = "Musteri";
    public const string AdminVePersonel = Admin + "," + Personel;
}

public static class OrderStatusText
{
    public static string ToText(this OrderStatus s) => s switch
    {
        OrderStatus.Beklemede => "Beklemede",
        OrderStatus.Onaylandi => "Onaylandı",
        OrderStatus.Hazirlaniyor => "Hazırlanıyor",
        OrderStatus.Kargolandi => "Kargolandı",
        OrderStatus.TeslimEdildi => "Teslim Edildi",
        OrderStatus.Iptal => "İptal",
        OrderStatus.IadeTalebi => "İade Talebi",
        OrderStatus.IadeEdildi => "İade Edildi",
        _ => s.ToString()
    };

    public static string BadgeClass(this OrderStatus s) => s switch
    {
        OrderStatus.Beklemede => "bg-secondary",
        OrderStatus.Onaylandi => "bg-info text-dark",
        OrderStatus.Hazirlaniyor => "bg-warning text-dark",
        OrderStatus.Kargolandi => "bg-primary",
        OrderStatus.TeslimEdildi => "bg-success",
        OrderStatus.Iptal => "bg-danger",
        OrderStatus.IadeTalebi => "bg-warning text-dark",
        OrderStatus.IadeEdildi => "bg-dark",
        _ => "bg-secondary"
    };
}
