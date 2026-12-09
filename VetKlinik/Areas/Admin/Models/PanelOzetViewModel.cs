namespace VetKlinik.Areas.Admin.Models;

// Admin panelinin ana sayfasındaki sayaçlar
public class PanelOzetViewModel
{
    public int HizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int UyeSayisi { get; set; }
    public int EvcilHayvanSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }
    public int BugunkuRandevuSayisi { get; set; }
}
