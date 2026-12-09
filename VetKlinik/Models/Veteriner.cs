using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Klinikte görev yapan veteriner hekim.
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    public string Soyad { get; set; } = string.Empty;

    // Örn: "Küçük Hayvan, Cerrahi"
    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Uzmanlik { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? Telefon { get; set; }

    // Veterinerin giriş yaptığı Identity hesabı (Veteriner rolündeki kullanıcı).
    // Kendi randevularını onaylarken "bu randevu benim mi?" kontrolü buna göre yapılır.
    public string? KullaniciId { get; set; }
    public ApplicationUser? Kullanici { get; set; }

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new List<MusaitlikSaati>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    public string AdSoyad => $"{Ad} {Soyad}";
}
