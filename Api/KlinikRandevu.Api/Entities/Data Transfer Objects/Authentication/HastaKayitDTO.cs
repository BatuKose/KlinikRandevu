using System.ComponentModel.DataAnnotations;

namespace Entities.Data_Transfer_Objects.Authentication
{
    public class HastaKayitDTO
    {
        [Required(ErrorMessage = "Ad zorunludur")]
        [MaxLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir")]
        public string name { get; set; }
        [Required(ErrorMessage = "Soyad zorunludur")]
        [MaxLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir")]
        public string surname { get; set; }
        [Required(ErrorMessage = "T.C. kimlik numarası zorunludur")]
        public string tckimlik { get; set; }
        [Required(ErrorMessage = "Cep telefonu zorunludur")]
        public string cepTelefon { get; set; }
        [MaxLength(100, ErrorMessage = "E-posta en fazla 100 karakter olabilir")]
        public string? email { get; set; }
        [Required(ErrorMessage = "Şifre zorunludur")]
        [MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalıdır")]
        [MaxLength(64, ErrorMessage = "Şifre en fazla 64 karakter olabilir")]
        public string password { get; set; }
        [MaxLength(64)]
        public string? dogrulamaId { get; set; }
        [MaxLength(6)]
        public string? dogrulamaKodu { get; set; }
    }
}
