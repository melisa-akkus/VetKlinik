using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Altyapi;

// MCP ucu (/mcp) için kimlik doğrulama.
// Yapay zekâ istemcisi (Claude Desktop, MCP Inspector) tarayıcı çerezi kullanamaz; bu yüzden her kullanıcı
// "MCP Anahtarım" sayfasından kişisel bir anahtar üretir ve istemci her istekte
//     Authorization: Bearer <anahtar>
// başlığını gönderir. Bu sınıf anahtardan kullanıcıyı bulur ve rolleriyle birlikte oturum açtırır.
// Anahtarın kendisi değil SHA-256 özeti (hash) saklanır; veritabanı sızsa bile anahtar ele geçmez.
public class McpAnahtarKimlikDogrulama : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpAnahtar";
    public const string SaglayiciAdi = "VetKlinik";
    public const string TokenAdi = "McpAnahtarOzeti";

    private readonly ApplicationDbContext _db;
    private readonly SignInManager<ApplicationUser> _girisYoneticisi;

    public McpAnahtarKimlikDogrulama(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, ApplicationDbContext db, SignInManager<ApplicationUser> girisYoneticisi)
        : base(options, logger, encoder)
    {
        _db = db;
        _girisYoneticisi = girisYoneticisi;
    }

    public static string Ozet(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Anahtar iki yoldan gelebilir:
        //  1) Authorization: Bearer <anahtar> başlığı (önerilen)
        //  2) /mcp?anahtar=<anahtar> adres parametresi (başlık eklenemeyen istemciler için, sadece yerel test)
        string? anahtar = null;
        var baslik = Request.Headers.Authorization.ToString();
        if (baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            anahtar = baslik["Bearer ".Length..].Trim();
        else if (Request.Query.TryGetValue("anahtar", out var parametre))
            anahtar = parametre.ToString().Trim();

        if (string.IsNullOrEmpty(anahtar))
            return AuthenticateResult.NoResult();

        var ozet = Ozet(anahtar);

        // Identity'nin hazır AspNetUserTokens tablosunda anahtar özetini ara
        var kayit = await _db.UserTokens.FirstOrDefaultAsync(t =>
            t.LoginProvider == SaglayiciAdi && t.Name == TokenAdi && t.Value == ozet);
        if (kayit == null)
            return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");

        var kullanici = await _girisYoneticisi.UserManager.FindByIdAsync(kayit.UserId);
        if (kullanici == null)
            return AuthenticateResult.Fail("Kullanıcı bulunamadı.");

        // Kullanıcının rolleri dahil kimlik bilgisini oluştur
        var principal = await _girisYoneticisi.CreateUserPrincipalAsync(kullanici);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SemaAdi));
    }
}
