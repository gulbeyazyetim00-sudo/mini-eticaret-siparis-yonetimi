using ETicaret.Business;
using ETicaret.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETicaret.Web.Controllers;

/// <summary>FR-43: Favoriler / istek listesi</summary>
[Authorize(Roles = Roles.Musteri)]
public class FavoriController : BaseController
{
    private readonly IFavoriteService _favorites;
    public FavoriController(IFavoriteService favorites) => _favorites = favorites;

    public async Task<IActionResult> Index() => View(await _favorites.GetAllAsync(UserId));

    /// <summary>Kalp butonu: favorideyse çıkarır, değilse ekler</summary>
    [HttpPost]
    public async Task<IActionResult> Degistir(int productId, string? returnUrl)
    {
        Bildir(await _favorites.ToggleAsync(UserId, productId));
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }
}