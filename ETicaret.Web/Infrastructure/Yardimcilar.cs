using System.Security.Claims;
using ETicaret.Business;
using ETicaret.Data.Entities;
using Microsoft.AspNetCore.Mvc;

namespace ETicaret.Web.Infrastructure;

/// <summary>Tüm controller'ların ortak yardımcıları</summary>
public abstract class BaseController : Controller
{
    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    protected void Bildir(Result r)
    {
        if (r.Ok) Basari(r.Mesaj);
        else Hata(r.Mesaj);
    }

    protected void Basari(string mesaj) => TempData["Basari"] = mesaj;
    protected void Hata(string mesaj) => TempData["Hata"] = mesaj;
}

public static class GorunumYardimcilari
{
    /// <summary>Görseli olmayan ürün için otomatik SVG görsel</summary>
    public static string Gorsel(this Product p) =>
        string.IsNullOrEmpty(p.GorselUrl) ? $"/Home/UrunGorsel/{p.Id}" : p.GorselUrl;

    public static string TL(this decimal tutar) => $"{tutar:N2} ₺";

    public static string Yildizlar(double puan)
    {
        var tam = (int)Math.Round(puan);
        return new string('★', tam) + new string('☆', 5 - tam);
    }
}
