using BCrypt.Net;
using Entities.Data_Transfer_Objects.Authentication;
using Entities.Data_Transfer_Objects.User;
using Entities.Data_Transfer_Objects.UserLog;
using Entities.Exceptions.CustomExceptions;
using Entities.Exeptions.CustomExceptions;
using Entities.Models;
using Hangfire;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Repositories.Contracts;
using Services.Contracts;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Services
{
    public class AuthenticationManager : IAuthService
    {
        private readonly IRepositoryManager _repositoryManager;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IMemoryCache _memoryCache;
        private readonly ISistemParametreService _sistemParametreService;
        private readonly ITwilioSmsManager _twilioSmsManager;
        public AuthenticationManager(IRepositoryManager repositoryManager, IConfiguration configuration, IHttpContextAccessor httpContextAccessor, IMemoryCache memoryCache, ISistemParametreService sistemParametreService, ITwilioSmsManager twilioSmsManager)
        {
            _repositoryManager = repositoryManager;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _memoryCache= memoryCache;
            _sistemParametreService = sistemParametreService;
            _twilioSmsManager = twilioSmsManager;
        }

        public async Task<TokenResponseDTO> Login(LoginDTO loginDTO)
        {
              
            if (loginDTO is null
                || string.IsNullOrWhiteSpace(loginDTO.username)
                || string.IsNullOrWhiteSpace(loginDTO.password))
                throw new BadRequestException("Kullanıcı adı ve şifre boş olamaz");

            if (loginDTO.username.Trim().Length <= 1 || loginDTO.password.Trim().Length <= 1)
                throw new BadRequestException("Kullanıcı adı ya da şifre bir karakterden büyük olmalıdır");

            var loginEngelliParam = await _repositoryManager.SistemParametresi.GetirAsync("HATALI_LOGIN_BLOK");
              if(loginEngelliParam is null)
            {
                string paramName = "HATALI_LOGIN_BLOK";
                parametreEke(paramName);
            }
            bool blokAktif = loginEngelliParam != null && loginEngelliParam.Deger1?.ToUpper() == "EVET";

            int maxDeneme = 4;
            int blokSure = 5;
            if (blokAktif)
            {
                if (int.TryParse(loginEngelliParam?.Deger2, out var parsedMax)) maxDeneme = parsedMax;
                if (int.TryParse(loginEngelliParam?.Deger3, out var parsedSure)) blokSure  = parsedSure;
            }

            var blokCache = $"hatali_login_{loginDTO.username.Trim().ToLowerInvariant()}";

            if (blokAktif)
            {
                var mevcutSayac = _memoryCache.Get<int?>(blokCache) ?? 0;
                if (mevcutSayac >= maxDeneme)
                    throw new BadRequestException($"Çok fazla hatalı giriş. Lütfen {blokSure} dk sonra tekrardan deneyiniz");
            }

            var user = await _repositoryManager.Authentication.GetByUsernameAsync(loginDTO.username.Trim());
            var mailleGirisYasakla = await _repositoryManager.SistemParametresi.GetirAsync("MAIL_LOGIN_YASAKLA");
            if(mailleGirisYasakla is null)
            {
                string paramName = "MAIL_LOGIN_YASAKLA";
                parametreEke(paramName);
            };
            var mailYasakDegeri = mailleGirisYasakla?.Deger1?.ToUpper() ?? "HAYIR";
            if(mailYasakDegeri=="EVET")
            {
                if (user is not null)
                {
                    if (!string.IsNullOrWhiteSpace(user.Email))
                    {
                        string girisYapanUser = loginDTO.username;
                        string mevcutEposta = user.Email;
                        if(girisYapanUser==mevcutEposta)
                        {
                            throw new ParamException("E posta ile giriş yapılması kapatılmıştır ");
                        }
                    }
                    
                }

            }
            bool girisBasarisiz;
            if (user is null)
            {
                girisBasarisiz = true;
            }
            else
            {
                try
                {
                   
                    girisBasarisiz = !BCrypt.Net.BCrypt.Verify(loginDTO.password, user.Password);
                }
                catch (SaltParseException ex)
                {
                  
                    Console.WriteLine( $" {ex} Bozuk hash formatı. Kullanıcı: {user.UserName}", user.UserName);
                    girisBasarisiz = true;
                }
            }

            if (girisBasarisiz)
            {
                if (blokAktif)
                {
                    var sayac = (_memoryCache.Get<int?>(blokCache) ?? 0) + 1;
                    _memoryCache.Set(blokCache, sayac, new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(blokSure)
                    });
                }
                throw new BadRequestException("Kullanıcı adı veya şifre hatalı");
            }

            if (blokAktif) _memoryCache.Remove(blokCache);

            // Şifre doğrulandıktan sonra kontrol edilir; yanlış şifrede hesabın durumu sızdırılmaz.
            if (!user!.AktifMi)
                throw new BadRequestException("Kullanıcı hesabınız pasif durumdadır. Sistem yöneticinizle iletişime geçiniz");

            var loginLogParametre = await _repositoryManager.SistemParametresi.GetirAsync("LOGIN_LOG_TUTULSUN");
            if(loginLogParametre is null)
            {
                string paramName = "LOGIN_LOG_TUTULSUN";
                parametreEke(paramName);
            }
            var ipObj = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;
            if (ipObj?.IsIPv4MappedToIPv6 == true)
            {
                ipObj=ipObj.MapToIPv4();
            }
            var ip=ipObj?.ToString();
                if (loginLogParametre != null && loginLogParametre.Deger1?.ToUpper() == "EVET")
            {  
                var log = new UserLog
                {

                    UserId = user.UserID,
                    AksiyonTipi = "Sisteme giriş",
                    IpAdresi = ip ??null,
                    EntityTipi = "users"
                };
                 _repositoryManager.UserLogRepository.LoginLogYaz(log);  
            }

            var loginParam = await _repositoryManager.SistemParametresi.GetirAsync("LOGIN_BILGI_MAILI_GONDER");
            if( loginParam is null)
            {
                parametreEke("LOGIN_BILGI_MAILI_GONDER");
            }
            var loginParamDeger1 = loginParam?.Deger1?.ToUpper() ?? "HAYIR";
            if( loginParamDeger1 =="EVET")
            {
                BackgroundJob.Enqueue<IJobService>(job=>job.LoginBilgiMailGonder(loginDTO.username,ip));
            }

            return await GenerateTokenResponseAsync(user);
        }

        public async Task<TokenResponseDTO> HastaLogin(HastaLoginDTO loginDTO)
        {
            if (loginDTO is null
                || string.IsNullOrWhiteSpace(loginDTO.tckimlik)
                || string.IsNullOrWhiteSpace(loginDTO.password))
                throw new BadRequestException("TC kimlik numarası ve şifre boş olamaz");

            var tc = loginDTO.tckimlik.Trim();

            if (tc.Length != 11 || !tc.All(char.IsDigit))
                throw new BadRequestException("TC kimlik numarası 11 haneli olmalıdır");

            var hastaKullanici = await _repositoryManager.Authentication.GetHastaUserByTc(tc);

            bool girisBasarisiz;
            if (hastaKullanici is null)
            {
                girisBasarisiz = true;
            }
            else
            {
                try
                {
                    girisBasarisiz = !BCrypt.Net.BCrypt.Verify(loginDTO.password, hastaKullanici.Password);
                }
                catch (SaltParseException ex)
                {
                    Console.WriteLine($" {ex} Bozuk hash formatı. Kullanıcı: {hastaKullanici.UserName}", hastaKullanici.UserName);
                    girisBasarisiz = true;
                }
            }

            if (girisBasarisiz)
                throw new BadRequestException("TC kimlik numarası veya şifre hatalı");

            return await GenerateTokenResponseAsync(hastaKullanici!);
        }

        private const int KayitKoduGecerlilikSaniye = 300;
        private const int KayitKoduTekrarSaniye = 60;
        private const int KayitKoduMaksDeneme = 5;
        private const int KayitKoduSaatlikLimit = 5;

        private sealed class KayitDogrulama
        {
            public string Tc { get; init; } = "";
            public string Telefon { get; init; } = "";
            public byte[] KodHash { get; init; } = Array.Empty<byte>();
            public int KalanDeneme { get; set; } = KayitKoduMaksDeneme;
        }

        public async Task<HastaKayitDogrulamaDTO> HastaKayitDogrulamaKoduGonderAsync(HastaKayitDTO kayit)
        {
            var (tc, telefon) = await HastaKayitOnKontrolAsync(kayit);

            if (!await KayitSmsDogrulamasiAcikMi())
                return new HastaKayitDogrulamaDTO { DogrulamaGerekli = false };

            var bekleAnahtari = $"hastakayit-otp-bekle:{telefon}";
            if (_memoryCache.TryGetValue(bekleAnahtari, out _))
                throw new BadRequestException($"Yeni kod istemek için {KayitKoduTekrarSaniye} saniye beklemeniz gerekiyor");

            var sayacAnahtari = $"hastakayit-otp-sayac:{telefon}";
            var gonderimSayisi = _memoryCache.Get<int?>(sayacAnahtari) ?? 0;
            if (gonderimSayisi >= KayitKoduSaatlikLimit)
                throw new BadRequestException("Bu telefon numarasına çok fazla kod gönderildi. Lütfen bir saat sonra tekrar deneyiniz");

            var kod = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            var dogrulamaId = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

            try
            {
                await _twilioSmsManager.SmsGonderAsync(telefon,
                    $"Klinik Randevu hasta hesabı doğrulama kodunuz: {kod}. Kod {KayitKoduGecerlilikSaniye / 60} dakika geçerlidir, kimseyle paylaşmayınız.");
            }
            catch (Exception)
            {
                throw new BadRequestException("Doğrulama SMS'i gönderilemedi. Lütfen telefon numaranızı kontrol edip daha sonra tekrar deneyiniz");
            }

            _memoryCache.Set($"hastakayit-otp:{dogrulamaId}", new KayitDogrulama
            {
                Tc = tc,
                Telefon = telefon,
                KodHash = SHA256.HashData(Encoding.UTF8.GetBytes(kod))
            }, TimeSpan.FromSeconds(KayitKoduGecerlilikSaniye));
            _memoryCache.Set(bekleAnahtari, true, TimeSpan.FromSeconds(KayitKoduTekrarSaniye));
            _memoryCache.Set(sayacAnahtari, gonderimSayisi + 1, TimeSpan.FromHours(1));

            return new HastaKayitDogrulamaDTO
            {
                DogrulamaGerekli = true,
                DogrulamaId = dogrulamaId,
                MaskeliTelefon = TelefonMaskele(telefon),
                GecerlilikSaniye = KayitKoduGecerlilikSaniye,
                TekrarGondermeSaniye = KayitKoduTekrarSaniye
            };
        }

        public async Task<TokenResponseDTO> HastaKayitOlAsync(HastaKayitDTO kayit)
        {
            var (tc, telefon) = await HastaKayitOnKontrolAsync(kayit);

            if (await KayitSmsDogrulamasiAcikMi())
                KayitKodunuDogrula(kayit.dogrulamaId, kayit.dogrulamaKodu, tc, telefon);

            await _sistemParametreService.HastaKullaniciEkleAsync(new HastaKullaniciEkleDTO
            {
                name = kayit.name,
                surname = kayit.surname,
                kimlikNumarasi = tc,
                CepTelefon = kayit.cepTelefon,
                email = kayit.email,
                password = kayit.password
            });

            var yeniKullanici = await _repositoryManager.Authentication.GetHastaUserByTc(tc)
                ?? throw new BadRequestException("Hesabınız oluşturuldu ancak giriş yapılamadı, lütfen giriş ekranından deneyiniz");
            return await GenerateTokenResponseAsync(yeniKullanici);
        }

        private async Task<(string tc, string telefon)> HastaKayitOnKontrolAsync(HastaKayitDTO kayit)
        {
            if (kayit is null) throw new BadRequestException("Kayıt bilgileri boş olamaz");
            if (string.IsNullOrWhiteSpace(kayit.name) || string.IsNullOrWhiteSpace(kayit.surname))
                throw new BadRequestException("Ad ve soyad zorunludur");

            var tc = kayit.tckimlik?.Trim() ?? "";
            if (!TcKimlikGecerliMi(tc))
                throw new BadRequestException("Geçerli bir T.C. kimlik numarası giriniz");
            if (string.IsNullOrWhiteSpace(kayit.password) || kayit.password.Length < 6)
                throw new BadRequestException("Şifre en az 6 karakter olmalıdır");

            var telefon = SistemParametreServiceManager.CepTelefonStandartla(kayit.cepTelefon);

            if (await _repositoryManager.Authentication.GetHastaUserByTc(tc) is not null)
                throw new BadRequestException("Bu T.C. kimlik numarası ile zaten bir hesap var. Giriş yapabilir ya da şifrenizi unuttuysanız kliniğe başvurabilirsiniz");
            if (_repositoryManager.SistemParametresi.SistemdeCepTelefonuMevcutMu(telefon, 0, personel: false))
                throw new BadRequestException("Bu cep telefonu ile kayıtlı bir hasta hesabı zaten var");
            var email = kayit.email?.Trim();
            if (!string.IsNullOrEmpty(email) && _repositoryManager.SistemParametresi.ayniEpostaVarmi(email, 0, personel: false))
                throw new BadRequestException("Bu e-posta ile kayıtlı bir hasta hesabı zaten var");

            var klinikKaydi = await _repositoryManager.Patient.GetAktifPatientByTcAsync(long.Parse(tc));
            if (klinikKaydi is not null && TelefonSonOnHane(klinikKaydi.Phone) != TelefonSonOnHane(telefon))
                throw new BadRequestException("Girdiğiniz cep telefonu klinikteki hasta kaydınızla eşleşmiyor. Lütfen kliniğe kayıtlı telefon numaranızı giriniz ya da kliniğe başvurunuz");

            return (tc, telefon);
        }

        private void KayitKodunuDogrula(string? dogrulamaId, string? kod, string tc, string telefon)
        {
            if (string.IsNullOrWhiteSpace(dogrulamaId) || string.IsNullOrWhiteSpace(kod))
                throw new BadRequestException("Telefonunuza gönderilen doğrulama kodunu giriniz");

            var anahtar = $"hastakayit-otp:{dogrulamaId.Trim()}";
            if (!_memoryCache.TryGetValue(anahtar, out KayitDogrulama? dogrulama) || dogrulama is null
                || dogrulama.Tc != tc || dogrulama.Telefon != telefon)
                throw new BadRequestException("Doğrulama kodunun süresi doldu ya da bilgileriniz değişti. Lütfen yeni kod isteyiniz");

            var girilenHash = SHA256.HashData(Encoding.UTF8.GetBytes(kod.Trim()));
            if (!CryptographicOperations.FixedTimeEquals(girilenHash, dogrulama.KodHash))
            {
                dogrulama.KalanDeneme--;
                if (dogrulama.KalanDeneme <= 0)
                {
                    _memoryCache.Remove(anahtar);
                    throw new BadRequestException("Çok fazla hatalı deneme yaptınız. Lütfen yeni kod isteyiniz");
                }
                throw new BadRequestException($"Doğrulama kodu hatalı. Kalan deneme hakkınız: {dogrulama.KalanDeneme}");
            }

            _memoryCache.Remove(anahtar);
        }

        private async Task<bool> KayitSmsDogrulamasiAcikMi()
        {
            const string paramAdi = "HASTA_KAYIT_SMS_DOGRULAMA_KAPAT";
            var param = await _repositoryManager.SistemParametresi.GetirAsync(paramAdi);
            if (param is null)
            {
                parametreEke(paramAdi);
                return true;
            }
            return param.Deger1?.Trim().ToUpperInvariant() != "EVET";
        }

        private static string TelefonMaskele(string telefon)
        {
            var rakam = new string(telefon.Where(char.IsDigit).ToArray());
            if (rakam.Length < 4) return telefon;
            return $"*** *** {rakam[^4..^2]} {rakam[^2..]}";
        }

        private static string TelefonSonOnHane(string? telefon)
        {
            var rakam = new string((telefon ?? "").Where(char.IsDigit).ToArray());
            return rakam.Length >= 10 ? rakam[^10..] : rakam;
        }

        private static bool TcKimlikGecerliMi(string tc)
        {
            if (tc.Length != 11 || !tc.All(char.IsDigit) || tc[0] == '0') return false;
            var d = tc.Select(c => c - '0').ToArray();
            var tekler = d[0] + d[2] + d[4] + d[6] + d[8];
            var ciftler = d[1] + d[3] + d[5] + d[7];
            var onuncu = ((tekler * 7 - ciftler) % 10 + 10) % 10;
            if (onuncu != d[9]) return false;
            return d.Take(10).Sum() % 10 == d[10];
        }
        public async Task<TokenResponseDTO> RefreshTokenAsync(string refreshToken)
        {
            var user = await _repositoryManager.Authentication.GetUserByRefreshTokenAsync(refreshToken);
            if (user is null) throw new BadRequestException("Geçersiz refresh token");
            if (user.RefreshTokenExpiry < DateTime.UtcNow) throw new BadRequestException("Refresh token süresi dolmuş, lütfen tekrar giriş yapın");
            if (!user.AktifMi) throw new BadRequestException("Kullanıcı hesabınız pasif durumdadır. Sistem yöneticinizle iletişime geçiniz");

            return await GenerateTokenResponseAsync(user);
        }

        private async Task<TokenResponseDTO> GenerateTokenResponseAsync(User user)
        {
            var accessToken = GenerateAccessToken(user.UserName, user.UserID,user.personel);
            var newRefreshToken = GenerateRefreshToken();

            await _repositoryManager.Authentication.UpdateRefreshTokenAsync(user.UserID, newRefreshToken, DateTime.UtcNow.AddDays(7));
            await _repositoryManager.saveAsyc();

            return new TokenResponseDTO
            {
                AccessToken = accessToken,
                RefreshToken = newRefreshToken
            };
        }

        private string GenerateAccessToken(string username, int userId,bool personel)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, username),
                new Claim("UserID", userId.ToString()),
                new Claim(ClaimTypes.Role, personel ? Roller.Personel : Roller.Hasta)
            };

            var token = new JwtSecurityToken(
                issuer: _configuration["jwt:Issuer"],
                audience: _configuration["jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(5),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static string GenerateRefreshToken()
        {
            var bytes = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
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
    }
}
