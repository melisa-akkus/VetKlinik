using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Hayvan sahibine (Üye) ait evcil hayvan. Bir üyenin birden fazla hayvanı olabilir.
public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    // Örn: Kedi, Köpek, Kuş
    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 arasında olmalı.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    // İsteğe bağlı fotoğraf (wwwroot/uploads altındaki dosya yolu)
    [StringLength(260)]
    public string? FotografYolu { get; set; }

    // Sahip: hangi üyeye ait? Yetki kontrolü bu alanla yapılır.
    [Required]
    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
