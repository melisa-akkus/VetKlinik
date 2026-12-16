using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using VetKlinik.Altyapi;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üye olma, giriş ve çıkış işlemleri.
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;
    private readonly SignInManager<ApplicationUser> _girisYoneticisi;

    public AccountController(UserManager<ApplicationUser> kullaniciYoneticisi,
                             SignInManager<ApplicationUser> girisYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        // Sunucu tarafı doğrulama
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            Ad = model.Ad,
            Soyad = model.Soyad,
            PhoneNumber = model.Telefon
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);
        if (sonuc.Succeeded)
        {
            // Kayıt olan herkes "Üye" (hayvan sahibi) rolüyle başlar.
            await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Uye);
            await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        foreach (var hata in sonuc.Errors)
            ModelState.AddModelError(string.Empty, hata.Description);
        return View(model);
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await _girisYoneticisi.PasswordSignInAsync(
            model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

        if (sonuc.Succeeded)
        {
            // Açık yönlendirme saldırısını önlemek için sadece yerel adreslere dön.
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // ---- MCP anahtarı: yapay zekâ asistanının bu hesap adına araç çağırabilmesi için ----

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> McpAnahtari()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        ViewBag.AnahtarVar = await _kullaniciYoneticisi.GetAuthenticationTokenAsync(
            kullanici!, McpAnahtarKimlikDogrulama.SaglayiciAdi, McpAnahtarKimlikDogrulama.TokenAdi) != null;
        return View();
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> McpAnahtariOlustur()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);

        // Rastgele, tahmin edilemez anahtar üret; veritabanına sadece özetini (hash) kaydet
        var anahtar = "vk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        await _kullaniciYoneticisi.SetAuthenticationTokenAsync(kullanici!,
            McpAnahtarKimlikDogrulama.SaglayiciAdi, McpAnahtarKimlikDogrulama.TokenAdi,
            McpAnahtarKimlikDogrulama.Ozet(anahtar));

        // Anahtar sadece bir kez gösterilir
        ViewBag.AnahtarVar = true;
        ViewBag.YeniAnahtar = anahtar;
        return View("McpAnahtari");
    }

    public IActionResult AccessDenied() => View();
}
