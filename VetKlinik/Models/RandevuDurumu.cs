namespace VetKlinik.Models;

// Randevu "Bekliyor" olarak oluşur; Admin veya ilgili veteriner onaylar/reddeder.
public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3,
    IptalEdildi = 4
}
