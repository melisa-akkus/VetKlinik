using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Services;

namespace VetKlinik.ViewModels;

// Randevu alma sayfası: 1) hayvan + hizmet + tarih seç, 2) uygun saatlerden birini seç
public class RandevuAlViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçin.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    // Elle saat girerek randevu almak için (uygun değilse sistem uyarır)
    public int? VeterinerId { get; set; }
    public TimeOnly? Saat { get; set; }

    public List<SelectListItem> Hayvanlar { get; set; } = new();
    public List<SelectListItem> Hizmetler { get; set; } = new();
    public List<SelectListItem> TumVeterinerler { get; set; } = new();
    public List<VeterinerUygunSaatleri>? UygunSaatler { get; set; }
}
