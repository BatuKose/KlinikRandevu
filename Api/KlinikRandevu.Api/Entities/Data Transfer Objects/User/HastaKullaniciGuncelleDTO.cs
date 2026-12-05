using System.ComponentModel.DataAnnotations;

namespace Entities.Data_Transfer_Objects.User
{
    public class HastaKullaniciGuncelleDTO
    {
        [Required]
        public string name { get; set; }
        [Required]
        public string surname { get; set; }
        [Required]
        public string kimlikNumarasi { get; set; }
        [Required]
        public string CepTelefon { get; set; }
        public string? email { get; set; }
        public bool aktifMi { get; set; }
        public string? yeniSifre { get; set; }
    }
}
