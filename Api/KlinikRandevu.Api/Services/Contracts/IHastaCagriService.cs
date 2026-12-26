using Entities.Data_Transfer_Objects.HastaCagri;

namespace Services.Contracts
{
    public interface IHastaCagriService
    {
        Task<HastaCagriEkranDTO> HastaCagir(int muayeneId);
        Task<HastaCagriEkranDTO> GelmediIsaretle(int muayeneId);
        Task<List<HastaCagriDurumDTO>> DurumlariGetir(int polNo, DateTime tarih);
        Task<HastaCagriEkranAyarDTO> EkranAyarlariGetir();
        Task<bool> EkranAnahtariGecerliMi(string? anahtar);
        Task<HastaCagriEkranVeriDTO> EkranVerisiGetir(string? anahtar, string? polNolar);
        Task<List<HastaCagriRaporDTO>> RaporGetir(DateTime baslangic, DateTime bitis);
    }

    public interface ICagriYayinci
    {
        Task CagriYayinla(HastaCagriEkranDTO cagri);
        Task CagriGuncelle(HastaCagriEkranDTO cagri);
    }
}
