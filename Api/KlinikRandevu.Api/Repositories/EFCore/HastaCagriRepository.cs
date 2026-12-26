using Entities.Data_Transfer_Objects.HastaCagri;
using Entities.Models;
using Microsoft.EntityFrameworkCore;
using Repositories.Contracts;

namespace Repositories.EFCore
{
    public class HastaCagriRepository : IHastaCagriRepository
    {
        private readonly RepositoryContext _repositoryContext;

        public HastaCagriRepository(RepositoryContext repositoryContext)
        {
            _repositoryContext = repositoryContext;
        }

        public void Ekle(HastaCagri cagri)
        {
            _repositoryContext.HastaCagrilari.Add(cagri);
        }

        public async Task<HastaCagri?> SonCagriGetir(int muayeneId)
        {
            return await _repositoryContext.HastaCagrilari
                .Where(c => c.MuayeneId == muayeneId)
                .OrderByDescending(c => c.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<int> CagriSayisi(int muayeneId)
        {
            return await _repositoryContext.HastaCagrilari.CountAsync(c => c.MuayeneId == muayeneId);
        }

        public async Task<int> SiraNoHesapla(int polNo, DateTime gun, int muayeneId)
        {
            var gunBasi = gun.Date;
            var gunSonu = gunBasi.AddDays(1);
            return await _repositoryContext.MuayeneKaydis
                .CountAsync(m => m.PolNo == polNo
                    && m.MuayeneTarihi >= gunBasi && m.MuayeneTarihi < gunSonu
                    && m.Id <= muayeneId);
        }

        public async Task<HastaCagriEkranKaynakDTO?> EkranKaydiGetir(int cagriId)
        {
            return await EkranSorgusu(_repositoryContext.HastaCagrilari.Where(c => c.Id == cagriId))
                .FirstOrDefaultAsync();
        }

        public async Task<List<HastaCagriEkranKaynakDTO>> SonCagrilariGetir(DateTime gun, IReadOnlyCollection<int> polNolar, int adet)
        {
            var gunBasi = gun.Date;
            var gunSonu = gunBasi.AddDays(1);
            var cagrilar = _repositoryContext.HastaCagrilari
                .Where(c => c.CagrilmaZamani >= gunBasi && c.CagrilmaZamani < gunSonu);
            if (polNolar.Count > 0)
                cagrilar = cagrilar.Where(c => polNolar.Contains(c.PolNo));

            return await EkranSorgusu(cagrilar.OrderByDescending(c => c.Id).Take(adet))
                .OrderByDescending(c => c.Id)
                .ToListAsync();
        }

        public async Task<List<HastaCagriDurumDTO>> DurumlariGetir(int polNo, DateTime gun)
        {
            var gunBasi = gun.Date;
            var gunSonu = gunBasi.AddDays(1);

            var muayeneIdleri = await _repositoryContext.MuayeneKaydis
                .AsNoTracking()
                .Where(m => m.PolNo == polNo && m.MuayeneTarihi >= gunBasi && m.MuayeneTarihi < gunSonu)
                .OrderBy(m => m.Id)
                .Select(m => m.Id)
                .ToListAsync();
            if (muayeneIdleri.Count == 0) return new List<HastaCagriDurumDTO>();

            var cagrilar = await _repositoryContext.HastaCagrilari
                .AsNoTracking()
                .Where(c => muayeneIdleri.Contains(c.MuayeneId))
                .ToListAsync();
            var cagriGruplari = cagrilar
                .GroupBy(c => c.MuayeneId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.Id).ToList());

            return muayeneIdleri.Select((id, i) =>
            {
                cagriGruplari.TryGetValue(id, out var liste);
                var son = liste?.FirstOrDefault();
                return new HastaCagriDurumDTO
                {
                    MuayeneId = id,
                    SiraNo = i + 1,
                    CagriSayisi = liste?.Count ?? 0,
                    SonCagriZamani = son?.CagrilmaZamani,
                    Gelmedi = son?.Gelmedi ?? false
                };
            }).ToList();
        }

        public async Task<List<HastaCagriPoliklinikDTO>> PoliklinikleriGetir(IReadOnlyCollection<int>? polNolar = null)
        {
            var sorgu = _repositoryContext.Polikliniks.AsNoTracking().Where(p => p.isActive);
            if (polNolar is { Count: > 0 })
                sorgu = sorgu.Where(p => polNolar.Contains(p.PolNo));
            return await sorgu
                .OrderBy(p => p.Name)
                .Select(p => new HastaCagriPoliklinikDTO { PolNo = p.PolNo, Ad = p.Name })
                .ToListAsync();
        }

        public async Task<List<HastaCagriRaporDTO>> RaporGetir(DateTime baslangic, DateTime bitis)
        {
            var bas = baslangic.Date;
            var bit = bitis.Date.AddDays(1);

            var gruplar = await _repositoryContext.HastaCagrilari
                .AsNoTracking()
                .Where(c => c.CagrilmaZamani >= bas && c.CagrilmaZamani < bit)
                .GroupBy(c => c.PolNo)
                .Select(g => new
                {
                    PolNo = g.Key,
                    CagriSayisi = g.Count(),
                    HastaSayisi = g.Select(c => c.MuayeneId).Distinct().Count(),
                    TekrarCagriSayisi = g.Count(c => c.CagriNo > 1),
                    GelmediSayisi = g.Count(c => c.Gelmedi)
                })
                .ToListAsync();

            var polNolar = gruplar.Select(g => g.PolNo).ToList();
            var polAdlari = await _repositoryContext.Polikliniks
                .AsNoTracking()
                .Where(p => polNolar.Contains(p.PolNo))
                .ToDictionaryAsync(p => p.PolNo, p => p.Name);

            return gruplar
                .Select(g => new HastaCagriRaporDTO
                {
                    PolNo = g.PolNo,
                    PoliklinikAd = polAdlari.TryGetValue(g.PolNo, out var ad) ? ad : $"Poliklinik {g.PolNo}",
                    CagriSayisi = g.CagriSayisi,
                    HastaSayisi = g.HastaSayisi,
                    TekrarCagriSayisi = g.TekrarCagriSayisi,
                    GelmediSayisi = g.GelmediSayisi
                })
                .OrderByDescending(r => r.CagriSayisi)
                .ToList();
        }

        private IQueryable<HastaCagriEkranKaynakDTO> EkranSorgusu(IQueryable<HastaCagri> cagrilar)
        {
            return from c in cagrilar.AsNoTracking()
                   join m in _repositoryContext.MuayeneKaydis on c.MuayeneId equals m.Id
                   join h in _repositoryContext.Patients on m.ProtocolNo equals h.Protocol
                   join p in _repositoryContext.Polikliniks on c.PolNo equals p.PolNo into pj
                   from p in pj.DefaultIfEmpty()
                   join d in _repositoryContext.Doctors on c.DoktorNo equals d.doktorNo into dj
                   from d in dj.DefaultIfEmpty()
                   select new HastaCagriEkranKaynakDTO
                   {
                       Id = c.Id,
                       MuayeneId = c.MuayeneId,
                       SiraNo = c.SiraNo,
                       CagriNo = c.CagriNo,
                       HastaAd = h.Name,
                       HastaSoyad = h.Surname,
                       PoliklinikAd = p != null ? p.Name : "",
                       OdaNo = p != null ? p.OdaNo : null,
                       PolNo = c.PolNo,
                       DoktorAd = d != null ? d.DoktorAd : null,
                       CagrilmaZamani = c.CagrilmaZamani,
                       Gelmedi = c.Gelmedi
                   };
        }
    }
}
