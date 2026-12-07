using ETicaret.Business;
using ETicaret.Data.Entities;
using ETicaret.Web.Infrastructure;
using ETicaret.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ETicaret.Web.Controllers;

/// <summary>Kayıt, giriş/çıkış, şifre sıfırlama, profil ve adresler (FR-01..06, FR-35)</summary>
public class HesapController : BaseController
{
    private readonly UserManager<AppUser> _users;
    private readonly SignInManager<AppUser> _signIn;
    private readonly IEmailService _email;
    private readonly IAddressService _addresses;

    public HesapController(UserManager<AppUser> users, SignInManager<AppUser> signIn, IEmailService email, IAddressService addresses)
    {
        _users = users;
        _signIn = signIn;
        _email = email;
        _addresses = addresses;
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null) => View(new GirisViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Giris(GirisViewModel m)
    {
        if (!ModelState.IsValid) return View(m);

        var user = await _users.FindByEmailAsync(m.Email);
        if (user != null && !user.Aktif)
        {
            ModelState.AddModelError("", "Hesabınız pasif durumda. Lütfen yöneticiyle iletişime geçin.");
            return View(m);
        }

        // NFR-07: lockoutOnFailure = true → 5 hatalı denemede 15 dk kilit
        var r = await _signIn.PasswordSignInAsync(m.Email, m.Sifre, m.BeniHatirla, lockoutOnFailure: true);
        if (r.IsLockedOut)
        {
            ModelState.AddModelError("", "Çok fazla hatalı deneme. Hesabınız 15 dakika kilitlendi.");
            return View(m);
        }
        if (!r.Succeeded)
        {
            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(m);
        }

        if (!string.IsNullOrEmpty(m.ReturnUrl) && Url.IsLocalUrl(m.ReturnUrl)) return Redirect(m.ReturnUrl);
        if (await _users.IsInRoleAsync(user!, Roles.Admin) || await _users.IsInRoleAsync(user!, Roles.Personel))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Kayit() => View(new KayitViewModel());

    [HttpPost]
    public async Task<IActionResult> Kayit(KayitViewModel m)
    {
        if (!ModelState.IsValid) return View(m);
        var user = new AppUser { UserName = m.Email, Email = m.Email, Ad = m.Ad.Trim(), Soyad = m.Soyad.Trim() };
        var r = await _users.CreateAsync(user, m.Sifre);
        if (!r.Succeeded)
        {
            foreach (var e in r.Errors) ModelState.AddModelError("", e.Description);
            return View(m);
        }
        await _users.AddToRoleAsync(user, Roles.Musteri);
        await _signIn.SignInAsync(user, isPersistent: false);
        await _email.SendAsync(user.Email!, "Hoş geldiniz", $"<p>Merhaba {user.Ad}, Mini E-ticaret'e hoş geldiniz! İlk siparişinizde <b>HOSGELDIN10</b> kodu ile %10 indirim.</p>");
        Basari("Kaydınız tamamlandı, hoş geldiniz!");
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Cikis()
    {
        await _signIn.SignOutAsync();
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    // ---- FR-03: Şifre sıfırlama ----
    [HttpGet]
    public IActionResult SifremiUnuttum() => View(new SifreUnuttumViewModel());

    [HttpPost]
    public async Task<IActionResult> SifremiUnuttum(SifreUnuttumViewModel m)
    {
        if (!ModelState.IsValid) return View(m);
        var user = await _users.FindByEmailAsync(m.Email);
        if (user != null)
        {
            var token = await _users.GeneratePasswordResetTokenAsync(user);
            var link = Url.Action(nameof(SifreSifirla), "Hesap", new { email = m.Email, token }, Request.Scheme);
            await _email.SendAsync(m.Email, "Şifre sıfırlama", $"<p>Şifrenizi sıfırlamak için <a href='{link}'>buraya tıklayın</a>.</p>");
        }
        // Kullanıcının var olup olmadığını belli etmemek için her durumda aynı mesaj
        Basari("Hesap kayıtlıysa şifre sıfırlama bağlantısı e-posta adresinize gönderildi.");
        return RedirectToAction(nameof(Giris));
    }

    [HttpGet]
    public IActionResult SifreSifirla(string email, string token) => View(new SifreSifirlaViewModel { Email = email, Token = token });

    [HttpPost]
    public async Task<IActionResult> SifreSifirla(SifreSifirlaViewModel m)
    {
        if (!ModelState.IsValid) return View(m);
        var user = await _users.FindByEmailAsync(m.Email);
        if (user == null) { Hata("Bağlantı geçersiz."); return RedirectToAction(nameof(Giris)); }
        var r = await _users.ResetPasswordAsync(user, m.Token, m.Sifre);
        if (!r.Succeeded)
        {
            foreach (var e in r.Errors) ModelState.AddModelError("", e.Description);
            return View(m);
        }
        Basari("Şifreniz değiştirildi, giriş yapabilirsiniz.");
        return RedirectToAction(nameof(Giris));
    }

    // ---- FR-06 / FR-35: Profil ve adresler ----
    [Authorize, HttpGet]
    public async Task<IActionResult> Profil()
    {
        var u = await _users.GetUserAsync(User);
        return View(new ProfilViewModel { Ad = u!.Ad, Soyad = u.Soyad, Telefon = u.PhoneNumber, Email = u.Email!, Adresler = await _addresses.GetAllAsync(u.Id) });
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Profil(ProfilViewModel m)
    {
        var u = await _users.GetUserAsync(User);
        if (!ModelState.IsValid)
        {
            m.Email = u!.Email!;
            m.Adresler = await _addresses.GetAllAsync(u.Id);
            return View(m);
        }
        u!.Ad = m.Ad.Trim();
        u.Soyad = m.Soyad.Trim();
        u.PhoneNumber = m.Telefon;
        await _users.UpdateAsync(u);
        await _signIn.RefreshSignInAsync(u);
        Basari("Profiliniz güncellendi.");
        return RedirectToAction(nameof(Profil));
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> SifreDegistir(SifreDegistirViewModel m)
    {
        var u = await _users.GetUserAsync(User);
        var r = await _users.ChangePasswordAsync(u!, m.MevcutSifre, m.YeniSifre);
        if (r.Succeeded)
        {
            await _signIn.RefreshSignInAsync(u!);
            Basari("Şifreniz değiştirildi.");
        }
        else Hata(string.Join(" ", r.Errors.Select(e => e.Description)));
        return RedirectToAction(nameof(Profil));
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> AdresEkle(Address a, string? returnUrl)
    {
        a.Id = 0;
        a.UserId = UserId;
        Bildir(await _addresses.AddAsync(a));
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Profil));
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> AdresSil(int id)
    {
        Bildir(await _addresses.DeleteAsync(UserId, id));
        return RedirectToAction(nameof(Profil));
    }

    public IActionResult YetkisizErisim() => View();
}
