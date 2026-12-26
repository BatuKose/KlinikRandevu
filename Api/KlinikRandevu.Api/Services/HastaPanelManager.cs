using Entities.Data_Transfer_Objects.HastaPanel;
using Entities.Data_Transfer_Objects.Muayene;
using Entities.Data_Transfer_Objects.MuayeneDegerlendirme;
using Entities.Data_Transfer_Objects.Parametre;
using Entities.Data_Transfer_Objects.Patient;
using Entities.Enums;
using Entities.Exeptions.CustomExceptions;
using Entities.Models;
using Microsoft.AspNetCore.Http;
using Repositories.Contracts;
using Services.Contracts;

namespace Services
{
    public class HastaPanelManager : IHastaPanelService
    {
        private readonly IRepositoryManager _repositoryManager;
        private readonly IMuayeneService _muayeneService;
        private readonly ISistemParametreService _sistemParametreService;
        private readonly IPatientService _patientService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public HastaPanelManager(
            IRepositoryManager repositoryManager,
            IMuayeneService muayeneService,
            ISistemParametreService sistemParametreService,
            IPatientService patientService,
            IHttpContextAccessor httpContextAccessor)
        {
            _repositoryManager = repositoryManager;
            _muayeneService = muayeneService;
            _sistemParametreService = sistemParametreService;
            _patientService = patientService;
            _httpContextAccessor = httpContextAccessor;
        }
        private void parametreEke(string paramName)
        {
            var paramEkle = new SistemParametresi()
            {
                ParametreAdi=paramName,
                Deger1="HAYIR",
                Deger2=null,
                Deger3=null,
                Deger4=null,
                Deger5= null,
                Aktif=true
            };
            _repositoryManager.SistemParametresi.Ekle(paramEkle);
            _repositoryManager.Save();
        }
        public async Task<HastaPanelProfilDTO> ProfilGetirAsync()
        {
            var (kullanici, hasta) = await OturumGetir();
            return new HastaPanelProfilDTO
            {
                Ad = kullanici.Name,
                Soyad = kullanici.Surname,
                KimlikNumarasi = kullanici.KimlikNumarasi,
                CepTelefon = kullanici.CepTelefon,
                Email = kullanici.Email,
                KlinikKaydiVar = hasta is not null,
                Protokol = hasta?.Protocol
            };
        }

        public async Task<HastaPanelProfilDTO> KlinikKaydiOlusturAsync(HastaPanelKlinikKaydiDTO model)
        {
            if (model is null) throw new BadRequestException("Hasta bilgileri boş olamaz");
            var (kullanici, hasta) = await OturumGetir();
            if (hasta is not null) throw new BadRequestException("Klinik hasta kaydınız zaten mevcut");

            var adres = model.Address?.Trim();
            if (string.IsNullOrWhiteSpace(adres)) throw new BadRequestException("Adres zorunludur");
            if (model.BirthDate is null) throw new BadRequestException("Doğum tarihi zorunludur");
            if (model.Gender is null || model.Gender == GenderEnum.none || !Enum.IsDefined(model.Gender.Value))
                throw new BadRequestException("Cinsiyet seçiniz");
            if (model.BloodType is null || !Enum.IsDefined(model.BloodType.Value))
                throw new BadRequestException("Kan grubu seçiniz");
            if (!long.TryParse(kullanici.KimlikNumarasi, out var tc))
                throw new BadRequestException("Hesabınızdaki T.C. kimlik numarası geçersiz, lütfen kliniğe başvurunuz");

            if (await _repositoryManager.Patient.TcExists(tc))
                throw new BadRequestException("T.C. kimlik numaranızla pasif durumda bir hasta kaydı bulunuyor. Kaydınızın aktifleştirilmesi için lütfen kliniğe başvurunuz");

            await _patientService.CreatePatientAsync(new CreatePatientDto
            {
                Name = kullanici.Name,
                Surname = kullanici.Surname,
                Address = adres,
                Phone = HastaKayitTelefonu(kullanici.CepTelefon),
                BirthDate = model.BirthDate.Value.Date,
                gender = model.Gender.Value,
                BloodType = model.BloodType.Value,
                TcKimlik = tc,
                Email = kullanici.Email
            });
            return await ProfilGetirAsync();
        }

