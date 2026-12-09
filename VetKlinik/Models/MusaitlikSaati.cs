using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Veterinerin haftanın belirli bir gününde çalıştığı saat aralığı.
// Örn: Pazartesi 09:00 - 17:00. Randevular yalnızca bu aralıklara alınabilir.
public class MusaitlikSaati
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly BitisSaati { get; set; }
}
