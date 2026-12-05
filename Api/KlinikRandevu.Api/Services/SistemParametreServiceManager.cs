using Entities.Data_Transfer_Objects.Parametre;
using Entities.Data_Transfer_Objects.User;
using Entities.Exeptions.CustomExceptions;
using Entities.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.FileProviders;
using Repositories.Contracts;
using Services.Contracts;
using System.Net.Mail;
using System.Reflection.Emit;

namespace Services
{
    public class SistemParametreServiceManager : ISistemParametreService
    {
        private readonly IRepositoryManager _repositoryManager;
        private readonly IMemoryCache _cache;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public SistemParametreServiceManager(IRepositoryManager repositoryManager, IMemoryCache cache, IHttpContextAccessor httpContextAccessor)
        {
            _repositoryManager = repositoryManager;
            _cache = cache;
            _httpContextAccessor= httpContextAccessor;
        }

        // Log sadece context'e eklenir; çağıran metot saveAsyc ile kaydetmelidir.
        private void logYaz(string aksiyonTipi, int entityid, string entitytipi)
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
        public async Task<SistemParametresi?> GetirAsync(string parametreAdi)
        {
            var cacheKey = $"sysparam_{parametreAdi}";

            if (_cache.TryGetValue(cacheKey, out SistemParametresi? cached))
                return cached;
            var param =await _repositoryManager.SistemParametresi.GetirAsync(parametreAdi);
            if(param != null)
            {
                _cache.Set(cacheKey, param,TimeSpan.FromMinutes(30));
            }
            return param;
                
        }

        public async Task<List<SistemParametresi>> HepsiniGetirAsync()
        {
            return await _repositoryManager.SistemParametresi.HepsiniGetirAsync();
        }

        public async Task<bool> AktifMi(string parametreAdi)
        {
           var param= await GetirAsync(parametreAdi);
            return param != null &&param.Deger1?.ToUpper()=="EVET";
        }

       

        public async Task<ParametreEkleDTO> ParametreEkleAsync(ParametreEkleDTO parametre)
        {
            if (parametre == null)
                throw new BadRequestException("Parametre bilgileri boş olamaz");

            if (string.IsNullOrWhiteSpace(parametre.ParametreAdi))
                throw new BadRequestException("Parametre adı boş olamaz");

            var mevcut = await _repositoryManager.SistemParametresi.GetirAsync(parametre.ParametreAdi);

            if (mevcut != null)
                throw new BadRequestException("Bu parametre adı zaten mevcut");

            var param = new SistemParametresi
            {
                ParametreAdi = parametre.ParametreAdi,
                Deger1 = parametre.Deger1,
                Deger2 = parametre.Deger2,
                Deger3 = parametre.Deger3,
                Deger4 = parametre.Deger4,
                Deger5 = parametre.Deger5,
                Aciklama=parametre.Aciklama
            };

            _repositoryManager.SistemParametresi.Ekle(param);
            await _repositoryManager.saveAsyc();

            return new ParametreEkleDTO
            {
                ParametreAdi = param.ParametreAdi,
                Deger1 = param.Deger1,
                Deger2 = param.Deger2,
                Deger3 = param.Deger3,
                Deger4 = param.Deger4,
                Deger5 = param.Deger5,
                Aciklama= param.Aciklama
            };
        }
        public async Task<ParametreEkleDTO>ParametreGuncelle(ParametreEkleDTO parametre,int id)
        {
            if (parametre == null)
                throw new BadRequestException("Parametre bilgileri boş olamaz");

            var mevcutParametre = await _repositoryManager.SistemParametresi.MevcutById(id);
            if(mevcutParametre == null) throw new NotFoundException("Parametre bilgileri bulunamadı");
            mevcutParametre.ParametreAdi=parametre.ParametreAdi;
            mevcutParametre.Deger1= parametre.Deger1;
            mevcutParametre.Deger2 = parametre.Deger2;
            mevcutParametre.Deger3 = parametre.Deger3;
            mevcutParametre.Deger4 = parametre.Deger4;
            mevcutParametre.Deger5 = parametre.Deger5;
            mevcutParametre.Aciklama=parametre.Aciklama;
            mevcutParametre.GuncellemeTarihi=DateTime.Now;
            await _repositoryManager.saveAsyc();
            return new ParametreEkleDTO
            {
                ParametreAdi=mevcutParametre.ParametreAdi,
                Deger1 = mevcutParametre.Deger1,
                Deger2 = mevcutParametre.Deger2,
                Deger3 = mevcutParametre.Deger3,
                Deger4 = mevcutParametre.Deger4,
                Deger5 = mevcutParametre.Deger5,
                Aciklama=parametre.Aciklama
            };
        }
        public void RedisAll()
        {
            if(_cache is MemoryCache memory)
            {
                memory.Compact(1.0);
            }
        }

