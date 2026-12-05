namespace Entities.Data_Transfer_Objects.HastaPanel
{
    public class HastaPanelRandevuDTO
    {
        public int RandevuId { get; set; }
        public DateTime RandevuTarihi { get; set; }
        public string? Poliklinik { get; set; }
        public string? Doktor { get; set; }
        public string? UzmanlikDali { get; set; }
        public bool Iptal { get; set; }
        public string? IptalNedeni { get; set; }
        public string? IptalAciklama { get; set; }
        public bool IptalEdilebilir { get; set; }
    }
}
