using System.Security.Cryptography;
using System.Text;
using Entities.Data_Transfer_Objects.HastaCagri;
using Entities.Exeptions.CustomExceptions;
using Entities.Models;
using Microsoft.AspNetCore.Http;
using Repositories.Contracts;
using Services.Contracts;

namespace Services
{
    public class HastaCagriManager : IHastaCagriService
    {
        public const string EkranAnahtariParametresi = "HASTA_CAGRI_EKRAN_ANAHTARI";
        public const string EkranGosterimParametresi = "HASTA_CAGRI_EKRAN_GOSTERIM";
        public const string GosterimSira = "SIRA";
        public const string GosterimBasHarf = "BASHARF";
        public const string GosterimAdSoyad = "ADSOYAD";

        private const int TekrarCagriBeklemeSaniye = 10;
        private const int EkranSonCagriAdedi = 6;
        public const int EkranEnFazlaPoliklinik = 20;
        private static readonly DateTime MinTarih = new DateTime(1970, 1, 1);
        private static readonly DateTime MaxTarih = new DateTime(2099, 12, 31);

        private readonly IRepositoryManager _repositoryManager;
        private readonly ICagriYayinci _cagriYayinci;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public HastaCagriManager(IRepositoryManager repositoryManager, ICagriYayinci cagriYayinci, IHttpContextAccessor httpContextAccessor)
        {
            _repositoryManager = repositoryManager;
            _cagriYayinci = cagriYayinci;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<HastaCagriEkranDTO> HastaCagir(int muayeneId)
        {
            var muayene = await _repositoryManager.Muayene.GetMuayeneById(muayeneId);
            if (muayene is null || !muayene.IsActive)
                throw new NotFoundException("Muayene kaydı bulunamadı");
            if (muayene.MuayeneTarihi.Date != DateTime.Today)
                throw new BadRequestException("Sadece bugünkü muayenesi açılan hastalar çağrılabilir");
            if (muayene.BitisSaati is not null)
                throw new BadRequestException("Muayenesi tamamlanmış hasta çağrılamaz");

            var sonCagri = await _repositoryManager.HastaCagri.SonCagriGetir(muayeneId);
            if (sonCagri is not null && (DateTime.Now - sonCagri.CagrilmaZamani).TotalSeconds < TekrarCagriBeklemeSaniye)
                throw new BadRequestException("Hasta az önce çağrıldı, tekrar çağırmak için birkaç saniye bekleyiniz");

            var poliklinik = await _repositoryManager.Muayene.PoliklinikGetirById(muayene.PolNo);
            var cagriSayisi = await _repositoryManager.HastaCagri.CagriSayisi(muayeneId);
            var siraNo = sonCagri?.SiraNo
                ?? await _repositoryManager.HastaCagri.SiraNoHesapla(muayene.PolNo, muayene.MuayeneTarihi, muayene.Id);

            var cagri = new HastaCagri
            {
                MuayeneId = muayene.Id,
                PolNo = muayene.PolNo,
                DoktorNo = muayene.DoktorNo,
                KatNo = poliklinik?.KatNo,
                SiraNo = siraNo,
                CagriNo = cagriSayisi + 1,
                CagrilmaZamani = DateTime.Now,
                CagiranUserId = AktifKullaniciId()
            };
            _repositoryManager.HastaCagri.Ekle(cagri);
            await _repositoryManager.saveAsyc();
            if (cagri.Id == 0)
                throw new BadRequestException("Çağrı kaydedilemedi, lütfen tekrar deneyiniz");

            var ekranKaydi = await EkranKaydiOlustur(cagri.Id);
            await _cagriYayinci.CagriYayinla(ekranKaydi);
            return ekranKaydi;
        }

        public async Task<HastaCagriEkranDTO> GelmediIsaretle(int muayeneId)
        {
            var sonCagri = await _repositoryManager.HastaCagri.SonCagriGetir(muayeneId);
            if (sonCagri is null)
                throw new BadRequestException("Çağrılmamış hasta gelmedi olarak işaretlenemez");
            if (sonCagri.CagrilmaZamani.Date != DateTime.Today)
                throw new BadRequestException("Sadece bugünkü çağrılar gelmedi olarak işaretlenebilir");
            if (sonCagri.Gelmedi)
                throw new BadRequestException("Hasta zaten gelmedi olarak işaretlenmiş");

            sonCagri.Gelmedi = true;
            sonCagri.GelmediZamani = DateTime.Now;
            await _repositoryManager.saveAsyc();

            var ekranKaydi = await EkranKaydiOlustur(sonCagri.Id);
            await _cagriYayinci.CagriGuncelle(ekranKaydi);
            return ekranKaydi;
        }

        public async Task<List<HastaCagriDurumDTO>> DurumlariGetir(int polNo, DateTime tarih)
        {
            return await _repositoryManager.HastaCagri.DurumlariGetir(polNo, tarih);
        }

        public async Task<HastaCagriEkranAyarDTO> EkranAyarlariGetir()
        {
            var anahtar = await EkranAnahtariGetir()
                ?? throw new BadRequestException($"Hasta çağırma ekranı kapalı. Açmak için {EkranAnahtariParametresi} parametresini aktif yapınız");
            return new HastaCagriEkranAyarDTO
            {
                Anahtar = anahtar,
                Gosterim = await GosterimGetir(),
                Poliklinikler = await _repositoryManager.HastaCagri.PoliklinikleriGetir()
            };
        }

        public async Task<bool> EkranAnahtariGecerliMi(string? anahtar)
        {
            if (string.IsNullOrWhiteSpace(anahtar)) return false;
            var gercekAnahtar = await EkranAnahtariGetir();
            if (gercekAnahtar is null) return false;
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(anahtar.Trim()),
                Encoding.UTF8.GetBytes(gercekAnahtar));
        }