        public void userEkle(userEkleDTO user)
        {
            if (user == null) throw new BadRequestException("Kullanıcı bilgileri boş olamaz");
            if(string.IsNullOrWhiteSpace(user.username) || string.IsNullOrWhiteSpace(user.password))
                throw new BadRequestException("Kullanıcı adı veya şifrenin doldurulması gerekiyor.");
            var kimlikNumarasi = KimlikNumarasiDogrula(user.kimlikNumarasi);
            var standartCepTel = CepTelefonStandartla(user.CepTelefon);
            string? gelenEmail = null;
            if (!string.IsNullOrWhiteSpace(user.email))
            {
                if (!MailAddress.TryCreate(user.email, out _))
                    throw new BadRequestException("e-posta girişi hatalı");
                var mailExi = _repositoryManager.SistemParametresi.ayniEpostaVarmi(user.email);
                if (mailExi)
                    throw new BadRequestException("Bu eposta sistemde mevcut farklı e posta yazınız");
                gelenEmail = user.email;
            }
            if (user.username.Length<3 || user.password.Length<=3) throw new BadRequestException("kullanıcı adı veya şifresi 3 haneden büyük olmalıdır");
            var userExixts = _repositoryManager.SistemParametresi.aynıUsernameVarmi(user.username);
            if(userExixts) throw new BadRequestException("Aynı kullanıcı adı mevcut farklı kullanıcı adı alınız");
            bool TcExixts=  _repositoryManager.SistemParametresi.SistemdeKimlikNumarasiMevcutMu(kimlikNumarasi);
            if (TcExixts) throw new BadRequestException("Sistem'de aynı T.C kimlik numarası mevcuttur kayıt yapılamaz");
            
            bool CepTelExixts= _repositoryManager.SistemParametresi.SistemdeCepTelefonuMevcutMu(standartCepTel);
            if (CepTelExixts) throw new BadRequestException("Sistem'de aynı cep telefon numarası mevcuttur kayıt yapılamaz");
            var userAdd = new User
            {
                UserName=user.username,
                Email=gelenEmail,
                Name=user.name,
                Surname=user.surname,
                Password= BCrypt.Net.BCrypt.HashPassword(user.password),
                personel=true,
                KimlikNumarasi=kimlikNumarasi,
                CepTelefon=standartCepTel,
                AktifMi=true
            };
            _repositoryManager.SistemParametresi.userekle(userAdd);
            _repositoryManager.Save();
        }

        public async Task<List<UserListeDTO>> UserListeleAsync()
        {
            var liste = await _repositoryManager.SistemParametresi.UserListele();
            return liste.Select(x => new UserListeDTO
            {
                UserID = x.UserID,
                UserName = x.UserName,
                Email = x.Email,
                Name = x.Name,
                Surname = x.Surname,
                KimlikNumarasi = x.KimlikNumarasi,
                CepTelefon = x.CepTelefon,
                Personel = x.personel,
                AktifMi = x.AktifMi
            }).ToList();
        }

