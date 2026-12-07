using ETicaret.Business;
using ETicaret.Data.Entities;
using ETicaret.Web.Infrastructure;
using ETicaret.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETicaret.Web.Controllers;

/// <summary>Ödeme, sipariş oluşturma ve "Siparişlerim" (FR-19..30), yorum (FR-42)</summary>
[Authorize(Roles = Roles.Musteri)]
public class SiparisController : BaseController
{
    private readonly IOrderService _orders;
    private readonly ICartService _cart;
    private readonly IAddressService _addresses;
    private readonly IReviewService _reviews;

    public SiparisController(IOrderService orders, ICartService cart, IAddressService addresses, IReviewService reviews)
    {
        _orders = orders;
        _cart = cart;
        _addresses = addresses;
        _reviews = reviews;
    }

    private string? Kupon => HttpContext.Session.GetString(SepetController.KuponSessionKey);

    [HttpGet]
    public async Task<IActionResult> Odeme()
    {
        var sepet = await _cart.GetSummaryAsync(UserId, Kupon);
        if (sepet.Bos) { Hata("Sepetiniz boş."); return RedirectToAction("Index", "Sepet"); }
        var adresler = await _addresses.GetAllAsync(UserId);
        return View(new OdemeViewModel
        {
            Sepet = sepet,
            Adresler = adresler,
            Istek = new CheckoutRequest { AddressId = adresler.FirstOrDefault()?.Id ?? 0 }
        });
    }

    [HttpPost]
    public async Task<IActionResult> Odeme([Bind(Prefix = "Istek")] CheckoutRequest istek)
    {
        istek.KuponKodu = Kupon;
        var r = await _orders.PlaceOrderAsync(UserId, istek);
        if (!r.Ok)
        {
            Hata(r.Mesaj);
            return RedirectToAction(nameof(Odeme));
        }
        HttpContext.Session.Remove(SepetController.KuponSessionKey);
        return RedirectToAction(nameof(Tamamlandi), new { id = r.Data!.Id });
    }

    public async Task<IActionResult> Tamamlandi(int id)
    {
        var o = await _orders.GetDetailAsync(id, UserId);
        if (o == null) return NotFound();
        return View(o);
    }

    public async Task<IActionResult> Index() => View(await _orders.GetMyOrdersAsync(UserId));

    public async Task<IActionResult> Detay(int id)
    {
        var o = await _orders.GetDetailAsync(id, UserId);
        if (o == null) return NotFound();
        return View(o);
    }

    [HttpPost]
    public async Task<IActionResult> Iptal(int id)
    {
        Bildir(await _orders.CancelByCustomerAsync(UserId, id));
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> IadeTalebi(int id, string? sebep)
    {
        Bildir(await _orders.RequestReturnAsync(UserId, id, sebep));
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> YorumEkle(int productId, int puan, string yorum)
    {
        Bildir(await _reviews.AddAsync(UserId, productId, puan, yorum));
        return Redirect($"/urun/{productId}#yorumlar");
    }
}
