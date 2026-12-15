using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// GET  /api/randevular/uygun-saatler?hizmetId=2&tarih=2026-12-21 -> belirli tarihte, seçilen hizmet için uygun hekimler
// GET  /api/randevular            (giriş gerekli) -> üyenin kendi randevuları
// POST /api/randevular            (Üye)            -> 201 / 400 (çakışma nedeni ile)
// Kurallar RandevuServisi'nde: MVC sayfaları ve MCP araçları da aynı servisi kullanır.
[ApiController]
[Route("api/randevular")]
public class RandevularController : ControllerBase
{
    private readonly RandevuServisi _servis;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

    public RandevularController(RandevuServisi servis, ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi)
    {
        _servis = servis;
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    [HttpGet("uygun-saatler")]
    public async Task<ActionResult<List<UygunSaatDto>>> UygunSaatler([FromQuery] int hizmetId, [FromQuery] DateOnly tarih)
    {
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new { mesaj = "Geçmiş bir tarih seçilemez." });
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new { mesaj = $"{hizmetId} numaralı hizmet bulunamadı." });

        var sonuc = await _servis.UygunSaatleriGetirAsync(hizmetId, tarih);
        return sonuc
            .Select(v => new UygunSaatDto(v.VeterinerId, v.VeterinerAdi, v.Uzmanlik, v.Saatler.Select(s => s.ToString("HH:mm")).ToList()))
            .ToList();
    }

    [HttpGet]
    [Authorize(Roles = Roller.Uye)]
    public async Task<ActionResult<List<RandevuDto>>> Randevularim()
    {
        var liste = await _servis.UyeRandevulariAsync(_kullaniciYoneticisi.GetUserId(User)!);
        return liste.Select(r => new RandevuDto(r.Id, r.BaslangicZamani, r.SureDakika, r.Ucret,
            RandevuGorunum.Metin(r.Durum), r.EvcilHayvan!.Ad, r.Hizmet!.Ad, r.Veteriner!.AdSoyad)).ToList();
    }

    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto dto)
    {
        var (randevu, hatalar) = await _servis.OlusturAsync(
            _kullaniciYoneticisi.GetUserId(User)!, dto.EvcilHayvanId, dto.VeterinerId, dto.HizmetId, dto.BaslangicZamani);

        if (randevu == null)
            return BadRequest(new { mesaj = "Randevu oluşturulamadı.", hatalar });   // 400 + neden

        await _db.Entry(randevu).Reference(r => r.EvcilHayvan).LoadAsync();
        await _db.Entry(randevu).Reference(r => r.Hizmet).LoadAsync();
        await _db.Entry(randevu).Reference(r => r.Veteriner).LoadAsync();

        var sonuc = new RandevuDto(randevu.Id, randevu.BaslangicZamani, randevu.SureDakika, randevu.Ucret,
            RandevuGorunum.Metin(randevu.Durum), randevu.EvcilHayvan!.Ad, randevu.Hizmet!.Ad, randevu.Veteriner!.AdSoyad);
        return Created($"/api/randevular/{randevu.Id}", sonuc);   // 201
    }
}
