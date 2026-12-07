using System.Diagnostics;
using System.Net;
using ETicaret.Business;
using ETicaret.Web.Infrastructure;
using ETicaret.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace ETicaret.Web.Controllers;

/// <summary>Vitrin, arama ve ürün detayı (FR-11..14, FR-40, FR-42)</summary>
public class HomeController : BaseController
{
    private readonly IProductService _products;
    private readonly ICategoryService _categories;
    private readonly IReviewService _reviews;
    private readonly IRecommendationService _recommend;
    private readonly IFavoriteService _favorites;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<HomeController> _log;

    public HomeController(IProductService products, ICategoryService categories, IReviewService reviews,
        IRecommendationService recommend, IFavoriteService favorites, IWebHostEnvironment env, ILogger<HomeController> log)
    {
        _favorites = favorites;
        _env = env;
        _products = products;
        _categories = categories;
        _reviews = reviews;
        _recommend = recommend;
        _log = log;
    }

    public async Task<IActionResult> Index([FromQuery] ProductFilter filtre)
    {
        filtre.StokDurumu = null; // vitrinde stok filtresi yok
        return View(new VitrinViewModel
        {
            Filtre = filtre,
            Sonuc = await _products.SearchAsync(filtre),
            Kategoriler = await _categories.GetAllAsync(),
            Favoriler = User.IsInRole(Roles.Musteri) ? await _favorites.GetIdsAsync(UserId) : new()
        });
    }

    [Route("urun/{id:int}")]
    public async Task<IActionResult> Urun(int id)
    {
        var urun = await _products.GetAsync(id);
        if (urun == null) return NotFound();

        var girisli = User.Identity?.IsAuthenticated == true;
        return View(new UrunDetayViewModel
        {
            Urun = urun,
            Yorumlar = await _reviews.GetForProductAsync(id),
            Oneriler = await _recommend.FrequentlyBoughtTogetherAsync(id),
            GirisYapmis = girisli,
            YorumYapabilir = girisli && await _reviews.FindReviewableItemAsync(UserId, id) != null,
            Favoride = User.IsInRole(Roles.Musteri) && (await _favorites.GetIdsAsync(UserId)).Contains(id)
        });
    }

    /// <summary>
    /// Ürün görseli: wwwroot/img/urunler/ klasöründe ürünün stok koduyla (ör. MDA-001.jpg) bir fotoğraf varsa onu döndürür;
    /// yoksa kategori renginde otomatik SVG görsel üretir.
    /// </summary>
    [ResponseCache(Duration = 600)]
    public async Task<IActionResult> UrunGorsel(int id)
    {
        var p = await _products.GetAsync(id, sadeceAktif: false);
        if (p != null)
        {
            var klasor = Path.Combine(_env.WebRootPath, "img", "urunler");
            foreach (var (uzanti, tur) in new[] { (".jpg", "image/jpeg"), (".jpeg", "image/jpeg"), (".png", "image/png"), (".webp", "image/webp") })
            {
                var dosya = Path.Combine(klasor, p.SKU + uzanti);
                if (System.IO.File.Exists(dosya)) return PhysicalFile(dosya, tur);
            }
        }
        var ad = p?.Ad ?? "Ürün";
        var renkler = new[] { ("#e0ecff", "#2f5bd3"), ("#e3f6ec", "#1f8a5b"), ("#fff1e0", "#c46a10"), ("#f3e8ff", "#7a3fc4"), ("#ffe4e8", "#c4324b"), ("#e6f7f8", "#13808a") };
        var (bg, fg) = renkler[(p?.KategoriId ?? 0) % renkler.Length];
        var harfler = string.Concat(ad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => char.IsLetter(w[0])).Take(2).Select(w => char.ToUpper(w[0])));
        var satirlar = SatirlaraBol(ad, 22).Take(3).ToList();
        var metin = string.Join("", satirlar.Select((s, i) =>
            $"<text x='200' y='{292 + i * 26}' text-anchor='middle' font-family='Segoe UI,Arial' font-size='20' fill='{fg}'>{WebUtility.HtmlEncode(s)}</text>"));
        var svg = $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 400 400'><rect width='400' height='400' fill='{bg}'/>" +
                  $"<circle cx='200' cy='170' r='82' fill='{fg}' opacity='0.12'/>" +
                  $"<text x='200' y='196' text-anchor='middle' font-family='Segoe UI,Arial' font-weight='700' font-size='72' fill='{fg}'>{harfler}</text>{metin}</svg>";
        return Content(svg, "image/svg+xml");
    }

    private static IEnumerable<string> SatirlaraBol(string s, int max)
    {
        var satir = "";
        foreach (var w in s.Split(' '))
        {
            if ((satir + " " + w).Trim().Length > max && satir.Length > 0) { yield return satir; satir = w; }
            else satir = (satir + " " + w).Trim();
        }
        if (satir.Length > 0) yield return satir;
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var id = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        _log.LogError("Beklenmeyen hata. RequestId: {Id}", id); // NFR-14
        return View(new ErrorViewModel { RequestId = id });
    }

    public IActionResult Durum(int id)
    {
        ViewBag.Kod = id;
        return View();
    }
}