        public async Task<HastaCagriEkranVeriDTO> EkranVerisiGetir(string? anahtar, string? polNolar)
        {
            if (!await EkranAnahtariGecerliMi(anahtar))
                throw new BadRequestException("Ekran anahtarı geçersiz");

            var secilenler = PoliklinikListesiCoz(polNolar);
            var gosterim = await GosterimGetir();
            var kayitlar = await _repositoryManager.HastaCagri.SonCagrilariGetir(DateTime.Today, secilenler, EkranSonCagriAdedi);
            return new HastaCagriEkranVeriDTO
            {
                Poliklinikler = secilenler.Count > 0
                    ? await _repositoryManager.HastaCagri.PoliklinikleriGetir(secilenler)
                    : new List<HastaCagriPoliklinikDTO>(),
                Cagrilar = kayitlar
                    .GroupBy(k => k.Id)
                    .Select(g => EkranDtoyaCevir(g.First(), gosterim))
                    .OrderByDescending(k => k.Id)
                    .ToList()
            };
        }

        public static IReadOnlyList<int> PoliklinikListesiCoz(string? polNolar)
        {
            if (string.IsNullOrWhiteSpace(polNolar)) return Array.Empty<int>();
            return polNolar
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(p => int.TryParse(p, out var no) ? no : (int?)null)
                .Where(no => no is > 0)
                .Select(no => no!.Value)
                .Distinct()
                .Take(EkranEnFazlaPoliklinik)
                .ToList();
        }

        public async Task<List<HastaCagriRaporDTO>> RaporGetir(DateTime baslangic, DateTime bitis)
        {
            if (baslangic < MinTarih || bitis > MaxTarih)
                throw new BadRequestException("Hatalı tarih seçimi");
            if (baslangic > bitis)
                throw new BadRequestException("Başlangıç tarihi bitiş tarihinden büyük olamaz");
            if ((bitis - baslangic).TotalDays > 366)
                throw new BadRequestException("En fazla 1 yıllık rapor alınabilir");

            return await _repositoryManager.HastaCagri.RaporGetir(baslangic, bitis);
        }

