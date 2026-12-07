using System.Security.Claims;
using ETicaret.Business;
using ETicaret.Data.Entities;
using Microsoft.AspNetCore.Mvc;

namespace ETicaret.Web.ViewComponents;

/// <summary>Menüdeki sepet rozeti</summary>
public class SepetSayaciViewComponent : ViewComponent
{
    private readonly ICartService _cart;
    public SepetSayaciViewComponent(ICartService cart) => _cart = cart;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var adet = 0;
        if (UserClaimsPrincipal.IsInRole(Roles.Musteri))
            adet = await _cart.CountAsync(UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return View(adet);
    }
}
