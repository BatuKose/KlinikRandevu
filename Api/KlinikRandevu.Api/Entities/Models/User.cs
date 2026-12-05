using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Entities.Models
{
    public class User
    {
        public int UserID { get; set; }
        public String UserName { get; set; }
        public string Password { get; set; }
        public string? Email { get; set; }
        public string Name { get; set; }
        public string Surname { get; set; }
        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiry { get; set; }
        public string KimlikNumarasi { get; set; }
        public string CepTelefon { get; set; }
        public bool personel { get; set; }
        public bool AktifMi { get; set; }
    }
}
