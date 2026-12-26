namespace Entities.Data_Transfer_Objects.Parametre
{
    public class RandevuIptalNedeniListeDTO
    {
        public int Id { get; set; }
        public string RandevuIptalNedeni { get; set; }
        public bool AciklamaZorunlu { get; set; }
        public bool Aktif { get; set; }
        public bool SadeceHastaGirebilir { get; set; }
    }

    public class RandevuIptalNedeniKaydetDTO
    {
        public string RandevuIptalNedeni { get; set; }
        public bool AciklamaZorunlu { get; set; }
        public bool SadeceHastaGirebilir { get; set; }
    }
}
