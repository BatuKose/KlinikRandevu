namespace Entities.Data_Transfer_Objects.HastaPanel
{
    public class HastaPanelMuayeneDTO
    {
        public int MuayeneId { get; set; }
        public DateTime Tarih { get; set; }
        public string? Poliklinik { get; set; }
        public string? Doktor { get; set; }
        public string? UzmanlikDali { get; set; }
        public bool Kapali { get; set; }
        public double ToplamTutar { get; set; }
        public double OdenenTutar { get; set; }
        public double Borc { get; set; }
    }
}
