using Serilog.Parsing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Entities.Data_Transfer_Objects.MuayeneDegerlendirme
{
    public class MuayeneDegerlendirilmesiYapilacaklariGetirDTO
    {
        public int id { get; set; }
        public  string poladi { get; set; }
        public DateTime muayenetarihi { get; set; }
        public string doktor { get; set; }
    }
}
