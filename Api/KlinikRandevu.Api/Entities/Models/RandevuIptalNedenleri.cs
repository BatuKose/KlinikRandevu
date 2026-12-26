using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Entities.Models
{
    public class RandevuIptalNedenleri
    {
        public int Id { get; set; }
        public string RandevuIptalNedeni { get; set; }
        public bool AciklamaZorunlu { get; set; }
        public bool Aktif{ get; set; }
        public bool SadeceHastaGirer { get; set; } = false;
    }
}
