namespace Entities.Data_Transfer_Objects.Authentication
{
    public class HastaKayitDogrulamaDTO
    {
        public bool DogrulamaGerekli { get; set; }
        public string? DogrulamaId { get; set; }
        public string? MaskeliTelefon { get; set; }
        public int GecerlilikSaniye { get; set; }
        public int TekrarGondermeSaniye { get; set; }
    }
}