        public async Task UserGuncelleAsync(int id, userGuncelleDTO user)
        {
            if (user == null) throw new BadRequestException("Kullanıcı bilgileri boş olamaz");
            var entity = await _repositoryManager.SistemParametresi.GetUserById(id);
            if (entity is null) throw new NotFoundException("Kullanıcı bulunamadı");

            var ad = user.name?.Trim();
            var soyad = user.surname?.Trim();
            if (string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(soyad))
                throw new BadRequestException("Ad ve soyad boş olamaz");

            var kimlikNumarasi = KimlikNumarasiDogrula(user.kimlikNumarasi);
            var standartCepTel = CepTelefonStandartla(user.CepTelefon);

            // Kullanıcı kendi hesabını pasife alıp sistemden kilitlenmesin.
            var oturumUserId = _httpContextAccessor.HttpContext?.User?.FindFirst("UserID")?.Value;
            if (!user.aktifMi && oturumUserId == id.ToString())
                throw new BadRequestException("Kendi hesabınızı pasif yapamazsınız");

            string? gelenEmail = null;
            if (!string.IsNullOrWhiteSpace(user.email))
            {
                if (!MailAddress.TryCreate(user.email, out _))
                    throw new BadRequestException("e-posta girişi hatalı");
                gelenEmail = user.email.Trim();
            }

            // Tekillik kontrolleri yalnızca aktif kullanıcılar arasında yapılır (ekleme ile aynı kural);
            // pasife alınan kullanıcı için gerekmez.
            if (user.aktifMi)
            {
                if (gelenEmail != null && _repositoryManager.SistemParametresi.ayniEpostaVarmi(gelenEmail, id))
                    throw new BadRequestException("Bu eposta sistemde mevcut farklı e posta yazınız");
                if (_repositoryManager.SistemParametresi.SistemdeKimlikNumarasiMevcutMu(kimlikNumarasi, id))
                    throw new BadRequestException("Sistem'de aynı T.C kimlik numarası mevcuttur");
                if (_repositoryManager.SistemParametresi.SistemdeCepTelefonuMevcutMu(standartCepTel, id))
                    throw new BadRequestException("Sistem'de aynı cep telefon numarası mevcuttur");
            }

            if (!string.IsNullOrWhiteSpace(user.yeniSifre))
            {
                if (user.yeniSifre.Length <= 3)
                    throw new BadRequestException("Şifre 3 haneden büyük olmalıdır");
                entity.Password = BCrypt.Net.BCrypt.HashPassword(user.yeniSifre);
                // Şifre değişince açık oturumların yenilenememesi için refresh token düşürülür.
                entity.RefreshToken = null;
                entity.RefreshTokenExpiry = null;
            }

            entity.Name = ad;
            entity.Surname = soyad;
            entity.Email = gelenEmail;
            entity.KimlikNumarasi = kimlikNumarasi;
            entity.CepTelefon = standartCepTel;
            entity.personel = user.personel;
            entity.AktifMi = user.aktifMi;
            if (!user.aktifMi)
            {
                // Pasife alınan kullanıcı açık oturumunu refresh token ile uzatamasın.
                entity.RefreshToken = null;
                entity.RefreshTokenExpiry = null;
            }
            logYaz("KullaniciGuncelleme", id, "User");
            await _repositoryManager.saveAsyc();
        }

        private static string KimlikNumarasiDogrula(string? kimlikNumarasi)
        {
            var tc = kimlikNumarasi?.Trim() ?? "";
            if (tc.Length != 11 || !tc.All(char.IsDigit) || tc[0] == '0')
                throw new BadRequestException("Kimlik numarası 0 ile başlamayan 11 haneli bir sayı olmalıdır");
            return tc;
        }

