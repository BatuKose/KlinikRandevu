using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Entities.Data_Transfer_Objects.MuayeneDegerlendirme
{
    public class DegerlendirilmisDoktorlarList
    {
        public int doktorno { get; set; }
        public string doktor { get; set; }
        public int degerlendirmeSayisi { get; set; }
        public decimal ortalamaPuan { get; set; }
    }
}
