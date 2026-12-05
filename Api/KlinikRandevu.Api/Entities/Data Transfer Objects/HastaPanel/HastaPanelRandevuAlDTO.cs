using System.ComponentModel.DataAnnotations;

namespace Entities.Data_Transfer_Objects.HastaPanel
{
    public class HastaPanelRandevuAlDTO
    {
        [Range(1, int.MaxValue)]
        public int DoktorNo { get; set; }
        [Range(1, int.MaxValue)]
        public int PolNo { get; set; }
        public DateTime RandevuTarihi { get; set; }
        [Range(1, int.MaxValue)]
        public int SureDakika { get; set; }
        [MaxLength(500)]
        public string? Notlar { get; set; }
        public bool RandevuBekleme { get; set; }
    }
}
