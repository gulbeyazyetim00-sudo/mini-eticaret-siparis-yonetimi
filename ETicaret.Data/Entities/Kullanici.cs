using Microsoft.AspNetCore.Identity;

namespace ETicaret.Data.Entities;

/// <summary>Users tablosu (ASP.NET Core Identity üzerine kurulu). Şifre PasswordHash alanında hash'li tutulur (NFR-05).</summary>
public class AppUser : IdentityUser
{
    public string Ad { get; set; } = "";
    public string Soyad { get; set; } = "";
    public bool Aktif { get; set; } = true;
    public DateTime KayitTarihi { get; set; } = DateTime.Now;

    public string AdSoyad => $"{Ad} {Soyad}";

    public ICollection<Address> Addresses { get; set; } = new List<Address>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}

/// <summary>FR-35: Müşterinin teslimat adresleri</summary>
public class Address
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public AppUser? User { get; set; }
    public string Baslik { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Il { get; set; } = "";
    public string Ilce { get; set; } = "";
    public string AcikAdres { get; set; } = "";

    public string TekSatir => $"{AcikAdres}, {Ilce}/{Il}";
}

/// <summary>NFR-24: Kritik işlemlerin kim/ne zaman/eski-yeni değer logu</summary>
public class AuditLog
{
    public int Id { get; set; }
    public string? UserId { get; set; }
    public string KullaniciAdi { get; set; } = "";
    public string Islem { get; set; } = "";
    public string Tablo { get; set; } = "";
    public string KayitId { get; set; } = "";
    public string? EskiDeger { get; set; }
    public string? YeniDeger { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;
}