        private static string HastaKayitTelefonu(string? cepTelefon)
        {
            var tel = cepTelefon?.Trim() ?? "";
            return tel.StartsWith("+90") ? tel.Substring(3) : tel;
        }

        public async Task<List<HastaPanelRandevuSecenekDTO>> RandevuSecenekleriGetirAsync()
        {
            await HastaGetir();
            var planlar = await _repositoryManager.Muayene.CalismaPlanlariGetir(null, null, true);
            var doktorlar = _repositoryManager.Muayene.AktifDoktorlariGetir()
                .GroupBy(d => d.DoktorNo)
                .ToDictionary(g => g.Key, g => g.First().DoktorAd);
            var poliklinikler = _repositoryManager.Muayene.AktifServisleriGetir()
                .GroupBy(p => p.ServisNo)
                .ToDictionary(g => g.Key, g => g.First());
            var branslar = (await _repositoryManager.Muayene.UzmanlikBranslariniGetir())
                .GroupBy(b => b.Kod)
                .ToDictionary(g => g.Key, g => g.First().Ad);

            return planlar
                .Where(p => doktorlar.ContainsKey(p.DoktorNo) && poliklinikler.ContainsKey(p.PolNo))
                .GroupBy(p => new { p.PolNo, p.DoktorNo })
                .Select(g =>
                {
                    var pol = poliklinikler[g.Key.PolNo];
                    var bransKod = (int)pol.PolUzKod;
                    return new HastaPanelRandevuSecenekDTO
                    {
                        BransKod = bransKod,
                        BransAd = branslar.TryGetValue(bransKod, out var ad) ? ad : pol.PolUzKod.ToString(),
                        PolNo = g.Key.PolNo,
                        PolAdi = pol.ServisAdi,
                        DoktorNo = g.Key.DoktorNo,
                        DoktorAd = doktorlar[g.Key.DoktorNo],
                        CalismaGunleri = g.Select(p => p.GunAdi).Distinct().OrderBy(gun => ((int)gun + 6) % 7).ToList()
                    };
                })
                .OrderBy(s => s.BransAd)
                .ThenBy(s => s.PolAdi)
                .ThenBy(s => s.DoktorAd)
                .ToList();
        }

        public async Task<List<RandevuSlotDTO>> MusaitSlotlariGetirAsync(int doktorNo, int polNo, DateTime tarih)
        {
            await HastaGetir();
            return await _muayeneService.MusaitSlotlariGetirAsync(doktorNo, polNo, tarih);
        }

        public async Task<List<HastaPanelRandevuDTO>> RandevularimGetirAsync()
        {
            var hasta = await HastaGetir();
            var simdi = DateTime.Now;
            var randevular = await _repositoryManager.Muayene.HastanınRandevulariniGetir(hasta.Protocol);
            return randevular
                .Select(r => new HastaPanelRandevuDTO
                {
                    RandevuId = r.dosyaId,
                    RandevuTarihi = r.RandevuTarihi,
                    Poliklinik = r.poliklinik,
                    Doktor = r.Doktor,
                    UzmanlikDali = r.UzmanlikDali,
                    Iptal = r.Iptal,
                    IptalNedeni = r.IptalNedeni,
                    IptalAciklama = r.IptalAciklama,
                    IptalEdilebilir = !r.Iptal && r.RandevuTarihi > simdi
                })
                .OrderByDescending(r => r.RandevuTarihi)
                .ToList();
        }

        public async Task RandevuAlAsync(HastaPanelRandevuAlDTO model)
        {
            if (model is null) throw new BadRequestException("Randevu bilgileri boş olamaz");
            var hasta = await HastaGetir();
            await _muayeneService.RandevuOlusturAsync(new RandevuOlusturDTO
            {
                DoktorNo = model.DoktorNo,
                PolNo = model.PolNo,
                HastaTc = hasta.TcKimlik,
                ProtocolNo = hasta.Protocol,
                RandevuTarihi = model.RandevuTarihi,
                SureDakika = model.SureDakika,
                Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim(),
                RandevuBekleme = model.RandevuBekleme
            });
        }

        public async Task<List<RandevuIptalNedeniListeDTO>> IptalNedenleriGetirAsync()
        {
            await HastaGetir();
            return await _sistemParametreService.RandevuIptalNedenleriListeleAsync(true);
        }

