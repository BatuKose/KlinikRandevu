using Entities.Data_Transfer_Objects.HastaPanel;
using Entities.Data_Transfer_Objects.Muayene;
using Entities.Data_Transfer_Objects.MuayeneDegerlendirme;
using Entities.Data_Transfer_Objects.Parametre;

namespace Services.Contracts
{
    public interface IHastaPanelService
    {
        Task<HastaPanelProfilDTO> ProfilGetirAsync();
        Task<HastaPanelProfilDTO> KlinikKaydiOlusturAsync(HastaPanelKlinikKaydiDTO model);
        Task<List<HastaPanelRandevuSecenekDTO>> RandevuSecenekleriGetirAsync();
        Task<List<RandevuSlotDTO>> MusaitSlotlariGetirAsync(int doktorNo, int polNo, DateTime tarih);
        Task<List<HastaPanelRandevuDTO>> RandevularimGetirAsync();
        Task RandevuAlAsync(HastaPanelRandevuAlDTO model);
        Task<List<RandevuIptalNedeniListeDTO>> IptalNedenleriGetirAsync();
        Task RandevuIptalAsync(int randevuId, HastaPanelRandevuIptalDTO model,bool personelMi);
        Task<List<HastaPanelMuayeneDTO>> MuayenelerimGetirAsync();
        Task<HastaPanelMuayeneDetayDTO> MuayeneDetayGetirAsync(int muayeneId);
        Task<double> OdemeYapAsync(int muayeneId);
        Task<List<HastaTaahütnameListeDTO>> TaahutnamelerimGetirAsync();
        Task<List<MuayeneDegerlendirilmesiYapilacaklariGetirDTO>> DegerlendirilecekMuayenelerGetirAsync();
        Task MuayeneDegerlendirAsync(MuayeneDegerlendirmeEkleDTO model);
        Task<List<MuayeneDegerlendirmeListeDTO>> DegerlendirmelerimGetirAsync();
        Task MuayeneDegerlendirmeGuncelleAsync(int degerlendirmeId, MuayeneDegerlendirmeGuncelleDTO model);
    }
}
