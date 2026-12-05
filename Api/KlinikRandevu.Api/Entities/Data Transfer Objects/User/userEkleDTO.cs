using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Entities.Data_Transfer_Objects.User
{
    public class userEkleDTO
    {
        [Required]
        public string username { get; set; }
        [Required]
        public string password { get; set; }
        public string? email { get; set; }
        [Required]
        public string name { get; set; }
        [Required]
        public string surname { get; set; }
        [Required]
        public string kimlikNumarasi { get; set; }
        [Required]
        public string CepTelefon { get; set; }
    }
}