        public async Task RandevuIptalAsync(int randevuId, HastaPanelRandevuIptalDTO model,bool personelMi)
        {
            if (model is null) throw new BadRequestException("İptal bilgileri boş olamaz");
            var hasta = await HastaGetir();
            var randevu = await _repositoryManager.Muayene.GetRandevuById(randevuId);
            if (randevu is null || randevu.ProtocolNo != hasta.Protocol)
                throw new NotFoundException("Randevu bulunamadı");
            if (randevu.RandevuTarihi <= DateTime.Now)
                throw new BadRequestException("Saati geçmiş randevu iptal edilemez");
            var hastaRandevuIpralKontrolParametre = await _repositoryManager.SistemParametresi.GetirAsync("HASTALAR_ICIN_RANDEVUYU_BELIRLI_SURE_KALA_IPTAL_ETME");
            if(hastaRandevuIpralKontrolParametre is null)
            {
                parametreEke("HASTALAR_ICIN_RANDEVUYU_BELIRLI_SURE_KALA_IPTAL_ETME");
            }
            var RandevuIptalKontrolParametreD1 = hastaRandevuIpralKontrolParametre?.Deger1?.ToUpper() ?? "HAYIR";
            if(RandevuIptalKontrolParametreD1=="EVET")
            {
                TimeSpan kalanSure = randevu.RandevuTarihi - DateTime.Now;
                if(!int.TryParse(hastaRandevuIpralKontrolParametre?.Deger2, out int saatSiniri)||saatSiniri<=0)
                {
                    saatSiniri=2;
                }
                if (!personelMi && kalanSure < TimeSpan.FromHours(saatSiniri))
                {
                    throw new BadRequestException($"Randevuya {saatSiniri} saatten az kaldığı için online iptal edilemez, lütfen kliniği arayın.");
                }
            }
            var aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();
            await _muayeneService.RandevuIptalAsync(randevuId, model.IptalNedeniId, aciklama,personelMi);
        }

        public async Task<List<HastaPanelMuayeneDTO>> MuayenelerimGetirAsync()
        {
            var hasta = await HastaGetir();
            return await MuayeneleriGetir(hasta.Protocol);
        }

        public async Task<HastaPanelMuayeneDetayDTO> MuayeneDetayGetirAsync(int muayeneId)
        {
            var hasta = await HastaGetir();
            var muayene = (await MuayeneleriGetir(hasta.Protocol)).FirstOrDefault(m => m.MuayeneId == muayeneId)
                ?? throw new NotFoundException("Muayene kaydı bulunamadı");

            var teshisler = await _repositoryManager.Muayene.TeshisleriGetir(muayeneId);
            var tedaviler = await _repositoryManager.Muayene.TedavileriGetir(muayeneId);
            var odemeler = await _repositoryManager.Muayene.OdemeleriGetir(muayeneId);

            return new HastaPanelMuayeneDetayDTO
            {
                Muayene = muayene,
                Teshisler = teshisler.Select(t => new HastaPanelTeshisDTO { Kod = t.teshisKod, Ad = t.teshisAd }).ToList(),
                Tedaviler = tedaviler.Select(t => new HastaPanelTedaviDTO
                {
                    TedaviId = t.Id,
                    Kod = t.tedaviKodu,
                    Ad = t.tedaviAdi,
                    Fiyat = t.fiyat,
                    Odendi = t.Odendi
                }).ToList(),
                Odemeler = odemeler
                    .OrderByDescending(o => o.odemeTarihi)
                    .Select(o => new HastaPanelOdemeDTO { Tarih = o.odemeTarihi, Tutar = o.odemeToplam })
                    .ToList()
            };
        }

        public async Task<double> OdemeYapAsync(int muayeneId)
        {
            var hasta = await HastaGetir();
            var muayene = (await MuayeneleriGetir(hasta.Protocol)).FirstOrDefault(m => m.MuayeneId == muayeneId)
                ?? throw new NotFoundException("Muayene kaydı bulunamadı");

            var borc = await _repositoryManager.Muayene.MuayeneKaydininToplamBorucunuGetir(muayene.MuayeneId);
            if (borc <= 0) throw new BadRequestException("Bu muayene için ödenecek borç bulunmamaktadır");

            await _muayeneService.OdemeYap(new OdemeYapDTO
            {
                muayeneId = muayene.MuayeneId,
                odemeToplam = borc,
                odeme = odemeTipiEnum.OdemeEnum.toplamMuayene
            });
            return borc;
        }

