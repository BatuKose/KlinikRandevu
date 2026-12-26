using Entities.Data_Transfer_Objects.IcdApi;
using Entities.Data_Transfer_Objects.Muayene;
using Entities.Data_Transfer_Objects.MuayeneDegerlendirme;
using Entities.Data_Transfer_Objects.Patient;
using Entities.Enums;
using Entities.Exceptions.CustomExceptions;
using Entities.Exeptions.CustomExceptions;
using Entities.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using MimeKit.Cryptography;
using Org.BouncyCastle.Bcpg;
using Repositories.Contracts;
using Services.Contracts;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using Twilio.Rest.Numbers.V1;
using static Entities.Enums.PoliklinikEnum;


namespace Services
{
    public class MuayeneManager : IMuayeneService
    {
        private readonly IRepositoryManager _repositoryManager;
        private readonly ILogger<MuayeneManager> _logger;
        private readonly IEmailService _emailService;
        private readonly IMemoryCache _cache;
        private readonly ITwilioSmsManager _twilioSms;
        private readonly IIcdApiManager _icdApiManager;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public MuayeneManager(
      IRepositoryManager repositoryManager,
      ILogger<MuayeneManager> logger,
      IEmailService emailService,
      IMemoryCache memoryCache,
      ITwilioSmsManager twilioSms,
      IIcdApiManager icdApiManager,
      IHttpContextAccessor httpContextAccessor)
        {
            _repositoryManager = repositoryManager;
            _logger = logger;
            _emailService = emailService;
            _cache = memoryCache;
            _twilioSms = twilioSms;
            _icdApiManager = icdApiManager;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<CalismaPlaniOlusturDTO> CalismaPlaniOlusturAsync(CalismaPlaniOlusturDTO plan)
        {
            if (plan == null) throw new BadRequestException("Çalıma planındaki bütün bilgilerin girilmesi gerekmektedir");
            if (plan.RandevuSuresiDk <= 0) throw new BadRequestException("Randevu süresi 0'dan büyük olmalıdır");
            if (plan.BitisSaati <= plan.BaslangicSaati) throw new BadRequestException("Bitiş saati başlangıç saatinden sonra olmalıdır");
            if ((plan.BitisSaati - plan.BaslangicSaati).TotalMinutes < plan.RandevuSuresiDk)
                throw new BadRequestException("Çalışma aralığı en az bir randevu süresi kadar olmalıdır");
            var cakisanPlanVar = await _repositoryManager.Muayene.CakisanCalismaPlaniVarMi(
                plan.DoktorNo, plan.GunAdi, plan.BaslangicSaati, plan.BitisSaati);
            if (cakisanPlanVar)
                throw new BadRequestException("Doktorun bu gün ve saat aralığında çakışan aktif bir çalışma planı bulunmaktadır");
            var haftaSonuKısıtParam = await _repositoryManager.SistemParametresi.GetirAsync("HAFTASONU_CALISMA_PLANI_KISITLA");
            if (haftaSonuKısıtParam is null)
            {
                parametreEke("HAFTASONU_CALISMA_PLANI_KISITLA");
            }
            var hastasonuparamD1 = haftaSonuKısıtParam?.Deger1?.ToUpper() ?? "HAYIR";

            var izinliPolNolari = (haftaSonuKısıtParam?.Deger2 ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => int.TryParse(x, out var p) ? p : (int?)null)
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .ToHashSet();

            if (hastasonuparamD1 == "EVET" && !izinliPolNolari.Contains(plan.PolNo))
            {
                if (plan.GunAdi == DayOfWeek.Saturday || plan.GunAdi == DayOfWeek.Sunday)
                {
                    throw new BadRequestException("Haftasonu çalışma planı oluşturamazsınız");
                }
            }
            //var bugun = DateOnly.FromDateTime(DateTime.UtcNow);
            //bool doktorSuAnIzinli = _repositoryManager.Muayene.SeciliGundeDoktorunIzniVarmi(plan.DoktorNo, bugun, bugun);

            //if (doktorSuAnIzinli)
            //{
            //    throw new BadRequestException("Doktor şu anda izinli, çalışma planı oluşturulamaz");
            //}
            var doctorExists = await _repositoryManager.Muayene.doktorVarMI(plan.DoktorNo);
            if (!doctorExists) throw new NotFoundException("Doktor bilgisi bulunamadı");
            var polExists = await _repositoryManager.Muayene.polVarMI(plan.PolNo);
            if (!polExists) throw new NotFoundException("poliklinik bilgisi bulunamadı");
            var onlineMüsaitlik = await _repositoryManager.Muayene.PolRandevuMüsaitMi(plan.PolNo);
            if (!onlineMüsaitlik) throw new NotFoundException("Randevu vermeye çalıştığını poliklinik randevuya kapatılmıştır");
            int? randevuSüresi = await _repositoryManager.Muayene.PolMaxSüre(plan.PolNo);
            if(randevuSüresi.HasValue)
            {
                if (plan.RandevuSuresiDk>randevuSüresi) throw new BadRequestException("Slotalarda bulunan randevu süresi aşıldı");
            }
            var toplamSüre = (int)(plan.BitisSaati - plan.BaslangicSaati).TotalMinutes;
            var hesaplananRandevuSayisi = toplamSüre / plan.RandevuSuresiDk;

            int? maksRandevuSayisi = await _repositoryManager.Muayene.PolMaxRanevu(plan.PolNo);
            if (maksRandevuSayisi.HasValue)
            {
                if (hesaplananRandevuSayisi > maksRandevuSayisi.Value)
                    throw new BadRequestException("Slottaki toplam randevu sayısı günlük maksimumu aşmaktadır.");
            }
            var CalismaPlani = new DoktorCalismaPlani()
            {
                BaslangicSaati=plan.BaslangicSaati,
                BitisSaati=plan.BitisSaati,
                DoktorNo=plan.DoktorNo,
                GunAdi=plan.GunAdi,
                PolNo=plan.PolNo,
                RandevuSuresiDk=plan.RandevuSuresiDk,
                YesilAlanZorunlu=plan.YesilAlan
            };
             _repositoryManager.Muayene.CalismaPlaniOlustur(CalismaPlani);
            await _repositoryManager.saveAsyc();
            var result = new CalismaPlaniOlusturDTO()
            {
                BaslangicSaati = CalismaPlani.BaslangicSaati,
                BitisSaati=CalismaPlani.BitisSaati,
                DoktorNo=CalismaPlani.DoktorNo,
                GunAdi=CalismaPlani.GunAdi,
                PolNo=CalismaPlani.PolNo,
                RandevuSuresiDk=CalismaPlani.RandevuSuresiDk,
                YesilAlan=CalismaPlani.YesilAlanZorunlu
            };
            return result;
        }

        public async Task<MuayeneKayitiOlusturDTO> MuayeneKayitiOlustur(MuayeneKayitiOlusturDTO muayene)
        {

            if (muayene == null) throw new BadRequestException("Muayene bilgilerini kontrol ediniz");
            var muayeneGunu = DateOnly.FromDateTime(muayene.MuayeneTarihi);
            bool doktorIzinliMi = _repositoryManager.Muayene.SeciliGundeDoktorunIzniVarmi(muayene.DoktorNo, muayeneGunu, muayeneGunu);
            if(doktorIzinliMi)
            {
                throw new BadRequestException($"seçilen doktor {muayeneGunu} tarihinde izinlidir kayıt açılamaz");
            }
            var uzKod = await _repositoryManager.Muayene.PolGetir(muayene.PolNo);
            if(uzKod is not null)
            {
                if (uzKod.PolUzKod!=UzmanlikBransi.AcilTip)
                {
                    var borcParam = await _repositoryManager.SistemParametresi.GetirAsync("BORCLU_HASTAYA_KAYIT_AC");
                    if(borcParam is null)
                    {
                        parametreEke("BORCLU_HASTAYA_KAYIT_AC");
                    }
                    var borcParamDeger = borcParam?.Deger1?.ToUpper() ??"HAYIR";
                    if(borcParamDeger!="EVET")
                    {
                        var BorcKontrol = await _repositoryManager.Muayene.OdenmemisTedavileriGetir(muayene.ProtocolNo);
                        if (BorcKontrol is not null && BorcKontrol.Count>0)
                        {
                            throw new BadRequestException("Ödenmemiş Borçları Bulunmaktadır. Muayene Açmak için ödeme yapınız");
                        }
                    }
                  
                }
            }
            
            var tatilBlokParam = await _repositoryManager.SistemParametresi.GetirAsync("TATIL_KAYIT_BLOKLA");
            if(tatilBlokParam is null)
            {
                string paramName = "TATIL_KAYIT_BLOKLA";
                parametreEke(paramName);
            }
            int tatilBlokParamRandevuKontrol = await _repositoryManager.Muayene.tatilBlokParamRandevuKontrol(muayene.PolNo, muayene.ProtocolNo);
            int tatilBlokParamUzKodKontrol= await _repositoryManager.Muayene.tatilBlokParamUzKodKontrol(muayene.PolNo,muayene.ProtocolNo);
            if (tatilBlokParam != null && tatilBlokParam.Deger1?.ToUpperInvariant() == "EVET" 
                && tatilBlokParamRandevuKontrol<=0 && tatilBlokParamUzKodKontrol!=(int)UzmanlikBransi.AcilTip)
            {
                var yil = muayene.MuayeneTarihi.Year;
                var key = $"tatiller:{yil}";

                if (!_cache.TryGetValue(key, out HashSet<DateTime>? set))
                {
                    var tatiller = await _repositoryManager.TatilRepository.TatilleriGetirAsync(yil);
                    set = tatiller.Select(t => t.Tarih.Date).ToHashSet();
                    _cache.Set(key, set, TimeSpan.FromDays(1));  
                }

                if (set.Contains(muayene.MuayeneTarihi.Date))      
                {
                    throw new ParamException("Resmi tatil günlerinde muayene kaydı oluşturamazsınız");
                }
            }
            var randevusuzKayitAcmaParam = await _repositoryManager.SistemParametresi.GetirAsync("RANDEVUSUZ_KAYIT_ACMA");
            if(randevusuzKayitAcmaParam is null)
            {
                string paramName = "RANDEVUSUZ_KAYIT_ACMA";
                parametreEke(paramName);
            }
            if(randevusuzKayitAcmaParam!=null && randevusuzKayitAcmaParam.Deger1=="EVET")
            {
                if (int.TryParse(randevusuzKayitAcmaParam.Deger2, out var hedefPolNo)&& muayene.PolNo == hedefPolNo)
                {
                    bool paramKontrol = await _repositoryManager.Muayene.AyniGünMuayenesiVarmi(muayene.PolNo, muayene.ProtocolNo, muayene.MuayeneTarihi);
                    if (!paramKontrol) throw new ParamException("Bu polikliniğe Randevusuz kayıt açılamaz");
                }
                
            }

            var pediyatriYasKontrol = await _repositoryManager.SistemParametresi.GetirAsync("PEDIATRI_YAS_LIMITI");
            if(pediyatriYasKontrol is null)
            {
                string paramName = "PEDIATRI_YAS_LIMITI";
                parametreEke(paramName);
            }
            if(pediyatriYasKontrol!= null && pediyatriYasKontrol.Deger1?.ToUpper()=="EVET")
            {
                var uzmanlik = await _repositoryManager.Muayene.PolUzmanlikKoduAsync(muayene.PolNo);
                if(uzmanlik==PoliklinikEnum.UzmanlikBransi.Pedodonti)
                {
                    var hasta =  await _repositoryManager.Patient.GetPatientByProtokolASycn(muayene.ProtocolNo);
                    if(hasta!=null)
                    {
                        var currdate = DateTime.Now.Year;
                        var yas = currdate-hasta.BirthDate.Year;
                        if (yas < int.Parse(pediyatriYasKontrol.Deger2) || yas > int.Parse(pediyatriYasKontrol.Deger3))
                        {
                            throw new ParamException("Pedodonti polikliniğine 0 yaşından küçük " +
                                "16 yaşından büyük hasta kaydı açamazsınız");
                        }
                    }
                }
            }
           
            var cinsiyetKurali = await _repositoryManager.SistemParametresi.GetirAsync("KADIN_DOGUM_ERKEK_YASAKLA");
            if(cinsiyetKurali is null)
            {
                string paramName = "KADIN_DOGUM_ERKEK_YASAKLA";
                parametreEke(paramName);
            }

            if(cinsiyetKurali != null && cinsiyetKurali.Deger1?.ToUpper()=="EVET")
            {
                var uzmanlik= await _repositoryManager.Muayene.PolUzmanlikKoduAsync(muayene.PolNo);

                if(uzmanlik==PoliklinikEnum.UzmanlikBransi.KadinHastaliklariVedogum)
                {
                    var hasta = await _repositoryManager.Patient.GetPatientByProtokolASycn(muayene.ProtocolNo);
                    if (hasta.Gender==GenderEnum.male ||hasta.Gender== GenderEnum.none)
                    {
                        throw new ParamException("Bu polikliniğe cinsiyeti kadın harici hasta açılmaz");
                    }
                }
                
            }         

            var doctorExists = await _repositoryManager.Muayene.doktorVarMI(muayene.DoktorNo);
            if (!doctorExists)
                throw new NotFoundException("Doktor bilgisi bulunamadı");

            var polExists = await _repositoryManager.Muayene.polVarMI(muayene.PolNo);
            if (!polExists)
                throw new NotFoundException("Poliklinik bilgisi bulunamadı");

            var patientExists = await _repositoryManager.Muayene.hastaVarmi(muayene.HastaTc);
            if (!patientExists)
                throw new NotFoundException("Hasta bilgisi bulunamadı");

            if (muayene.MuayeneTarihi.Date<DateTime.UtcNow.Date)
                throw new BadRequestException("Muayene tarihi geçmiş tarihli olamaz");

            int? randevuid=null;
            DateTime randevuTarihi = muayene.MuayeneTarihi.Date + muayene.BaslangicSaati;
            DateTime tarihKontrol = muayene.MuayeneTarihi.Date;

            var aynigünMuayene = await _repositoryManager.Muayene.AyniGünMuayenesiVarmi(muayene.PolNo,muayene.ProtocolNo, tarihKontrol);

            if (aynigünMuayene) throw new BadRequestException("Hastanın aynı gün aynı polikliniğe randevusu bulunmaktadır");

            var mevcutRandevu = await _repositoryManager.Muayene.HastanınRanevusunuGetir(muayene.HastaTc, muayene.DoktorNo, randevuTarihi);
            if(mevcutRandevu is not null)
            {
                if (mevcutRandevu.RandevuTarihi==randevuTarihi)
                {
                    randevuid=mevcutRandevu?.Id;
                }
            }
           

            var kayit = new MuayeneKaydi
            {
                BaslangicSaati=muayene.BaslangicSaati,
                ProtocolNo=muayene.ProtocolNo,
                DoktorNo=muayene.DoktorNo,
                PolNo= muayene.PolNo,
                HastaTc=muayene.HastaTc,
                MuayeneTarihi= muayene.MuayeneTarihi,
                RandevuId=randevuid
            };

            string aksiyonTipi = $"muayene oluşturma {kayit.HastaTc} tcli hastaya {kayit.MuayeneTarihi} tarihli " +
                $"{kayit.PolNo} numaralı pole muayene oluşturuldu";
            string EntityTipi = "MuayeneKayitlari";
            int entityId = kayit.ProtocolNo;
            logYaz(aksiyonTipi, entityId, EntityTipi);
            _repositoryManager.Muayene.MuayeneKaydiOlustur(kayit);
             await _repositoryManager.saveAsyc();
            var tetkik = await _repositoryManager.Muayene.PoliklinikMuaynesiGetir();
            if(tetkik != null)
            {
                var TedaviKaydiEkle = new TedaviKaydi()
                {
                    MuyaneId=kayit.Id,
                    doktorId=kayit.DoktorNo,
                    fiyat=tetkik.Fiyat,
                    tedaviAdi=tetkik.TetikAdi,
                    Odendi=false,
                    tedaviKodu=tetkik.Kodu,
                    prtokol=kayit.ProtocolNo
                };
                _repositoryManager.Muayene.TedaviKaydiEkle(TedaviKaydiEkle);
                await _repositoryManager.saveAsyc();
            }


            return new MuayeneKayitiOlusturDTO
            {
                Id=kayit.Id,
                BaslangicSaati=kayit.BaslangicSaati,
                ProtocolNo=kayit.ProtocolNo,
                DoktorNo=kayit.DoktorNo,
                PolNo=kayit.PolNo,
                HastaTc=kayit.HastaTc,
                MuayeneTarihi=kayit.MuayeneTarihi
            };
        }

        public async Task<RandevuOlusturDTO> RandevuOlusturAsync(RandevuOlusturDTO plan)
        {
            var RandevuGunu= DateOnly.FromDateTime(plan.RandevuTarihi);
            bool doktorIzinlimi =  _repositoryManager.Muayene.SeciliGundeDoktorunIzniVarmi(plan.DoktorNo, RandevuGunu, RandevuGunu);
            if(doktorIzinlimi)
            {
                throw new BadRequestException($"seçilen doktor {RandevuGunu} tarihinde izinlidir randevu alınamaz");
            }
            var tatilBlokParam = await _repositoryManager.SistemParametresi.GetirAsync("TATIL_KAYIT_BLOKLA");
            if(tatilBlokParam is null)
            {
                string paramName = "TATIL_KAYIT_BLOKLA";
                parametreEke(paramName);
            }
            if (tatilBlokParam != null && tatilBlokParam.Deger1?.ToUpperInvariant() == "EVET")
            {
                var yil = plan.RandevuTarihi.Year;
                var key = $"tatiller:{yil}";

                if (!_cache.TryGetValue(key, out HashSet<DateTime> set))
                {
                    var tatiller = await _repositoryManager.TatilRepository.TatilleriGetirAsync(yil);
                    set = tatiller.Select(t => t.Tarih.Date).ToHashSet();
                    _cache.Set(key, set, TimeSpan.FromDays(1));
                }

                if (set.Contains(plan.RandevuTarihi.Date))
                {
                    throw new ParamException("Resmi tatil günlerinde randevu kaydı oluşturamazsınız");
                }
            }
            if (plan == null)
                throw new BadRequestException("Randevu bilgilerini kontrol ediniz");

            if (plan.RandevuTarihi < DateTime.Now)
                throw new BadRequestException("Geçmiş tarihe randevu oluşturulamaz.");
            var doctorExists = await _repositoryManager.Muayene.doktorVarMI(plan.DoktorNo);
            if (!doctorExists)
                throw new NotFoundException("Doktor bilgisi bulunamadı");

            var polExists = await _repositoryManager.Muayene.polVarMI(plan.PolNo);
            if (!polExists)
                throw new NotFoundException("Poliklinik bilgisi bulunamadı");

            var patientExists = await _repositoryManager.Muayene.hastaVarmi(plan.HastaTc);
            if (!patientExists)
                throw new NotFoundException("Hasta bilgisi bulunamadı");
            // kirmizi liste
            var kirmiziListeParam = await _repositoryManager.SistemParametresi.GetirAsync("KIRMIZI_LISTE_HASTALARINI_RANDEVU_ALMASINI_ENGELLE");
            if(kirmiziListeParam is null)
            {
                parametreEke("KIRMIZI_LISTE_HASTALARINI_RANDEVU_ALMASINI_ENGELLE");
            }
            var kirmiziListeParamDeger = kirmiziListeParam?.Deger1?.ToUpper() ?? "HAYIR";
            if(kirmiziListeParamDeger=="EVET")
            {
                var kirmiziListeHastasi = await _repositoryManager.Muayene.KirmiziListeHastasınıGetir(plan.HastaTc);
                if(kirmiziListeHastasi!=null)
                {
                    int kirmiziListeYasakliAy = kirmiziListeHastasi.EklenmeTarihi.Month;
                    int mevcutAy = plan.RandevuTarihi.Month;
                    if(mevcutAy==kirmiziListeYasakliAy)
                    {
                        var ayAdi = DateTime.Today.ToString("MMMM", new CultureInfo("tr-TR"));
                        throw new BadRequestException($"{plan.HastaTc} TC numaralı hastanın, {ayAdi} ayı içerisinde randevu alınması kapatılmıştır");
                    }
                }
            }
            DayOfWeek randevuGunu = plan.RandevuTarihi.DayOfWeek;
            TimeSpan randevuSaati = plan.RandevuTarihi.TimeOfDay;
            TimeSpan randevuBitis = randevuSaati.Add(TimeSpan.FromMinutes(plan.SureDakika));

            var calismaPlani = await _repositoryManager.Muayene.CalismaPlaniGetirAsync(
                plan.DoktorNo, plan.PolNo, randevuGunu, randevuSaati, randevuBitis);

            if (calismaPlani == null)
                throw new BadRequestException("Uygun randevu saati bulunmamaktadır.");

            var calismaBaslangictanGecenDk = (randevuSaati - calismaPlani.BaslangicSaati).TotalMinutes;

            if (calismaBaslangictanGecenDk % calismaPlani.RandevuSuresiDk != 0)
                throw new BadRequestException(
                    $"Randevu saati uygun slotta değil. Lütfen {calismaPlani.RandevuSuresiDk} dakikalık aralıklarla seçim yapınız.");

            if (plan.SureDakika != calismaPlani.RandevuSuresiDk)
                throw new BadRequestException(
                    $"Randevu süresi {calismaPlani.RandevuSuresiDk} dakika olmalıdır.");

            DateTime yeniBaslangic = plan.RandevuTarihi;
            DateTime yeniBitis = plan.RandevuTarihi.AddMinutes(plan.SureDakika);

            var cakismaVar = await _repositoryManager.Muayene.CakisanRandevuVarMi(
                plan.DoktorNo, plan.PolNo, yeniBaslangic, yeniBitis);

            if (cakismaVar)
            {
                var randevuBekletmeParam = await _repositoryManager.SistemParametresi.GetirAsync("RANDEVU_BEKLETMEYI_KAPAT");
                if(randevuBekletmeParam is null)
                {
                    parametreEke("RANDEVU_BEKLETMEYI_KAPAT");
                }
                var randevuBekletmeParamDeger= randevuBekletmeParam?.Deger1?.ToString() ?? "HAYIR";
                if (plan.RandevuBekleme==true && randevuBekletmeParamDeger=="HAYIR")
                {
                    RandevuBekleyenHastalar randevuBekleyen = new RandevuBekleyenHastalar()
                    {
                        Bilgilendirme=false,
                        RandevuVerildi=false,
                        doktorNo=plan.DoktorNo,
                        polNo=plan.PolNo,
                        protokol=plan.ProtocolNo,
                        RandevuTarihi=plan.RandevuTarihi,
                        tcKimlik=plan.HastaTc
                    };
                    _repositoryManager.Muayene.RandevuBekletmeEkke(randevuBekleyen);
                    await _repositoryManager.saveAsyc();
                    throw new BadRequestException($"Bu saatte doktorun başka bir randevusu bulunmaktadır. {plan.RandevuTarihi} tarihli bekleme listesine alındınız" +
                        $"müsaitlik olursa size  bilgilendirme mail/sms gönderilcektir.");
                }
                else
                {
                    throw new BadRequestException("Bu saatte doktorun başka bir randevusu bulunmaktadır.");
                }
                    
            }
               

            var hastaAyniGunRandevu = await _repositoryManager.Muayene.HastaAyniGunRandevusuVarMi(
                plan.HastaTc, plan.DoktorNo, plan.RandevuTarihi);

            if (hastaAyniGunRandevu)
                throw new BadRequestException("Bu tarihte hastanın aynı doktora başka bir randevusu bulunmaktadır.");
            if (calismaPlani.YesilAlanZorunlu==true)
            {
                var poliklinik = await _repositoryManager.Muayene.PolGetir(plan.PolNo);
                if (poliklinik == null) throw new NotFoundException("Pol bulunamadı");
                DateTime CurrDate = DateTime.UtcNow;
                var yesilHasta = await _repositoryManager.Muayene.HastaYesilListeHastaGetir(plan.HastaTc, poliklinik.PolUzKod);
                if (yesilHasta == null) throw new NotFoundException("Yeşil listede hasta bulunamadı");
                int gecenGun = (CurrDate.Date - yesilHasta.EklenmeTarihi.Date).Days;
                var PolYesilAyarları = await _repositoryManager.Muayene.PoliklinikYesilListeAyarlarınıGetir(plan.PolNo);
                if (PolYesilAyarları is null) throw new NotFoundException("Poliklinik yeşil liste ayarları bulunamadı kontrol ediniz");
                if (gecenGun>PolYesilAyarları.gecerlilikSüresi) throw new BadRequestException("Yeşil liste süresi dolmuştur Yeniden başvuru gereklidir");
                yesilHasta.aktifMi=false;
            }

            var randevuOlustur = new Randevu
            {
                DoktorNo = plan.DoktorNo,
                PolNo = plan.PolNo,
                HastaTc = plan.HastaTc,
                ProtocolNo = plan.ProtocolNo,
                RandevuTarihi = plan.RandevuTarihi,
                SureDakika = plan.SureDakika,
                Notlar = plan.Notlar,
            };

            _repositoryManager.Muayene.RandevuOlustur(randevuOlustur);
            var hastaRandevuBekledenMi = await _repositoryManager.Muayene.RandevuTarihiVePoleGoreRandevuBekleyenHastayiGetir(plan.RandevuTarihi, plan.PolNo, plan.ProtocolNo);
            if(hastaRandevuBekledenMi is not null)
            {
                hastaRandevuBekledenMi.RandevuVerildi=true;
            }
            string aksiyonTipi = $"Randevu oluşturma {plan.HastaTc} tcli hastaya {plan.RandevuTarihi} tarihli randevu oluşturuldu";
            string EntityTipi = "randevular";
            int entityId = plan.ProtocolNo;
            logYaz(aksiyonTipi, entityId, EntityTipi);
            
            await _repositoryManager.saveAsyc();

            var mailParametre = await _repositoryManager.SistemParametresi.GetirAsync("EMAIL_GONDERME");
            if(mailParametre is null)
            {
                string paramName = "EMAIL_GONDERME";
                parametreEke(paramName);
            }
            if(mailParametre?.Deger1?.ToUpper()=="EVET" && int.Parse(mailParametre.Deger3)!=plan.PolNo)
            {
                return plan;
            }
            var mailHasta = await _repositoryManager.Patient.GetPatientByProtokolASycn(plan.ProtocolNo);
            if (mailHasta is null) throw new NotFoundException("Hastanın mailini bulunamadı");
            var mailDoktor = await _repositoryManager.Muayene.DoktoruGetir(plan.DoktorNo); 
            if (mailDoktor is null) throw new NotFoundException("doktora ait mail bulunamadı");
            if(!string.IsNullOrWhiteSpace(mailHasta.Email) && !string.IsNullOrWhiteSpace(mailDoktor.DoktorAd))
            {
                try
                {
                 
                    await _emailService.RandevuOnayMailiGonder(mailHasta.Email,
                        $"{mailHasta.Name} {mailHasta.Surname}",
                        $"{mailDoktor.DoktorAd}", plan.RandevuTarihi
                        );

                }
                catch(Exception ex)
                {
                    _logger.LogWarning(ex, "Randevu oluştu fakat mail gönderilemedi. ProtokolNo: {ProtokolNo}", mailHasta.Protocol);
                }
            }
            var smsRandevuParam = await _repositoryManager.SistemParametresi.GetirAsync("RANDEVU_SMS_BILGISI");
            if(smsRandevuParam is null)
            {
                string paramName = "RANDEVU_SMS_BILGISI";
                parametreEke(paramName);
            }
            if(smsRandevuParam != null && smsRandevuParam.Deger1?.ToUpper()=="EVET")
            {
                var hastaCepTelVarmi = await _repositoryManager.Muayene.hastaTelNoVarmi(plan.ProtocolNo);
                if(hastaCepTelVarmi)
                {
                    var mesaj = $"sayın hastamız {plan.RandevuTarihi} tarihine başarılı şekilde randevunuz alınmıştır.";
                    var cepNo = await _repositoryManager.Muayene.HastaCepTelefonGetir(plan.ProtocolNo);
                    if(cepNo!=null)
                    {
                        try
                        {
                            await _twilioSms.SmsGonderAsync(cepNo, mesaj);
                        }
                        catch(Exception ex)
                        {
                            _logger.LogInformation(ex, "Randevu oluştu fakat SMS gönderilemedi. Protokol: {Protokol}", plan.ProtocolNo);
                        }
                        
                    }
                }
            }
            return plan;
        }
        private async void logYaz(string aksiyonTipi, int entityid,string entitytipi)
        {
            var ipAdress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "İp adresi bulunamadı";
            var userStringId = _httpContextAccessor.HttpContext?.User?.FindFirst("UserID")?.Value;
            int? userId = int.TryParse(userStringId, out int parsedId) ? parsedId : null;
            var LoguYaz = new UserLog()
            {
                AksiyonTipi = aksiyonTipi,
                EntityTipi = entitytipi,
                UserId= userId,
                IpAdresi=ipAdress,
                EntityId=entityid
            };
            _repositoryManager.UserLogRepository.LoginLogYaz(LoguYaz);
        }
        public async Task<List<HastaRandevulariniGetirDTO>> HastaRandevulariniGetir(DateTime baslangic, DateTime bitis)
        {
            if (baslangic < new DateTime(1900, 1, 1) || bitis < new DateTime(1900, 1, 1))
            {
                throw new BadRequestException("Geçersiz tarih aralığı.");
            }
            if (baslangic > bitis)
            {
                throw new BadRequestException("Başlangıç tarihi bitişten büyük olamaz.");
            }

            var result = await _repositoryManager.Muayene.HastaRandevulariniGetir(baslangic, bitis);

            if (!result.Any())
                throw new NotFoundException("Seçilen tarih aralığında randevu bulunmamaktadır.");

            return result;
        }
        public async Task<List<HastaRandevulariniGetirDTO>> HastanınRandevulariniGetir(int protokol)
        {
            if (protokol<=0) throw new BadRequestException("Protokolü sıfırdan büyük olmalıdır");
            var hasta = await _repositoryManager.Muayene.hastaVarmiProtokol(protokol);
            if (!hasta) throw new NotFoundException("Hasta bulunamadı");

            var result = await _repositoryManager.Muayene.HastanınRandevulariniGetir(protokol);

            if (!result.Any())
                throw new NotFoundException("Seçilen hastanın  randevusu bulunmamaktadır.");

            return result;
        }
        public async Task<List<HastaninPoliklinikKayitlariDTO>> HastaninPoliklinikKayitlariniGetir(int protokol)
        {
            if (protokol <= 0) throw new BadRequestException("Protokolü sıfırdan büyük olmalıdır");
            var hasta = await _repositoryManager.Muayene.hastaVarmiProtokol(protokol);
            if (!hasta) throw new NotFoundException("Hasta bulunamadı");

            return await _repositoryManager.Muayene.HastaninPoliklinikKayitlariniGetir(protokol);
        }
        public async Task<Doctor>DoktoruPasifeAl(int doktor)
        {
            var doktorVarMi= await _repositoryManager.Muayene.doktorVarMI(doktor);
            if (!doktorVarMi) throw new NotFoundException("Doktor bulunamadı");
            var doktorBul = await _repositoryManager.Muayene.DoktoruGetir(doktor) ?? throw new NotFoundException("Doktor bilgisi bulunamadı");
            
            if(doktorBul.isActive==true)
            {
                var kontrol = await _repositoryManager.Muayene.DoktorIleriRandevuSorgula(doktor);
                if (kontrol!=0) throw new BadRequestException("Doktorun ileriki tarihte randevuları bulunmak önce onları kontrol ediniz");
                doktorBul.isActive=false;
            }
            else
            {
                doktorBul.isActive=true;
            }

                await _repositoryManager.saveAsyc();
            return doktorBul;
        }
        public async Task<Poliklinik> PoluPasifeAl(int polno)
        {
            var polVarMi = await _repositoryManager.Muayene.doktorVarMI(polno);
            if (!polVarMi) throw new NotFoundException("Doktor bulunamadı");
            var polBul = await _repositoryManager.Muayene.PolGetir(polno);
            if (polBul is null) throw new NotFoundException("Poliklinik bulunamadı");

            if (polBul.isActive==true)
            {
                var kontrol = await _repositoryManager.Muayene.PolIleriRandevuSorgula(polno);
                if (kontrol!=0) throw new BadRequestException("Doktorun ileriki tarihte randevuları bulunmak önce onları kontrol ediniz");
                polBul.isActive=false;
            }
            else
            {
                polBul.isActive=true;
            }

            await _repositoryManager.saveAsyc();
            return polBul;
        }
        public async Task DoktorGunlukProgramMailiGonderAsync(int doktorNo)
        {
         
            var randevular = await _repositoryManager.Muayene.DoktorRandevuHatirlatma(doktorNo);
            if (!randevular.Any()) throw new NotFoundException("Doktorun bugüne ait aktif randevusu bulunmamaktadır");

            var ilkKayit = randevular.First();
            var doktorAd = ilkKayit.doktorad;
            var doktorEmail = ilkKayit.doktormail;

            var htmlIcerik = MailIcerikOlustur(doktorAd, randevular);
            var konu = $"Günlük randevu programınız-{DateTime.Today:dd:MM:yyyy}";
            try
            {
                var mailGondermeParametre = await _repositoryManager.SistemParametresi.GetirAsync("EMAIL_GONDERME");
                if(mailGondermeParametre is null)
                {
                    string paramName = "EMAIL_GONDERME";
                    parametreEke(paramName);
                }
                if (mailGondermeParametre != null
                    && mailGondermeParametre.Deger1?.ToUpper() == "EVET"
                    && int.TryParse(mailGondermeParametre.Deger4, out var hedefDoktorNo)
                    && hedefDoktorNo != doktorNo)

                {
                    return;
                }
                    await _emailService.MailGonderAsync(doktorEmail, konu, htmlIcerik);
            }
            catch(Exception ex)
            {
                _logger.LogWarning($"doktor randevu programı bilgileri mail olarak gönderilemedi \n {ex} "+DateTime.Now);
            }
           
            
        }
        private string MailIcerikOlustur(string doktorAd, List<DoktorRandevuHatirlatmaEmailDTO> randevular)
        {
            var satirlar = string.Join("", randevular.Select((r, i) => $@"
            <tr style='background:{(i % 2 == 0 ? "#f9f9f9" : "#ffffff")};'>
                <td style='padding:10px;border:1px solid #ddd;'>{r.randevutarihi:HH:mm}</td>
                <td style='padding:10px;border:1px solid #ddd;'>{r.hastaad} {r.hastsoyad}</td>
                <td style='padding:10px;border:1px solid #ddd;'>{r.polad}</td>
            </tr>"));

            return $@"
            <div style='font-family:Arial,sans-serif;max-width:700px;'>
                <h2>Sayın Dr. {doktorAd}</h2>
                <p>{DateTime.Today:dd MMMM yyyy} tarihli randevu programınız:</p>
                <table style='border-collapse:collapse;width:100%;'>
                    <thead>
                        <tr style='background:#4a90e2;color:white;'>
                            <th style='padding:12px;text-align:left;'>Saat</th>
                            <th style='padding:12px;text-align:left;'>Hasta</th>
                            <th style='padding:12px;text-align:left;'>Poliklinik</th>
                        </tr>
                    </thead>
                    <tbody>{satirlar}</tbody>
                </table>
                <p>Toplam: <strong>{randevular.Count} randevu</strong></p>
            </div>";
        }
        public async Task<Randevu>RandevuIptalAsync(int randevuId,int iptalnedeni,string? iptalAciklama, bool personelMi)
        {
            var iptalNedeni = await _repositoryManager.SistemParametresi.RandevuIptalNedenleriniGetirId(iptalnedeni);

            if (iptalNedeni is null) 
                throw new NotFoundException("Seçilen iptal nedeni bulunamadı.");

            if (!iptalNedeni.Aktif)
                throw new BadRequestException("Bu iptal nedeni artık kullanılmıyor.");
           if(personelMi && iptalNedeni.SadeceHastaGirer)
            {
                throw new BadRequestException("Seçilen iptal nedenini sadece hastalar girebilir");
            }
            if (iptalNedeni.AciklamaZorunlu && string.IsNullOrWhiteSpace(iptalAciklama))
                throw new BadRequestException("Bu iptal nedeni için açıklama zorunludur.");
            var randevu= await _repositoryManager.Muayene.GetRandevuById(randevuId);
            if (randevu == null) throw new NotFoundException("Ranevu bilgileri bulunamadı");
            if (randevu.RandevuTarihi<DateTime.Now.Date) throw new BadRequestException("Randevu tarihi geçmiş olan randevu iptal edilemez");
             randevu.iptal=true;
            randevu.RandevuIptalNedeni=iptalAciklama;
            randevu.RandevuIptalNedeniId=iptalNedeni.Id;
            await _repositoryManager.saveAsyc();
            var randevuIptalMailParam = await _repositoryManager.SistemParametresi.GetirAsync("RANDEVU_IPTAL_MAILI_GONDER");
            if(randevuIptalMailParam is null)
            {
                string paramName = "RANDEVU_IPTAL_MAILI_GONDER";
                parametreEke(paramName);
            }
            if(randevuIptalMailParam != null && randevuIptalMailParam.Deger1?.ToUpper()=="EVET")
            {
                var hasta = await _repositoryManager.Patient.GetPatientByProtokolASycn(randevu.ProtocolNo);
                string mesaj = $"Sayın hastamız{hasta.Name} {hasta.Surname} {randevu.RandevuTarihi} tarihli randevunuz iptal edilmiştir. Sağlıklı günler dileriz ";
                string konu = "Randevu iptali";
                if(!string.IsNullOrWhiteSpace(hasta.Email))
                {
                    try
                    {
                        await _emailService.MailGonderAsync(hasta.Email, konu, mesaj);
                    }
                    catch
                    {
                        _logger.LogWarning("Randevu iptal edildi mail gönderilemedi");
                    }
                }

            }
            var randevuIptalSmsParam = await _repositoryManager.SistemParametresi.GetirAsync("RANDEVU_IPTAL_SMS");
            if(randevuIptalSmsParam != null && randevuIptalSmsParam.Deger1?.ToUpper()=="EVET")
            {
                var hasta = await _repositoryManager.Patient.GetPatientByProtokolASycn(randevu.ProtocolNo);
                if(!string.IsNullOrWhiteSpace(hasta.Phone))
                {
                    try
                    {
                        string mesaj = $"Sayın hastamız{hasta.Name} {hasta.Surname} {randevu.RandevuTarihi} tarihli randevunuz iptal edilmiştir. Sağlıklı günler dileriz ";
                        await _twilioSms.SmsGonderAsync(hasta.Phone, mesaj);
                    }
                    catch
                    {
                        _logger.LogWarning("Randevu iptal edildi sms gönderilemedi");
                    }
                }
            }
            return randevu;
        }
        public async Task<List<RandevuluHastalarinBilgilerDTO>> RandevuluHastaBilgileriniGetir(
            DateTime basla, DateTime bitis, bool muayeneOldumu)
        {
            if (basla == default || bitis == default)
                throw new BadRequestException("Başlangıç ve bitiş tarihi zorunludur.");

            if (bitis < basla)
                throw new BadRequestException("Bitiş tarihi başlangıç tarihinden küçük olamaz.");

            if ((bitis - basla).TotalDays > 366)
                throw new BadRequestException("Tarih aralığı en fazla 1 yıl olabilir.");

            var list = await _repositoryManager.Muayene.RandevuluHastaBilgileri(basla, bitis, muayeneOldumu);

            if (list == null || !list.Any())
                throw new NotFoundException("Randevulu hasta bilgileri bulunamadı.");

            return list;
        }
        public async Task<teshisler>TeshisEkle(int muayeneId,string teshis)
        {
            var muayene = await _repositoryManager.Muayene.GetMuayeneById(muayeneId);
            if (muayene == null) throw new NotFoundException("Muayene kaydı bulunmadı");
            if (muayene.BitisSaati is not null) throw new BadRequestException("Muayene onay verilmiştir teşhis eklenemez");
            var muayeneTeshis= await _icdApiManager.TaniAraAsync(teshis);
            if (muayeneTeshis == null || muayeneTeshis.Count == 0) throw new NotFoundException("Teşhis bulunamadı");
            var ilkTeshis = muayeneTeshis.First();
            bool teshisDahaOnceEklenmisMi = await _repositoryManager.Muayene.MuayenedeAyniTeshisdenVarmi(muayeneId, ilkTeshis.TheCode);
            if (teshisDahaOnceEklenmisMi) throw new BadRequestException($"{ilkTeshis.TheCode} {ilkTeshis.Title} bu teşhis hastanın " +
                $"{muayeneId} numaralı muayene kaydında zaten mevcut.");

            var muayeneTeshisEkle = new teshisler()
            {
                muayeneId=muayene.Id,
                teshisAd=ilkTeshis.Title,
                teshisKod=ilkTeshis.TheCode
            };
            
            _repositoryManager.Muayene.teshisEkle(muayeneTeshisEkle);
            logYaz("TeshisEkleme", muayeneId, "Teşhis");
            await _repositoryManager.saveAsyc();
            return muayeneTeshisEkle;
        }
        public async Task<int>MuayeneKapat(int id)
        {
            var teshisZorunluParam = await _repositoryManager.SistemParametresi.GetirAsync("TESHIS_OLMADAN_MUAYENE_KAPATMA");
            if(teshisZorunluParam is null)
            {
                string paramName = "TESHIS_OLMADAN_MUAYENE_KAPATMA";
                parametreEke(paramName);
            }
            var teshisParamDeger = teshisZorunluParam?.Deger1?.ToUpper() ?? "HAYIR";
            if (id<=0) throw new BadRequestException("Muayene başlık id'si giriniz");
            var muayene = await _repositoryManager.Muayene.GetMuayeneById(id);
            if (muayene == null) throw new BadRequestException("Muayene Kaydı bulunamadı");
            if(muayene.BitisSaati is null)
            {
                if(teshisParamDeger=="EVET")
                {
                    bool teshishVarmı =  await _repositoryManager.Muayene.MuayenedeTeshisVarMı(muayene.Id);
                    if(!teshishVarmı==true)
                    {
                        throw new BadRequestException("Muayene'ye teşhis eklemeden sonlandıramazsınız");
                    }
                }
                var dahiliyeParametre = await _repositoryManager.SistemParametresi.GetirAsync("DAHILEYE_POLLERI_BELIRLI_TEDAVILER_OLMADAN_KAPANMASIN");
                if (dahiliyeParametre is null)
                {
                    parametreEke("dahiliyeParametre");
                }
                var dahiliyeParamDeger = dahiliyeParametre?.Deger1?.ToUpper() ?? "HAYIR";
                if (dahiliyeParamDeger=="EVET")
                {
                    var servis = await _repositoryManager.Muayene.PoliklinikGetirById(muayene.PolNo);
                    if (servis!=null && servis.PolUzKod==PoliklinikEnum.UzmanlikBransi.IcHastaliklari)
                    {
                        var sutKodlari = (dahiliyeParametre?.Deger2 ?? string.Empty).Split(new[] { ',', ';', '|', ' ' },
                        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
                        if (sutKodlari.Count() > 0)
                        {
                            bool tedavilerEklenmisMi = await _repositoryManager.Muayene.MuayenedeBelirliTedavilerVarmiList(muayene.Id, sutKodlari);
                            if (!tedavilerEklenmisMi)
                            {
                                throw new ParamException($"İç hastalıkları branşlarına kayıtlı servislerde {string.Join(", ", sutKodlari)} bakanlık kodlu tedaviler eklenmeden muayene kapatılmaz");
                            }
                        }
                    }
                }
                var now = DateTime.Now;
                TimeSpan bitisSaati = new TimeSpan(now.Hour, now.Minute, now.Second);
                muayene.BitisSaati= bitisSaati;
                logYaz($"muayeneOnay bitis Saati: {bitisSaati}", muayene.Id, "muayene");
                var muayeneSonrasiDeperlendirmeParametre = await _repositoryManager.SistemParametresi.GetirAsync("MUAYENE_SONRASI_DEGERLENDIRME");
                if(muayeneSonrasiDeperlendirmeParametre is null)
                {
                    parametreEke("muayeneSonrasiDeperlendirmeParametre");
                }
                var degerlendirmeParametreDeger = muayeneSonrasiDeperlendirmeParametre?.Deger1?.ToUpper()??"HAYOR";
                if(degerlendirmeParametreDeger=="EVET")
                {
                    MuayeneDegerlendirmeMailiGonder(id);
                }
            }
            else
            {
                muayene.BitisSaati=null;
            }

              await _repositoryManager.saveAsyc();
             return id;
        }
        private void MuayeneDegerlendirmeMailiGonder(int muayeneId)
        {
            var muayene = _repositoryManager.Muayene.MuayenesiDegerlendirilcekKaydiGetir(muayeneId);
            if(muayene!=null)
            {
                var hasta = _repositoryManager.Patient.GetPatientByProtokol(muayene.ProtocolNo);
                if(hasta!=null && hasta.Email!=null)
                {
                    string mail = hasta.Email;
                    string konu = "Muayene sonrası değerlendir hk";
                    string mesaj = $"{muayene.MuayeneTarihi} tarihli muayeniz için, Muayene değerlendirme sekmesinden, muayenenizi değerlendirebilirsiniz. Sağlıklı günler dileriz. ";
                    _emailService.MailGonder(mail,konu,mesaj);
                }
            }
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
        public async Task<TaahütnameDTO> TaahütnameEkleAsync(TaahütnameEkleDTO taahütname)
        {
            if (taahütname is null) throw new BadRequestException("Taahütname bilgileri boş olamaz");
            var muayeneKayi= await _repositoryManager.Muayene.GetMuayeneById(taahütname.MuayeneId);
            if (muayeneKayi==null) throw new NotFoundException("Tedavi Kaydı bulunamadı");
            double toplamBorc = await _repositoryManager.Muayene.MuayeneKaydininToplamBorucunuGetir(taahütname.MuayeneId);
            if (toplamBorc<=0) throw new BadRequestException($"Hastanın {taahütname.MuayeneId} numaralı muayene kaydında borç bulunmamaktadır.");
            bool taahütKontrol = await _repositoryManager.Muayene.iptalOlmayanTaahütüVarmi(taahütname.MuayeneId);
            if(taahütKontrol is true)
            {
                throw new BadRequestException("İlgili kaydın iptal edilmemiş taahütnamesi bulunmaktadır önce onu iptal ediniz");
            }
            var result = new Taahütname
            {
                TahütTarihi=DateTime.UtcNow,
                BilgilendirmeMail=false,
                BilgilendirmeSms=false,
                SonOdemeTarihi=taahütname.SonOdemeTarihi,
                MuayeneId=taahütname.MuayeneId,
                ToplamBorc=toplamBorc,
                iptal=false,
                odendi=false
            };
            _repositoryManager.Muayene.TahütnameEKle(result);
            await _repositoryManager.saveAsyc();
            return  new TaahütnameDTO
            {
                TahütTarihi=result.TahütTarihi,
                BilgilendirmeMail=result.BilgilendirmeMail,
                BilgilendirmeSms=result.BilgilendirmeSms,
                SonOdemeTarihi=result.SonOdemeTarihi,
                MuayeneId=result.MuayeneId,
                ToplamBorc=result.ToplamBorc,
                iptal=result.iptal,
                odendi=result.odendi
            };
        }
        public async Task<List<HastaTaahütnameListeDTO>> HastaninTaahütnameleriniGetirAsync(int protokol)
        {
            if (protokol <= 0) throw new BadRequestException("Protokol sıfırdan büyük olmalıdır");
            var hasta = await _repositoryManager.Muayene.hastaVarmiProtokol(protokol);
            if (!hasta) throw new NotFoundException("Hasta bulunamadı");
            return await _repositoryManager.Muayene.HastaninTaahütnameleriniGetir(protokol);
        }
        public async Task<TaahütnameGuncelleDTO> TaahütnameGuncelleAsync(TaahütnameGuncelleDTO model)
        {
            if (model is null) throw new BadRequestException("Taahütname bilgileri boş olamaz");
            var taahütname = await _repositoryManager.Muayene.TaahütnameIdIleGetir(model.Id)
                ?? throw new NotFoundException("Taahütname bulunamadı");
            if (taahütname.iptal) throw new BadRequestException("İptal edilmiş taahütname güncellenemez");
            if (taahütname.odendi) throw new BadRequestException("Ödenmiş taahütname güncellenemez");
            if (model.SonOdemeTarihi.Date < taahütname.TahütTarihi.Date)
                throw new BadRequestException("Son ödeme tarihi taahütname tarihinden önce olamaz");

            if (taahütname.SonOdemeTarihi.Date != model.SonOdemeTarihi.Date)
            {
                taahütname.SonOdemeTarihi = model.SonOdemeTarihi;
                // Vade değiştiği için hatırlatma job'u yeni tarihte tekrar bilgilendirsin.
                taahütname.BilgilendirmeSms = false;
                taahütname.BilgilendirmeMail = false;
                await _repositoryManager.saveAsyc();
            }
            return model;
        }
        public async Task TaahütnameIptalAsync(int id)
        {
            var taahütname = await _repositoryManager.Muayene.TaahütnameIdIleGetir(id)
                ?? throw new NotFoundException("Taahütname bulunamadı");
            if (taahütname.iptal) throw new BadRequestException("Taahütname zaten iptal edilmiş");
            if (taahütname.odendi) throw new BadRequestException("Ödenmiş taahütname iptal edilemez");
            taahütname.iptal = true;
            await _repositoryManager.saveAsyc();
        }
        public async Task<OdemeYapDTO> OdemeYap(OdemeYapDTO odeme)
        {
            if (odeme is null) throw new BadRequestException("Odeme bilgileri boş olamaz");
            if (odeme.odemeToplam<=0) throw new BadRequestException("Ödeme fiyat bilgisi sıfırdan büyük olmalıdır");
            if (odeme.odeme==odemeTipiEnum.OdemeEnum.tedaviBazli) 
            {
                var toplamBorc = await _repositoryManager.Muayene.TedaviKaydininToplamBorucunuGetir(odeme.TedaviId);
                if (odeme.odemeToplam>toplamBorc) throw new BadRequestException("Ödeme toplam borçtan büyük olamaz");
                if (toplamBorc <=0) throw new BadRequestException("Tedavini Borcu bulunmamaktadır");
                if (odeme.odemeToplam!=toplamBorc)
                {
                    throw new BadRequestException("Odeme Fiyat bilgisi eşit değildir");
                }
                var odemeUpdate = await _repositoryManager.Muayene.SingleTedaviKaydiGetir(odeme.TedaviId);
                if (odemeUpdate!= null)
                {
                    odemeUpdate.Odendi=true;
                }
                var InsertOdeme = new odeme
                {
                    muayeneId=odeme.muayeneId,
                    odemeToplam=odeme.odemeToplam,
                    odemeTarihi=DateTime.UtcNow
                };
                _repositoryManager.Muayene.OdemeYap(InsertOdeme);
            }
            else if(odeme.odeme==odemeTipiEnum.OdemeEnum.toplamMuayene)
            {
                var toplamBorc = await _repositoryManager.Muayene.MuayeneKaydininToplamBorucunuGetir(odeme.muayeneId);
                if(toplamBorc<=0)
                {
                    throw new BadRequestException("Muayene Kaydının borcu bulunmamaktadır");

                }
                if (odeme.odemeToplam>toplamBorc) throw new BadRequestException("Ödeme toplam borçtan büyük olamaz");
                if (odeme.odemeToplam<toplamBorc) throw new BadRequestException("Ödeme muayenenin toplam borcundan küçük olamaz");
                if(odeme.odemeToplam==toplamBorc)
                {
                    var InsertOdeme = new odeme
                    {
                        muayeneId=odeme.muayeneId,
                        odemeToplam=odeme.odemeToplam,
                        odemeTarihi=DateTime.UtcNow
                    };
                    _repositoryManager.Muayene.OdemeYap(InsertOdeme);
                    var odenecekTedaviler = await _repositoryManager.Muayene.MuayeneKaydininOdenecekTedavileri(odeme.muayeneId);
                    foreach(var tedavi in odenecekTedaviler)
                    {
                        tedavi.Odendi=true;
                    }
                }
            }
            
            var otoTaahütnameOdemeParam = await _repositoryManager.SistemParametresi.GetirAsync("ODEME_SONRASI_OTOMATIK_TAAHUTNAME_ODENDI_YAP");
            if (otoTaahütnameOdemeParam is null)
            {
                parametreEke("ODEME_SONRASI_OTOMATIK_TAAHUTNAME_ODENDI_YAP");
            }
            var paramDeger = otoTaahütnameOdemeParam?.Deger1?.ToUpper() ?? "HAYIR";
            if (paramDeger =="EVET")

            {
                var taahütname = await _repositoryManager.Muayene.taahütnameGetir(odeme.muayeneId);
                if (taahütname != null && taahütname.odendi==false)
                {
                    if (taahütname.ToplamBorc==odeme.odemeToplam)
                    {
                        taahütname.odendi=true;
                    }
                }
            }
            await _repositoryManager.saveAsyc();
            return new OdemeYapDTO
            {
                muayeneId=odeme.muayeneId,
                odemeToplam=odeme.odemeToplam
            };
            
        }
        public async Task<OdemeIptalDTO>OdemeIade(OdemeIptalDTO odemeIptal)
        {
            if (odemeIptal == null) throw new BadRequestException("Ödeme tipini kontrol ediniz");
            var tahhütnameKontrol = await _repositoryManager.Muayene.taahütnameGetir(odemeIptal.muyaneId);
            if(tahhütnameKontrol is not null && tahhütnameKontrol.iptal==false)
            {
                throw new BadRequestException("Muayenenin aktif taahütnamesi bulunmaktadır. Önce onu iptal ediniz");
            }
            if (odemeIptal.odemeIptalTipi==odemeTipiEnum.OdemeEnum.tedaviBazli)
            {
                if (odemeIptal.tedaviId.HasValue)
                {


                    var tedavi = await _repositoryManager.Muayene.SingleTedaviKaydiGetir(odemeIptal.tedaviId.Value);
                    if (tedavi !=null && tedavi.Odendi==true)
                    {
                        tedavi.Odendi=false;
                    }
                }
            }else if(odemeIptal.odemeIptalTipi==odemeTipiEnum.OdemeEnum.toplamMuayene)
            {
                var muayenedekiTedaviler = await _repositoryManager.Muayene.MuayeneKaydininOdemesiIptalEdilecekTedavileri(odemeIptal.muyaneId);
                if(muayenedekiTedaviler is not null && muayenedekiTedaviler.Count>0)
                {
                    foreach(var tedavi in muayenedekiTedaviler)
                    {
                        tedavi.Odendi = false;
                    }
                }
            }
            await _repositoryManager.saveAsyc();
            return new OdemeIptalDTO
            {
                muyaneId=odemeIptal.muyaneId,
                odemeIptalTipi=odemeIptal.odemeIptalTipi,
                tedaviId=odemeIptal.tedaviId
            };
        }
        public async Task<TedaviEkleDTO> MuayeneyeTedaviEKle(TedaviEkleDTO giris)
        {
            var muayene = await _repositoryManager.Muayene.GetMuayeneById(giris.MuyaneId);
            if (muayene == null) throw new NotFoundException("Muayene Kaydı Bulunamadı");
            if (muayene.BitisSaati is not null) throw new BadRequestException("Muayene onayı verilmiş kayda tetkik eklenemez");
            var tedavi = new Tetkikler();
            if(!string.IsNullOrEmpty(giris.tedaviAdi))
            {
                 tedavi = await _repositoryManager.Muayene.TetkikGetir(giris.tedaviAdi);
            }
            else if(!string.IsNullOrEmpty(giris.tedaviKodu))
            {
                tedavi = await _repositoryManager.Muayene.TetkikGetir(giris.tedaviKodu);
            }
            if (tedavi is null) throw new NotFoundException("tetkik bilgisi bulunamadı");
            var mükerrerTetkikGirisParam = await _repositoryManager.SistemParametresi.GetirAsync("MUKERRER_TETKIK_GIRISI");
            if(mükerrerTetkikGirisParam is null)
            {
                parametreEke("MUKERRER_TETKIK_GIRISI");
            }
            var mükerrerParamD1= mükerrerTetkikGirisParam?.Deger1?.ToUpper() ?? "HAYIR";
            if(mükerrerParamD1=="HAYIR")
            {
                bool tetkikDahaOncedenIslenmiMı = await _repositoryManager.Muayene.MuayenedeTetkikDahaOncedenIslenmisMı(tedavi.Kodu, giris.MuyaneId);
                if (tetkikDahaOncedenIslenmiMı)
                {
                    throw new BadRequestException($"Tetkik {giris.MuyaneId} idli muayene'ye daha önceden işlenmiştir. Yenisi eklenemez");
                }
            }
            var taahütnameVarMi = await _repositoryManager.Muayene.taahütnameGetir(giris.MuyaneId);
            if (taahütnameVarMi is not null)
            {
              var taahütnameliKaydaTedaviEkleParam = await _repositoryManager.SistemParametresi.GetirAsync("TAAHUTNAMELI_MUAYENEYE_TEDAVI_GIRISI");
                if (taahütnameliKaydaTedaviEkleParam is null)
                {
                    parametreEke("TAAHUTNAMELI_MUAYENEYE_TEDAVI_GIRISI");
                }
                var taahütnameParamDeger = taahütnameliKaydaTedaviEkleParam?.Deger1?.ToUpper() ?? "HAYIR";
                if (taahütnameParamDeger=="EVET")
                {
                    var toplamBorc = taahütnameVarMi.ToplamBorc;
                    var yeniBorc = toplamBorc+tedavi.Fiyat;
                    taahütnameVarMi.ToplamBorc = yeniBorc;
                    string konu = "Taahütname Fiyat değişikliği hk.";
                    string mesaj = $"{muayene.MuayeneTarihi} tarihli muayenenize yeni tetkikler eklenmiştir.  {taahütnameVarMi.TahütTarihi} tarihli taahütname" +
                        $"toplam borcu {taahütnameVarMi.ToplamBorc} olmuştur.";
                    var hasta = await _repositoryManager.Muayene.HastaBilgisiGetir(muayene.ProtocolNo);
                    var paramD2 = taahütnameliKaydaTedaviEkleParam?.Deger2?.ToUpper() ?? "HAYIR";
                    var paramD3 = taahütnameliKaydaTedaviEkleParam?.Deger3?.ToUpper() ?? "HAYIR";
                    if(paramD2 =="EVET" && hasta.Email is not null)
                    {
                        try
                        {
                            await _emailService.MailGonderAsync(hasta.Email, konu, mesaj);
                        }
                        catch(Exception ex)
                        {
                            _logger.LogWarning("HATA---------------------------");
                            _logger.LogWarning($"{ex}");
                        }
                    }
                    else if(paramD3=="EVET" && hasta.Phone is not null)
                    {
                       try
                        {
                            await _twilioSms.SmsGonderAsync(hasta.Phone, mesaj);
                        }
                          catch(Exception ex)
                        {
                            _logger.LogWarning($"{ex}");
                        }
                    }
                }
                else
                {
                    throw new BadRequestException("Taahütnamesi olan kayıta tedavi ekleyemezsiniz önce onu iptal edin");
                }
            }
          
            var insertTedavi = new TedaviKaydi()
            {
                doktorId=muayene.DoktorNo,
                MuyaneId=muayene.Id,
                fiyat=tedavi.Fiyat,
                Odendi=false,
                prtokol=muayene.ProtocolNo,
                tedaviAdi=tedavi.TetikAdi,
                tedaviKodu=tedavi.Kodu
            };
            _repositoryManager.Muayene.TedaviKaydiEkle(insertTedavi);
            await _repositoryManager.saveAsyc();
            return new TedaviEkleDTO
            {
                MuyaneId=insertTedavi.MuyaneId,
                tedaviAdi=insertTedavi.tedaviAdi,
                tedaviKodu=insertTedavi.tedaviKodu
            };
        }
        public async Task<DoktorIzınOlusturDTO>DoktorIzınOlusturAsync(DoktorIzınOlusturDTO model)
        {
            if (model is null) throw new BadRequestException("Doktor izin bilgileri boş olamaz");
            var doktorVarmi = await _repositoryManager.Muayene.doktorVarMI(model.DoktorNo);
            if (doktorVarmi==false) throw new NotFoundException("Doktor bilgisi bulunamaadı");
            if (model.IzinBaslangic < DateOnly.FromDateTime(DateTime.UtcNow))
            {
                throw new BadRequestException("İzin başlangıç tarihi bugünden küçük olamaz");
            }
            if(model.IzinBaslangic>model.IzinBitis)
            {
                throw new BadRequestException("İzin başlangıç tarihi bitiş tarihinden büyük olamaz");

            }
            if(model.IzinBitis<model.IzinBitis)
            {
                throw new BadRequestException("İzin bitiş tarihi başlangç tarihinden küçük olamaz");

            }
            DateOnly maxIzın = new DateOnly(2030, 12, 31);
            if(model.IzinBitis>=maxIzın)
            {
                throw new BadRequestException("İzin bitiş tarihini anlanmı girin");
            }
            var cakismaKontrolü= _repositoryManager.Muayene.SeciliGundeDoktorunIzniVarmi(model.DoktorNo,model.IzinBaslangic,model.IzinBitis);
            if(cakismaKontrolü==true)
            {
                throw new BadRequestException("Doktorun seçilen tarihlerde izni bulunmaktadır");
            }
            var InsertDB = new DoktorIzın()
            {
                DoktorNo=model.DoktorNo,
                Aciklama=model.Aciklama,
                Iptal=false,
                IzinBaslangic=model.IzinBaslangic,
                IzinBitis=model.IzinBitis
            };
            _repositoryManager.Muayene.DoktorIzınEkle(InsertDB);
            await _repositoryManager.saveAsyc();
            return new DoktorIzınOlusturDTO()
            {
                Aciklama = InsertDB.Aciklama,
                IzinBaslangic=InsertDB.IzinBaslangic,
                IzinBitis = InsertDB.IzinBitis,
                DoktorNo= InsertDB.DoktorNo
            };
        }

        public async Task<CalismaPlaniKopyala> CalismaPlaniKopyala(CalismaPlaniKopyala model)
        {
            if (model == null) throw new BadRequestException("Çalışma planı bilgilerini girmek zorunludur");
            var calismaPlani = _repositoryManager.Muayene.CalismaPlaniGetir(model.CalismaPlaniId);
            if(calismaPlani==null)
            {
                throw new NotFoundException("Doktor çalışma listesi bulunamadı");
            }
            if(calismaPlani.IsActive==false)
            {
                throw new BadRequestException("İptal olan çalışma planı kopyalanamaz");
            }
                var yeniCalismaPlani = new CalismaPlaniOlusturDTO()
                {
                    DoktorNo=calismaPlani.DoktorNo,
                    BaslangicSaati=calismaPlani.BaslangicSaati,
                    RandevuSuresiDk=calismaPlani.RandevuSuresiDk,
                    GunAdi=model.yeniGün,
                    BitisSaati=calismaPlani.BitisSaati,
                    PolNo=calismaPlani.PolNo
                };

                await CalismaPlaniOlusturAsync(yeniCalismaPlani);
                return new CalismaPlaniKopyala
                {
                    CalismaPlaniId=model.CalismaPlaniId,
                    yeniGün=model.yeniGün
                };
            
            
        }
        public async Task<CalismaPlaniKopyalaBransBazliDTO> BransBazliCalismaPlaniKopyalaAsync(CalismaPlaniKopyalaBransBazliDTO model)
        {
            if (model == null) throw new BadRequestException("Çalışma planı bilgileri boş olamaz");
            var uygulanacakDoktor = await _repositoryManager.Muayene.DoktoruGetir(model.DoktorNumara);
            if(uygulanacakDoktor is null)
            {
                throw new BadRequestException("Uygulanacak doktor bilgisi bulunamadı");
            }
            var calismaPlani = _repositoryManager.Muayene.CalismaPlaniGetir(model.CalismaPlaniId);
            if (calismaPlani == null) throw new NotFoundException("Çalışma planı bulunamadı");
            var kopyalanacakDoktorBilgisi= await _repositoryManager.Muayene.DoktoruGetir(calismaPlani.DoktorNo);
            if (kopyalanacakDoktorBilgisi is null)
            {
                throw new BadRequestException("bilgisi kopyalanacak doktor bilgisi bulunamadı");
            }
            if (uygulanacakDoktor.doktorUzKod!=kopyalanacakDoktorBilgisi.doktorUzKod)
            {
                throw new BadRequestException("Branş bazlı çalışma planı kopyalamak için doktorların aynı uzmanlık kodu olması gerekmektedir.");
            }
            if (calismaPlani.IsActive==false)
            {
                throw new BadRequestException("İptal olan çalışma planı kopyalanamaz");
            }
            var yeniCalismaPlani = new CalismaPlaniOlusturDTO()
            {
                DoktorNo=model.DoktorNumara,
                BaslangicSaati=calismaPlani.BaslangicSaati,
                RandevuSuresiDk=calismaPlani.RandevuSuresiDk,
                GunAdi=model.YeniGün,
                BitisSaati=calismaPlani.BitisSaati,
                PolNo=calismaPlani.PolNo
            };
            await CalismaPlaniOlusturAsync(yeniCalismaPlani);
            return new CalismaPlaniKopyalaBransBazliDTO
            {
                CalismaPlaniId=model.CalismaPlaniId,
                YeniGün=model.YeniGün
            };
        }
        public async Task<PoliklinikYesilAlanAyarlarıEkleDto> PoliklinikYesilAlanAyariEkle(PoliklinikYesilAlanAyarlarıEkleDto model)
        {
            if (model is null) throw new BadRequestException("Ayar bilgileri boş olamaz");
            if (model.gecerlilikSüresi<=0) throw new BadRequestException("Geçerlililik süresi sıfırdan büyük olmalıdır");
            var polVarmi = await _repositoryManager.Muayene.polVarMI(model.polNo);
            if (polVarmi==false) throw new BadRequestException("Poliklinik bilgisi bulunamadı");
            var dahaOnceEklendiMi = await _repositoryManager.Muayene.PoliklinikYesilAlanVarmı(model.polNo);
            if(dahaOnceEklendiMi==true)
            {
                throw new BadRequestException("İlgili polikliniğin ayarı mevcuttur yenisi eklenemez güncelleme yapınız");
            }
            var InsertDb = new PoliklinikYesilAlanAyarları()
            {
                gecerlilikSüresi=model.gecerlilikSüresi,
                polNo=model.polNo
            };
            _repositoryManager.Muayene.PoliklinikYesilAlanAyarlarıEkle(InsertDb);
            _repositoryManager.Save();
            return new PoliklinikYesilAlanAyarlarıEkleDto()
            {
                gecerlilikSüresi=InsertDb.gecerlilikSüresi,
                polNo=InsertDb.polNo
            };

        }
        public async Task<YesilListeyeHastaEkleDTO> YesilListeyeHastaEkleAsync(YesilListeyeHastaEkleDTO model)
        {
            if(model==null) throw new BadRequestException("Bilgiler eksik eklenemez");
            var hastaBilgileri = await _repositoryManager.Muayene.HastaBilgisiGetirTC(model.hastaTc);
            if (hastaBilgileri==null) throw new NotFoundException("Hasta bilgileri bulunamadı");
            var doktorBilgileri = await _repositoryManager.Muayene.DoktoruGetirTc(model.EkleyenDoktorTC);
            if (doktorBilgileri==null) throw new NotFoundException("Doktor bilgileri bulunamadı");
            if (model.EklenmeTarihi<DateTime.UtcNow) throw new BadRequestException("Yeşil listeye geçmiş tarihli ekleyemezsin");
            var kayıtKontrol = DateTime.UtcNow.AddYears(1);
            if (model.EklenmeTarihi>=kayıtKontrol) throw new BadRequestException("Bir  yıl sonrasına yeşil alan eklemesi yapılmaz");
            var muayeneGetir = await _repositoryManager.Muayene.GetMuayeneById(model.muayeneId);
            if (muayeneGetir==null) throw new NotFoundException("Muayene kaydı bulunamadı");
            var muayeneDoktoru = await _repositoryManager.Muayene.DoktoruGetir(muayeneGetir.DoktorNo);
            if (muayeneDoktoru == null) throw new BadRequestException("Muayene eden doktor bilgisine ulaşılamadı");
            if (model.EkleyenDoktorTC!=muayeneDoktoru.doktorTc) throw new BadRequestException("Yeşil listeye ekleyen doktor ile muayene eden doktor aynı olmalıdır");
            var muayenedekiHasta = await _repositoryManager.Muayene.HastaBilgisiGetir(muayeneGetir.ProtocolNo);
            if (model.hastaTc!=muayenedekiHasta.TcKimlik) throw new BadRequestException("Muayenedeki hasta ile yeşil alana eklenmek istenen hastalar farklıdır");
            var InsertDb = new HastaYesilListe()
            {
                aktifMi=true,
                EklenmeTarihi=model.EklenmeTarihi,
                EkleyenDoktorTC=model.EkleyenDoktorTC,
                hastaTc=model.hastaTc,
                muayeneId=model.muayeneId
            };
            _repositoryManager.Muayene.HastaYesilListeEkle(InsertDb);
            await _repositoryManager.saveAsyc();
            return new YesilListeyeHastaEkleDTO()
            {

                EklenmeTarihi=model.EklenmeTarihi,
                EkleyenDoktorTC=model.EkleyenDoktorTC,
                hastaTc=model.hastaTc,
                muayeneId=model.muayeneId
            };
        }
        public async Task<List<UzmanlikBransiDTO>> UzmanlikBranslariniGetirAsync()
        {
            var branslar = await _repositoryManager.Muayene.UzmanlikBranslariniGetir();
            return branslar.Where(b => Enum.IsDefined(typeof(UzmanlikBransi), b.Kod)).ToList();
        }
        public async Task<YeniKayitSonucDTO> DoktorEkleAsync(DoktorEkleDTO model)
        {
            if (model is null) throw new BadRequestException("Doktor bilgileri boş olamaz");
            var ad = model.DoktorAd?.Trim();
            if (string.IsNullOrWhiteSpace(ad)) throw new BadRequestException("Doktor adı boş olamaz");
            if (ad.Length > 100) throw new BadRequestException("Doktor adı en fazla 100 karakter olabilir");
            if (model.DoktorTc < 10000000000L || model.DoktorTc > 99999999999L)
                throw new BadRequestException("TC kimlik numarası 11 haneli olmalıdır");
            if (model.TescilNo <= 0) throw new BadRequestException("Tescil numarası sıfırdan büyük olmalıdır");
            if (!Enum.IsDefined(typeof(UzmanlikBransi), model.UzmanlikKodu))
                throw new BadRequestException("Geçersiz uzmanlık branşı");

            string? email = null;
            if (!string.IsNullOrWhiteSpace(model.Email))
            {
                email = model.Email.Trim();
                if (!System.Net.Mail.MailAddress.TryCreate(email, out _))
                    throw new BadRequestException("e-posta girişi hatalı");
            }

            if (await _repositoryManager.Muayene.DoktoruGetirTc(model.DoktorTc) is not null)
                throw new BadRequestException("Bu TC kimlik numarasıyla kayıtlı bir doktor zaten mevcut");

            int servisNo = model.ServisNo ?? 0;
            Poliklinik? secilenPol = null;
            if (servisNo != 0)
            {
                secilenPol = await _repositoryManager.Muayene.PolGetir(servisNo)
                    ?? throw new NotFoundException("Seçilen poliklinik bulunamadı");
            }

            var doktor = new Doctor
            {
                doktorNo = await _repositoryManager.Muayene.SonrakiDoktorNoGetir(),
                DoktorAd = ad,
                doktorUzKod = (UzmanlikBransi)model.UzmanlikKodu,
                doktorTc = model.DoktorTc,
                ServisNo = servisNo,
                tescilNO = model.TescilNo,
                Email = email,
                isActive = true
            };
            _repositoryManager.Muayene.DoktorEkle(doktor);
            // Bağ iki yönlü kurulsun; polikliniğin sorumlu doktoru zaten atanmışsa ellemiyoruz.
            if (secilenPol is not null && secilenPol.DoktorNo == 0)
                secilenPol.DoktorNo = doktor.doktorNo;
            await _repositoryManager.saveAsyc();
            return new YeniKayitSonucDTO { No = doktor.doktorNo, Ad = doktor.DoktorAd };
        }
        public async Task<YeniKayitSonucDTO> ServisEkleAsync(ServisEkleDTO model)
        {
            if (model is null) throw new BadRequestException("Poliklinik bilgileri boş olamaz");
            var ad = model.Name?.Trim();
            if (string.IsNullOrWhiteSpace(ad)) throw new BadRequestException("Poliklinik adı boş olamaz");
            if (ad.Length > 100) throw new BadRequestException("Poliklinik adı en fazla 100 karakter olabilir");
            if (!Enum.IsDefined(typeof(UzmanlikBransi), model.UzmanlikKodu))
                throw new BadRequestException("Geçersiz uzmanlık branşı");
            if (model.Aciklama?.Length > 500) throw new BadRequestException("Açıklama en fazla 500 karakter olabilir");
            if (model.OdaNo?.Length > 20) throw new BadRequestException("Oda bilgisi en fazla 20 karakter olabilir");
            if (model.Telefon?.Length > 20) throw new BadRequestException("Telefon en fazla 20 karakter olabilir");
            if (model.MaxRandevuSuresi is <= 0) throw new BadRequestException("Maksimum randevu süresi sıfırdan büyük olmalıdır");
            if (model.GunlukMaksRandevuSayisi is <= 0) throw new BadRequestException("Günlük maksimum randevu sayısı sıfırdan büyük olmalıdır");

            if (await _repositoryManager.Muayene.PolAdiVarMi(ad))
                throw new BadRequestException("Bu isimde bir poliklinik zaten mevcut");

            int doktorNo = model.DoktorNo ?? 0;
            Doctor? secilenDoktor = null;
            if (doktorNo != 0)
            {
                secilenDoktor = await _repositoryManager.Muayene.DoktoruGetir(doktorNo)
                    ?? throw new NotFoundException("Seçilen doktor bulunamadı");
            }

            var pol = new Poliklinik
            {
                PolNo = await _repositoryManager.Muayene.SonrakiPolNoGetir(),
                Name = ad,
                Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim(),
                PolUzKod = (UzmanlikBransi)model.UzmanlikKodu,
                DoktorNo = doktorNo,
                KatNo = model.KatNo,
                OdaNo = string.IsNullOrWhiteSpace(model.OdaNo) ? null : model.OdaNo.Trim(),
                MaxRandevuSuresi = model.MaxRandevuSuresi,
                GunlukMaksRandevuSayisi = model.GunlukMaksRandevuSayisi,
                Telefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim(),
                OnlineRandevuAktif = model.OnlineRandevuAktif,
                isActive = true
            };
            _repositoryManager.Muayene.PolEkle(pol);
            // Bağ iki yönlü kurulsun; doktorun servisi zaten atanmışsa ellemiyoruz.
            if (secilenDoktor is not null && secilenDoktor.ServisNo == 0)
                secilenDoktor.ServisNo = pol.PolNo;
            await _repositoryManager.saveAsyc();
            return new YeniKayitSonucDTO { No = pol.PolNo, Ad = pol.Name };
        }
        public List<AktifDoktorlariGetirDTO> AktifDoktorlariGetir()
        {
            var doktorlar = _repositoryManager.Muayene.AktifDoktorlariGetir();
            if(doktorlar is null || doktorlar.Count<=0)
            {
                throw new NotFoundException("Doktor listesi bulunamadı");
            }
            return doktorlar;
        }
        public List<AktifServisListesiGetirDto> AktifServisleriGetir()
        {
            var servisler = _repositoryManager.Muayene.AktifServisleriGetir();
            if(servisler is null || servisler.Count<=0)
            {
                throw new NotFoundException("Servis listesi bulunamadı");
            }
            return servisler;
        }
        public async Task<MuayeneKaydiDetayDTO> MuayeneDetayGetir(int muayeneId)
        {
            var muayene = await _repositoryManager.Muayene.GetMuayeneById(muayeneId);
            if (muayene == null) throw new NotFoundException("Muayene kaydı bulunamadı");
            return await MuayeneKaydiDetayaDonustur(muayene);
        }
        public async Task<MuayeneKaydiDetayDTO> MuayeneDetayRandevuIleGetir(int randevuId)
        {
            var muayene = await _repositoryManager.Muayene.GetMuayeneByRandevuId(randevuId);
            if (muayene == null) throw new NotFoundException("Bu randevuya ait muayene kaydı bulunamadı");
            return await MuayeneKaydiDetayaDonustur(muayene);
        }
        private async Task<MuayeneKaydiDetayDTO> MuayeneKaydiDetayaDonustur(MuayeneKaydi muayene)
        {
            var doktor = await _repositoryManager.Muayene.DoktoruGetir(muayene.DoktorNo);
            var pol = await _repositoryManager.Muayene.PolGetir(muayene.PolNo);
            return new MuayeneKaydiDetayDTO
            {
                Id = muayene.Id,
                ProtocolNo = muayene.ProtocolNo,
                DoktorNo = muayene.DoktorNo,
                DoktorAd = doktor?.DoktorAd,
                PolNo = muayene.PolNo,
                PolAdi = pol?.Name,
                HastaTc = muayene.HastaTc,
                MuayeneTarihi = muayene.MuayeneTarihi,
                BaslangicSaati = muayene.BaslangicSaati,
                BitisSaati = muayene.BitisSaati,
                RandevuId = muayene.RandevuId
            };
        }
        public async Task<List<teshisler>> TeshisleriGetir(int muayeneId)
        {
            return await _repositoryManager.Muayene.TeshisleriGetir(muayeneId);
        }
        public async Task<List<TedaviKaydi>> TedavileriGetir(int muayeneId)
        {
            return await _repositoryManager.Muayene.TedavileriGetir(muayeneId);
        }
        public async Task<List<odeme>> OdemeleriGetir(int muayeneId)
        {
            return await _repositoryManager.Muayene.OdemeleriGetir(muayeneId);
        }
        public async Task<double> MuayeneBorcGetir(int muayeneId)
        {
            return await _repositoryManager.Muayene.MuayeneKaydininToplamBorucunuGetir(muayeneId);
        }
        public async Task<double> MuayeneOdemeToplamGetir(int muayeneId)
        {
            return await _repositoryManager.Muayene.MuayeneKaydininToplamOdemesiniGetir(muayeneId);
        }
        public async Task<List<PoliklinikHastaListesiDTO>> PoliklinikHastaListesiGetir(int polNo, DateTime baslangic, DateTime bitis)
        {
            if (polNo <= 0) throw new BadRequestException("Poliklinik seçiniz");
            if (baslangic > bitis) throw new BadRequestException("Başlangıç tarihi bitişten büyük olamaz");
            return await _repositoryManager.Muayene.PoliklinikHastaListesiGetir(polNo, baslangic, bitis);
        }
        public async Task<List<CalismaPlaniListeDTO>> CalismaPlanlariGetirAsync(int? doktorNo, int? polNo, bool sadeceAktif)
        {
            return await _repositoryManager.Muayene.CalismaPlanlariGetir(doktorNo, polNo, sadeceAktif);
        }
        public async Task CalismaPlaniPasifeAlAsync(int id)
        {
            var plan = _repositoryManager.Muayene.CalismaPlaniGetir(id);
            if (plan is null) throw new NotFoundException("Çalışma planı bulunamadı");
            if (!plan.IsActive) throw new BadRequestException("Çalışma planı zaten pasif durumda");

            var ileriRandevuSayisi = await _repositoryManager.Muayene.CalismaPlanindakiIleriRandevuSayisi(plan);
            if (ileriRandevuSayisi > 0)
                throw new BadRequestException(
                    $"Bu çalışma planına bağlı {ileriRandevuSayisi} adet ileri tarihli randevu bulunmaktadır. Önce randevuları iptal ediniz.");

            plan.IsActive = false;
            await _repositoryManager.saveAsyc();
        }
        public async Task<List<RandevuSlotDTO>> MusaitSlotlariGetirAsync(int doktorNo, int polNo, DateTime tarih)
        {
            if (doktorNo <= 0 || polNo <= 0) throw new BadRequestException("Doktor ve poliklinik seçiniz");
            var gun = tarih.Date;
            if (gun < DateTime.Today) throw new BadRequestException("Geçmiş tarihe randevu verilemez");

            if (_repositoryManager.Muayene.SeciliGundeDoktorunIzniVarmi(doktorNo, DateOnly.FromDateTime(gun), DateOnly.FromDateTime(gun)))
                throw new BadRequestException($"Seçilen doktor {gun:dd.MM.yyyy} tarihinde izinlidir");

            var planlar = await _repositoryManager.Muayene.GunlukCalismaPlanlariGetir(doktorNo, polNo, gun.DayOfWeek);
            if (planlar.Count == 0) return new List<RandevuSlotDTO>();

            var randevular = await _repositoryManager.Muayene.DoktorunGunlukRandevulariGetir(doktorNo, gun);
            var simdi = DateTime.Now;
            var slotlar = new List<RandevuSlotDTO>();

            foreach (var plan in planlar)
            {
                if (plan.RandevuSuresiDk <= 0) continue;
                for (var saat = plan.BaslangicSaati;
                     saat + TimeSpan.FromMinutes(plan.RandevuSuresiDk) <= plan.BitisSaati;
                     saat += TimeSpan.FromMinutes(plan.RandevuSuresiDk))
                {
                    var slotBaslangic = gun + saat;
                    var slotBitis = slotBaslangic.AddMinutes(plan.RandevuSuresiDk);
                    slotlar.Add(new RandevuSlotDTO
                    {
                        Baslangic = slotBaslangic,
                        SureDk = plan.RandevuSuresiDk,
                        Dolu = randevular.Any(r =>
                            r.RandevuTarihi < slotBitis &&
                            r.RandevuTarihi.AddMinutes(r.SureDakika) > slotBaslangic),
                        Gecmis = slotBaslangic < simdi
                    });
                }
            }
            return slotlar;
        }
        public void RandevuyaGelmediIsaretle(int randevuId)
        {
            if(randevuId<=0)
            {
                throw new BadRequestException("Geçersiz randevu id");
            }
            var randevuModel =  _repositoryManager.Muayene.RandevuGetir(randevuId);
            if(randevuModel == null)
            {
                throw new NotFoundException("Randevu Bulunamadı kontrol ediniz");
            }
            bool kayitAcildiMi = _repositoryManager.Muayene.RandevuyaMuayeneAcilmisMi(randevuId);
            if(kayitAcildiMi)
            {
                throw new BadRequestException("Muayenesi açılan kayda, randevuya gelmedi olarak işaretlenmez");
            }
            if(randevuModel.RandevuyaGelmedi==false)
            {
                randevuModel.RandevuyaGelmedi= true;
            }
            else
            {
                randevuModel.RandevuyaGelmedi=false;
            }
            _repositoryManager.Save();
        }
        public async Task<int> MuayeneDegerlendir(int hastaProtokol, MuayeneDegerlendirmeEkleDTO model) // randevu id-->muayene id
        {
            if (model is null)
                throw new BadRequestException("Değerlendirme bilgileri boş olamaz.");

            var yorum = DegerlendirmeBilgileriniDogrula(model.Puan, model.Yorum);

            var muayene = await _repositoryManager.Muayene.GetMuayeneById(model.MuayeneId);
            if (muayene is null || muayene.ProtocolNo != hastaProtokol)
                throw new NotFoundException("Muayene bilgisine ulaşılamadı.");

            if (muayene.BitisSaati is null)
                throw new BadRequestException("Onaylanmamış muayene değerlendirilemez.");

            DegerlendirmeSuresiniKontrolEt(muayene.MuayeneTarihi);

            bool dahaOnceVar = await _repositoryManager.Muayene.MuayeneDahaOnceDegerlendirilmisMı(muayene.Id);
            if (dahaOnceVar)
                throw new BadRequestException("Bu muayeneyi zaten değerlendirdiniz.");

            var kayit = new MuayeneDegerlendirme
            {
                RandevuId = muayene.Id,
                HastaId = hastaProtokol,
                DoktorId = muayene.DoktorNo,
                PoliklinikId = muayene.PolNo,
                Puan = model.Puan,
                Yorum = yorum,
                Anonim = model.Anonim,
                OlusturmaTarihi = DateTime.UtcNow
            };

            _repositoryManager.Muayene.MuayeneDegerlendirmeKaydet(kayit);
            await _repositoryManager.saveAsyc();

            return kayit.Id;
        }

        public async Task<List<MuayeneDegerlendirilmesiYapilacaklariGetirDTO?>>HastaninDegerlendircekMuayeneleri(int protokolNo)
        {
            var data = await _repositoryManager.Muayene.HastaPanelMuayeneDegerlendirmeleriYapilcaklariGetir(protokolNo);
            if (data is not null && data.Count>0)
            {
                return data;
            }
            else
            {
                return null;
            }
        }

        public async Task<List<MuayeneDegerlendirmeListeDTO>> HastaninMuayeneDegerlendirmeleri(int protokolNo)
        {
            var liste = await _repositoryManager.Muayene.HastaninMuayeneDegerlendirmeleriniGetir(protokolNo);
            foreach (var kayit in liste)
                kayit.Guncellenebilir = DegerlendirmeSuresiIcindeMi(kayit.MuayeneTarihi);
            return liste;
        }

        public async Task MuayeneDegerlendirmeGuncelle(int hastaProtokol, int degerlendirmeId, MuayeneDegerlendirmeGuncelleDTO model)
        {
            if (model is null)
                throw new BadRequestException("Değerlendirme bilgileri boş olamaz.");

            var yorum = DegerlendirmeBilgileriniDogrula(model.Puan, model.Yorum);

            var kayit = await _repositoryManager.Muayene.GetMuayeneDegerlendirmeById(degerlendirmeId);
            if (kayit is null || kayit.HastaId != hastaProtokol)
                throw new NotFoundException("Değerlendirme bilgisine ulaşılamadı.");

            var muayene = await _repositoryManager.Muayene.GetMuayeneById(kayit.RandevuId)
                ?? throw new NotFoundException("Muayene bilgisine ulaşılamadı.");

            DegerlendirmeSuresiniKontrolEt(muayene.MuayeneTarihi);

            kayit.Puan = model.Puan;
            kayit.Yorum = yorum;
            kayit.Anonim = model.Anonim;
            kayit.GuncellemeTarihi = DateTime.UtcNow;
            await _repositoryManager.saveAsyc();
        }

        private const int DegerlendirmeGunSiniri = 4;

        private static bool DegerlendirmeSuresiIcindeMi(DateTime muayeneTarihi) =>
            muayeneTarihi.Date <= DateTime.Today && muayeneTarihi.Date >= DateTime.Today.AddDays(-DegerlendirmeGunSiniri);

        private static void DegerlendirmeSuresiniKontrolEt(DateTime muayeneTarihi)
        {
            if (muayeneTarihi.Date > DateTime.Today)
                throw new BadRequestException("Henüz gerçekleşmemiş muayene değerlendirilemez.");

            if (!DegerlendirmeSuresiIcindeMi(muayeneTarihi))
                throw new BadRequestException($"Değerlendirme süresi dolmuştur. Muayeneler {DegerlendirmeGunSiniri} gün içinde değerlendirilebilir.");
        }

        private static string? DegerlendirmeBilgileriniDogrula(byte puan, string? yorum)
        {
            if (puan < 1 || puan > 5)
                throw new BadRequestException("Puan 1 ile 5 arasında olmalıdır.");

            var temizYorum = string.IsNullOrWhiteSpace(yorum) ? null : yorum.Trim();
            if (temizYorum is not null && (temizYorum.Length < 10 || temizYorum.Length > 500))
                throw new BadRequestException("Yorum 10 ile 500 karakter arasında olmalıdır.");

            return temizYorum;
        }
        public async Task<List<DegerlendirilmisDoktorlarList>> DegerlendirilmisDoktorlarListServisAsync()
        {
            return await _repositoryManager.Muayene.DegerlendirilmisDoktorlarListAsync() ?? new List<DegerlendirilmisDoktorlarList>();
        }
        public async Task<List<DegerlendirilmisMuayeneKayitlariDetayListDTO>> DegerlendirilmisMuayeneKayitlariDetayListAsync(int doktorno, bool hastaAdiniKisalt)
        {
            return await _repositoryManager.Muayene.DegerlendirilmisMuayeneKayitlariDetayListAsync(doktorno, hastaAdiniKisalt)
                ?? new List<DegerlendirilmisMuayeneKayitlariDetayListDTO>();
        }
    }
}
