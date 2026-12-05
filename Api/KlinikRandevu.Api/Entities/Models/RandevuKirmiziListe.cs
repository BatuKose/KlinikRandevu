using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Entities.Models
{
    public class RandevuKirmiziListe
    {
        public int Id { get; set; }
        public long HastaTc { get; set; }
        public DateTime EklenmeTarihi { get; set; }=DateTime.Now;
        public bool iptalMi { get; set; } = false;
    }
}
