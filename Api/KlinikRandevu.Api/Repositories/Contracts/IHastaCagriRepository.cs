using Entities.Data_Transfer_Objects.HastaCagri;
using Entities.Models;

namespace Repositories.Contracts
{
    public interface IHastaCagriRepository
    {
        void Ekle(HastaCagri cagri);
        Task<HastaCagri?> SonCagriGetir(int muayeneId);
        Task<int> CagriSayisi(int muayeneId);
        Task<int> SiraNoHesapla(int polNo, DateTime gun, int muayeneId);
        Task<HastaCagriEkranKaynakDTO?> EkranKaydiGetir(int cagriId);
        Task<List<HastaCagriEkranKaynakDTO>> SonCagrilariGetir(DateTime gun, IReadOnlyCollection<int> polNolar, int adet);
        Task<List<HastaCagriDurumDTO>> DurumlariGetir(int polNo, DateTime gun);
        Task<List<HastaCagriPoliklinikDTO>> PoliklinikleriGetir(IReadOnlyCollection<int>? polNolar = null);
        Task<List<HastaCagriRaporDTO>> RaporGetir(DateTime baslangic, DateTime bitis);
    }
}
