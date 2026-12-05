namespace Entities.Data_Transfer_Objects.HastaPanel
{
    public class HastaPanelMuayeneDetayDTO
    {
        public HastaPanelMuayeneDTO Muayene { get; set; }
        public List<HastaPanelTeshisDTO> Teshisler { get; set; } = new();
        public List<HastaPanelTedaviDTO> Tedaviler { get; set; } = new();
        public List<HastaPanelOdemeDTO> Odemeler { get; set; } = new();
    }

    public class HastaPanelTeshisDTO
    {
        public string? Kod { get; set; }
        public string? Ad { get; set; }
    }

    public class HastaPanelTedaviDTO
    {
        public int TedaviId { get; set; }
        public string? Kod { get; set; }
        public string? Ad { get; set; }
        public double Fiyat { get; set; }
        public bool Odendi { get; set; }
    }

    public class HastaPanelOdemeDTO
    {
        public DateTime Tarih { get; set; }
        public double Tutar { get; set; }
    }
}