        // 05xx / 5xx / 905xx / +905xx girişlerini +905xxxxxxxxx formatına çevirir.
        // +90 dışındaki uluslararası numaralar (+ ile başlayan) olduğu gibi saklanır.
        private static string CepTelefonStandartla(string? cepTelefon)
        {
            var ham = cepTelefon?.Trim() ?? "";
            var rakam = new string(ham.Where(char.IsDigit).ToArray());

            if (ham.StartsWith("+") && !rakam.StartsWith("90"))
            {
                if (rakam.Length < 8 || rakam.Length > 15)
                    throw new BadRequestException("Cep telefonu numarası hatalı");
                return "+" + rakam;
            }

            if (rakam.StartsWith("90") && rakam.Length == 12) rakam = rakam.Substring(2);
            else if (rakam.StartsWith("0") && rakam.Length == 11) rakam = rakam.Substring(1);

            if (rakam.Length != 10 || rakam[0] != '5')
                throw new BadRequestException("Cep telefonu 5xx xxx xx xx formatında 10 haneli olmalıdır");
            return "+90" + rakam;
        }

        public async Task<List<RandevuIptalNedeniListeDTO>> RandevuIptalNedenleriListeleAsync(bool sadeceAktif)
        {
            var liste = await _repositoryManager.SistemParametresi.RandevuIptalNedenleriListele(sadeceAktif);
            return liste.Select(x => new RandevuIptalNedeniListeDTO
            {
                Id = x.Id,
                RandevuIptalNedeni = x.RandevuIptalNedeni,
                AciklamaZorunlu = x.AciklamaZorunlu,
                Aktif = x.Aktif
            }).ToList();
        }

        public async Task<int> RandevuIptalNedeniEkleAsync(RandevuIptalNedeniKaydetDTO model)
        {
            var neden = await IptalNedeniDogrula(model, 0);
            var entity = new RandevuIptalNedenleri
            {
                RandevuIptalNedeni = neden,
                AciklamaZorunlu = model.AciklamaZorunlu,
                Aktif = true
            };
            _repositoryManager.SistemParametresi.RandevuIptalNedeniEkle(entity);
            await _repositoryManager.saveAsyc();
            // Id ancak ilk kayıttan sonra oluşur; log ikinci save ile yazılır.
            logYaz("IptalNedeniEkleme", entity.Id, "RandevuIptalNedenleri");
            await _repositoryManager.saveAsyc();
            return entity.Id;
        }

        public async Task RandevuIptalNedeniGuncelleAsync(int id, RandevuIptalNedeniKaydetDTO model)
        {
            var entity = await _repositoryManager.SistemParametresi.RandevuIptalNedenleriniGetirId(id);
            if (entity is null)
                throw new NotFoundException("İptal nedeni bulunamadı");
            if (!entity.Aktif)
                throw new BadRequestException("Silinmiş iptal nedeni güncellenemez");

            entity.RandevuIptalNedeni = await IptalNedeniDogrula(model, id);
            entity.AciklamaZorunlu = model.AciklamaZorunlu;
            logYaz("IptalNedeniGuncelleme", id, "RandevuIptalNedenleri");
            await _repositoryManager.saveAsyc();
        }

        public async Task RandevuIptalNedeniSilAsync(int id)
        {
            var entity = await _repositoryManager.SistemParametresi.RandevuIptalNedenleriniGetirId(id);
            if (entity is null)
                throw new NotFoundException("İptal nedeni bulunamadı");
            if (!entity.Aktif)
                throw new BadRequestException("İptal nedeni zaten silinmiş");

            entity.Aktif = false;
            logYaz("IptalNedeniSilme", id, "RandevuIptalNedenleri");

            await _repositoryManager.saveAsyc();
            
        }

        private async Task<string> IptalNedeniDogrula(RandevuIptalNedeniKaydetDTO model, int haricId)
        {
            var neden = model?.RandevuIptalNedeni?.Trim();
            if (string.IsNullOrWhiteSpace(neden))
                throw new BadRequestException("İptal nedeni boş olamaz");
            if (neden.Length > 200)
                throw new BadRequestException("İptal nedeni en fazla 200 karakter olabilir");
            if (await _repositoryManager.SistemParametresi.AyniIptalNedeniVarMi(neden, haricId))
                throw new BadRequestException("Bu iptal nedeni zaten tanımlı");
            return neden;
        }
    }
}