        public async Task<List<HastaTaahütnameListeDTO>> TaahutnamelerimGetirAsync()
        {
            var hasta = await HastaGetir();
            return await _repositoryManager.Muayene.HastaninTaahütnameleriniGetir(hasta.Protocol);
        }

        public async Task<List<MuayeneDegerlendirilmesiYapilacaklariGetirDTO>> DegerlendirilecekMuayenelerGetirAsync()
        {
            var hasta = await HastaGetir();
            var liste = await _muayeneService.HastaninDegerlendircekMuayeneleri(hasta.Protocol);
            return liste?.OfType<MuayeneDegerlendirilmesiYapilacaklariGetirDTO>().ToList()
                ?? new List<MuayeneDegerlendirilmesiYapilacaklariGetirDTO>();
        }

        public async Task MuayeneDegerlendirAsync(MuayeneDegerlendirmeEkleDTO model)
        {
            var hasta = await HastaGetir();
            await _muayeneService.MuayeneDegerlendir(hasta.Protocol, model);
        }

        public async Task<List<MuayeneDegerlendirmeListeDTO>> DegerlendirmelerimGetirAsync()
        {
            var hasta = await HastaGetir();
            return await _muayeneService.HastaninMuayeneDegerlendirmeleri(hasta.Protocol);
        }

        public async Task MuayeneDegerlendirmeGuncelleAsync(int degerlendirmeId, MuayeneDegerlendirmeGuncelleDTO model)
        {
            var hasta = await HastaGetir();
            await _muayeneService.MuayeneDegerlendirmeGuncelle(hasta.Protocol, degerlendirmeId, model);
        }

        private async Task<List<HastaPanelMuayeneDTO>> MuayeneleriGetir(int protokol)
        {
            var kayitlar = await _repositoryManager.Muayene.HastaninPoliklinikKayitlariniGetir(protokol);
            var tedaviler = await _repositoryManager.Muayene.MuayenelerinTedavileriniGetir(kayitlar.Select(k => k.MuayeneId).ToList());
            var tedaviGruplari = tedaviler.GroupBy(t => t.MuyaneId).ToDictionary(g => g.Key, g => g.ToList());

            return kayitlar
                .Select(k =>
                {
                    var muayeneTedavileri = tedaviGruplari.TryGetValue(k.MuayeneId, out var liste) ? liste : new List<TedaviKaydi>();
                    var toplam = muayeneTedavileri.Sum(t => t.fiyat);
                    var borc = muayeneTedavileri.Where(t => !t.Odendi).Sum(t => t.fiyat);
                    return new HastaPanelMuayeneDTO
                    {
                        MuayeneId = k.MuayeneId,
                        Tarih = k.Tarih,
                        Poliklinik = k.Poliklinik,
                        Doktor = k.Doktor,
                        UzmanlikDali = k.UzmanlikDali,
                        Kapali = k.Kapali,
                        ToplamTutar = toplam,
                        OdenenTutar = toplam - borc,
                        Borc = borc
                    };
                })
                .OrderByDescending(m => m.Tarih)
                .ToList();
        }

        private async Task<Patient> HastaGetir()
        {
            var (_, hasta) = await OturumGetir();
            return hasta ?? throw new BadRequestException(
                "Klinik hasta kaydınız bulunamadı. Randevu alabilmek için önce hasta bilgilerinizi tamamlayınız.");
        }

        private async Task<(User kullanici, Patient? hasta)> OturumGetir()
        {
            var userIdMetni = _httpContextAccessor.HttpContext?.User?.FindFirst("UserID")?.Value;
            if (!int.TryParse(userIdMetni, out var userId))
                throw new BadRequestException("Oturum bilgisi bulunamadı, lütfen tekrar giriş yapınız");

            var kullanici = await _repositoryManager.SistemParametresi.GetUserById(userId);
            if (kullanici is null || kullanici.personel || !kullanici.AktifMi)
                throw new BadRequestException("Hasta hesabınız aktif değil");

            Patient? hasta = null;
            if (long.TryParse(kullanici.KimlikNumarasi, out var tc))
                hasta = await _repositoryManager.Patient.GetAktifPatientByTcAsync(tc);
            return (kullanici, hasta);
        }
    }
}
