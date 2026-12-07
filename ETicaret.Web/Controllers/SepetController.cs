using ETicaret.Business;
using ETicaret.Data.Entities;
using ETicaret.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETicaret.Web.Controllers;

/// <summary>Sepet işlemleri (FR-15..18) ve kupon uygulama (FR-41)</summary>
[Authorize(Roles = Roles.Musteri)]
public class SepetController : BaseController
{
    public const string KuponSessionKey = "KuponKodu";
    private readonly ICartService _cart;

    public SepetController(ICartService cart) => _cart = cart;

    private string? Kupon => HttpContext.Session.GetString(KuponSessionKey);

    public async Task<IActionResult> Index()
    {
        var s = await _cart.GetSummaryAsync(UserId, Kupon);
        if (!string.IsNullOrEmpty(Kupon) && !s.Kupon.Gecerli)
        {
            // Sepet değişince kupon şartı bozulduysa kullanıcıya bildir
            ViewBag.KuponUyari = s.Kupon.Mesaj;
        }
        return View(s);
    }

    [HttpPost]
    public async Task<IActionResult> Ekle(int productId, int adet = 1, string? returnUrl = null)
    {
        Bildir(await _cart.AddAsync(UserId, productId, adet));
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Guncelle(int id, int adet)
    {
        var r = await _cart.UpdateAsync(UserId, id, adet);
        if (!r.Ok) Hata(r.Mesaj);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        await _cart.RemoveAsync(UserId, id);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> KuponUygula(string kod)
    {
        var s = await _cart.GetSummaryAsync(UserId, kod);
        if (s.Kupon.Gecerli)
        {
            HttpContext.Session.SetString(KuponSessionKey, s.Kupon.Coupon!.Kod);
            Basari(s.Kupon.Mesaj);
        }
        else Hata(string.IsNullOrEmpty(s.Kupon.Mesaj) ? "Kupon kodu girin." : s.Kupon.Mesaj);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult KuponKaldir()
    {
        HttpContext.Session.Remove(KuponSessionKey);
        return RedirectToAction(nameof(Index));
    }
}
