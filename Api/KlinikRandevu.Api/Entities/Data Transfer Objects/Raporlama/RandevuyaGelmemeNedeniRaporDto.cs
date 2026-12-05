using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Entities.Data_Transfer_Objects.Raporlama
{
    public class RandevuyaGelmemeNedeniRaporDto
    {
        public int toplam { get; set; }
        public string? RandevuIptalNedeni { get; set; }
    }
}
