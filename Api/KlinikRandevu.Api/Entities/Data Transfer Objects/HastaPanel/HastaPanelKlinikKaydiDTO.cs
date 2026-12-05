using Entities.Enums;
using System.ComponentModel.DataAnnotations;

namespace Entities.Data_Transfer_Objects.HastaPanel
{
    public class HastaPanelKlinikKaydiDTO
    {
        [Required(ErrorMessage = "Adres zorunludur")]
        [MaxLength(250, ErrorMessage = "Adres en fazla 250 karakter olabilir")]
        public string Address { get; set; }
        [Required(ErrorMessage = "Doğum tarihi zorunludur")]
        public DateTime? BirthDate { get; set; }
        [Required(ErrorMessage = "Cinsiyet zorunludur")]
        public GenderEnum? Gender { get; set; }
        [Required(ErrorMessage = "Kan grubu zorunludur")]
        public BloodTypeEnum? BloodType { get; set; }
    }
}
