namespace Entities.Data_Transfer_Objects.HastaPanel
{
    public class HastaPanelProfilDTO
    {
        public string Ad { get; set; }
        public string Soyad { get; set; }
        public string KimlikNumarasi { get; set; }
        public string? CepTelefon { get; set; }
        public string? Email { get; set; }
        public bool KlinikKaydiVar { get; set; }
        public int? Protokol { get; set; }
    }
}
