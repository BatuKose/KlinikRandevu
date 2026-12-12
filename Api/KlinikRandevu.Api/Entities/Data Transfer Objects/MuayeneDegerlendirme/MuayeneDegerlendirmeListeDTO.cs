namespace Entities.Data_Transfer_Objects.MuayeneDegerlendirme
{
    public class MuayeneDegerlendirmeListeDTO
    {
        public int Id { get; set; }
        public int MuayeneId { get; set; }
        public string? PolAdi { get; set; }
        public string? Doktor { get; set; }
        public DateTime MuayeneTarihi { get; set; }
        public byte Puan { get; set; }
        public string? Yorum { get; set; }
        public bool Anonim { get; set; }
        public DateTime OlusturmaTarihi { get; set; }
        public DateTime? GuncellemeTarihi { get; set; }
        public bool Guncellenebilir { get; set; }
    }
}
