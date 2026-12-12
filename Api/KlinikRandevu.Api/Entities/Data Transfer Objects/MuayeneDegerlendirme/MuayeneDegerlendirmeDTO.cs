using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Entities.Data_Transfer_Objects.MuayeneDegerlendirme
{
   
        public class MuayeneDegerlendirmeEkleDTO
        {
            public int MuayeneId { get; set; }
            public byte Puan { get; set; }
            public string? Yorum { get; set; }
            public bool Anonim { get; set; }
        }
    
}
