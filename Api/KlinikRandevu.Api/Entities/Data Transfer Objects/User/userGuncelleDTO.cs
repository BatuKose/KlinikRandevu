using System.ComponentModel.DataAnnotations;

namespace Entities.Data_Transfer_Objects.User
{
    // Kullanıcı adı güncellenemez (giriş kimliği). Şifre boş bırakılırsa değişmez.
    public class userGuncelleDTO
    {
        [Required]
        public string name { get; set; }
        [Required]
        public string surname { get; set; }
        public string? email { get; set; }
        [Required]
        public string kimlikNumarasi { get; set; }
        [Required]
        public string CepTelefon { get; set; }
        public bool personel { get; set; }
        public bool aktifMi { get; set; }
        public string? yeniSifre { get; set; }
    }
}
