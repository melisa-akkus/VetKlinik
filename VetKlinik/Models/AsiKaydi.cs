using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Evcil hayvana yapılan aşı ve bir sonraki doz tarihi.
public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapildigiTarih { get; set; }

    [Display(Name = "Sonraki Doz")]
    public DateOnly? SonrakiDozTarihi { get; set; }
}
