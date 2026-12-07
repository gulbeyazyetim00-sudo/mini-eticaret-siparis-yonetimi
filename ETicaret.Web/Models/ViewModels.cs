using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using ETicaret.Business;
using ETicaret.Data.Entities;

namespace ETicaret.Web.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}

public class VitrinViewModel
{
    public ProductFilter Filtre { get; set; } = new();
    public PagedResult<ProductCardDto> Sonuc { get; set; } = new();
    public List<Category> Kategoriler { get; set; } = new();
    public HashSet<int> Favoriler { get; set; } = new();
}

public class UrunDetayViewModel
{
    public Product Urun { get; set; } = null!;
    public List<Review> Yorumlar { get; set; } = new();
    public double OrtalamaPuan => Yorumlar.Count == 0 ? 0 : Yorumlar.Average(r => r.Puan);
    public List<RecommendationDto> Oneriler { get; set; } = new();
    public bool YorumYapabilir { get; set; }
    public bool GirisYapmis { get; set; }
    public bool Favoride { get; set; }
}

public class GirisViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress(ErrorMessage = "Geçerli bir e-posta girin."), Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur."), DataType(DataType.Password), Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }

    public string? ReturnUrl { get; set; }
}

public class KayitViewModel
{
    [Required(ErrorMessage = "Ad zorunludur."), StringLength(50), Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Soyad zorunludur."), StringLength(50), Display(Name = "Soyad")]
    public string Soyad { get; set; } = "";

    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress(ErrorMessage = "Geçerli bir e-posta girin."), Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur."), DataType(DataType.Password), Display(Name = "Şifre")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$", ErrorMessage = "Şifre en az 8 karakter olmalı; büyük harf, küçük harf ve rakam içermelidir.")]
    public string Sifre { get; set; } = "";

    [Required(ErrorMessage = "Şifre tekrarı zorunludur."), DataType(DataType.Password), Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor."), Display(Name = "Şifre (tekrar)")]
    public string SifreTekrar { get; set; } = "";
}

public class SifreUnuttumViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress(ErrorMessage = "Geçerli bir e-posta girin."), Display(Name = "E-posta")]
    public string Email { get; set; } = "";
}

public class SifreSifirlaViewModel
{
    public string Email { get; set; } = "";
    public string Token { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur."), DataType(DataType.Password), Display(Name = "Yeni şifre")]
    public string Sifre { get; set; } = "";

    [Required(ErrorMessage = "Şifre tekrarı zorunludur."), DataType(DataType.Password), Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor."), Display(Name = "Yeni şifre (tekrar)")]
    public string SifreTekrar { get; set; } = "";
}

public class ProfilViewModel
{
    [Required(ErrorMessage = "Ad zorunludur."), Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Soyad zorunludur."), Display(Name = "Soyad")]
    public string Soyad { get; set; } = "";

    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [ValidateNever] public string Email { get; set; } = "";
    [ValidateNever] public List<Address> Adresler { get; set; } = new();
}

public class SifreDegistirViewModel
{
    [Required(ErrorMessage = "Mevcut şifre zorunludur."), DataType(DataType.Password)]
    public string MevcutSifre { get; set; } = "";

    [Required(ErrorMessage = "Yeni şifre zorunludur."), DataType(DataType.Password)]
    public string YeniSifre { get; set; } = "";
}

public class OdemeViewModel
{
    public CartSummary Sepet { get; set; } = new();
    public List<Address> Adresler { get; set; } = new();
    public CheckoutRequest Istek { get; set; } = new();
    public Address YeniAdres { get; set; } = new();
}

public class SiparisDetayViewModel
{
    public Order Siparis { get; set; } = null!;
    public IReadOnlyList<OrderStatus> SonrakiDurumlar { get; set; } = Array.Empty<OrderStatus>();
}

public class UrunFormViewModel
{
    public Product Urun { get; set; } = new();
    public List<Category> Kategoriler { get; set; } = new();
}

public class RaporViewModel
{
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public List<SalesReportRow> Gunluk { get; set; } = new();
    public List<ProductSalesRow> Urunler { get; set; } = new();
}

public class KullaniciSatiri
{
    public AppUser User { get; set; } = null!;
    public string Rol { get; set; } = "";
    public bool Kilitli { get; set; }
}

public class PersonelFormViewModel
{
    [Required(ErrorMessage = "Ad zorunludur.")] public string Ad { get; set; } = "";
    [Required(ErrorMessage = "Soyad zorunludur.")] public string Soyad { get; set; } = "";
    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress] public string Email { get; set; } = "";
    [Required(ErrorMessage = "Şifre zorunludur.")] public string Sifre { get; set; } = "";
    public string Rol { get; set; } = Roles.Personel;
}

public record Sayfalama(int Page, int TotalPages);