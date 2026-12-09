using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Tarih / Saat")]
    public DateTime BaslangicZamani { get; set; }

    // Süre ve ücret randevu anındaki değerleriyle saklanır;
    // hizmetin fiyatı sonradan değişse de eski randevu etkilenmez.
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    // Tamamlanan randevu için hekimin girdiği muayene notu
    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [StringLength(500)]
    [Display(Name = "Red Nedeni")]
    public string? RedNedeni { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    // Çakışma hesabında kullanılır: [Baslangic, Bitis)
    public DateTime BitisZamani => BaslangicZamani.AddMinutes(SureDakika);
}
