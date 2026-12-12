using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Entities.Models
{
    public class MuayeneDegerlendirme
    {
        public int Id { get; set; }
        public int RandevuId { get; set; }
        public int HastaId { get; set; }
        public int DoktorId { get; set; }
        public int PoliklinikId { get; set; }
        public byte Puan { get; set; }
        public string? Yorum { get; set; }
        public bool Anonim { get; set; }
        public DateTime OlusturmaTarihi { get; set; }
        public DateTime? GuncellemeTarihi { get; set; }
    }
}