        private async Task<HastaCagriEkranDTO> EkranKaydiOlustur(int cagriId)
        {
            var kaynak = await _repositoryManager.HastaCagri.EkranKaydiGetir(cagriId)
                ?? throw new NotFoundException("Çağrı kaydı bulunamadı");
            return EkranDtoyaCevir(kaynak, await GosterimGetir());
        }

        private static HastaCagriEkranDTO EkranDtoyaCevir(HastaCagriEkranKaynakDTO k, string gosterim)
        {
            return new HastaCagriEkranDTO
            {
                Id = k.Id,
                MuayeneId = k.MuayeneId,
                SiraNo = k.SiraNo,
                CagriNo = k.CagriNo,
                HastaGorunenAd = HastaAdiniHazirla(k.HastaAd, k.HastaSoyad, gosterim),
                PoliklinikAd = k.PoliklinikAd,
                OdaNo = k.OdaNo,
                PolNo = k.PolNo,
                DoktorAd = k.DoktorAd,
                CagrilmaZamani = k.CagrilmaZamani,
                Gelmedi = k.Gelmedi
            };
        }

        private static string? HastaAdiniHazirla(string ad, string soyad, string gosterim)
        {
            var tamAd = $"{ad} {soyad}".Trim();
            if (gosterim == GosterimSira || tamAd.Length == 0) return null;
            if (gosterim == GosterimAdSoyad) return tamAd;

            var tr = new System.Globalization.CultureInfo("tr-TR");
            return string.Join(" ", tamAd
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(parca => char.ToUpper(parca[0], tr) + "***"));
        }

        private async Task<string?> EkranAnahtariGetir()
        {
            var param = await _repositoryManager.SistemParametresi.Mevcut(EkranAnahtariParametresi);
            if (param is not null && !param.Aktif)
                return null;
            if (param is not null && !string.IsNullOrWhiteSpace(param.Deger1))
                return param.Deger1.Trim();

            var yeniAnahtar = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
            if (param is null)
            {
                param = new SistemParametresi
                {
                    ParametreAdi = EkranAnahtariParametresi,
                    Deger1 = yeniAnahtar,
                    Aciklama = "Bekleme salonundaki hasta çağırma ekranının bağlanırken kullandığı anahtar. Değiştirilirse açık ekranların yeni bağlantıyla açılması gerekir. Pasif yapılırsa ekran kapanır.",
                    Aktif = true
                };
                _repositoryManager.SistemParametresi.Ekle(param);
            }
            else
            {
                param.Deger1 = yeniAnahtar;
                param.GuncellemeTarihi = DateTime.Now;
            }
            await _repositoryManager.saveAsyc();
            if (param.Id == 0)
                throw new BadRequestException("Hasta çağırma ekranı anahtarı oluşturulamadı");
            return yeniAnahtar;
        }

        private async Task<string> GosterimGetir()
        {
            var param = await _repositoryManager.SistemParametresi.Mevcut(EkranGosterimParametresi);
            if (param is null)
            {
                _repositoryManager.SistemParametresi.Ekle(new SistemParametresi
                {
                    ParametreAdi = EkranGosterimParametresi,
                    Deger1 = GosterimBasHarf,
                    Aciklama = "Hasta çağırma ekranında hastanın nasıl gösterileceği: SIRA (sadece sıra no), BASHARF (A*** Y***), ADSOYAD (tam ad).",
                    Aktif = true
                });
                await _repositoryManager.saveAsyc();
                return GosterimBasHarf;
            }
            if (!param.Aktif)
                return GosterimBasHarf;

            var deger = param.Deger1?.Trim().ToUpperInvariant();
            return deger is GosterimSira or GosterimAdSoyad ? deger : GosterimBasHarf;
        }

        private int? AktifKullaniciId()
        {
            var metin = _httpContextAccessor.HttpContext?.User?.FindFirst("UserID")?.Value;
            return int.TryParse(metin, out var id) ? id : null;
        }
    }
}
