using System.ComponentModel.DataAnnotations;

namespace Entities.Data_Transfer_Objects.HastaPanel
{
    public class HastaPanelRandevuIptalDTO
    {
        [Range(1, int.MaxValue)]
        public int IptalNedeniId { get; set; }
        [MaxLength(500)]
        public string? Aciklama { get; set; }
    }
}
