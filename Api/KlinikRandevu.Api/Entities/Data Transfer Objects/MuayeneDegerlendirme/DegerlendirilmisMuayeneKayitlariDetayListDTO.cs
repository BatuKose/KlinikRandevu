using Microsoft.AspNetCore.Identity;
using Serilog.Parsing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Entities.Data_Transfer_Objects.MuayeneDegerlendirme
{
    public class DegerlendirilmisMuayeneKayitlariDetayListDTO
    {
        public int doktorno { get; set; }
        public string doktor { get; set; }
        public byte puan { get; set; }
        public string? Yorum { get; set; }
        public DateTime degerlendirmetarihi { get; set; }
        public string hasta { get; set; }

    }
}
