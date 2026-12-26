namespace Entities.Models
{
    public class HastaCagri
    {
        public int Id { get; set; }
        public int MuayeneId { get; set; }
        public int PolNo { get; set; }
        public int DoktorNo { get; set; }
        public int? KatNo { get; set; }
        public int SiraNo { get; set; }
        public int CagriNo { get; set; }
        public DateTime CagrilmaZamani { get; set; } = DateTime.Now;
        public int? CagiranUserId { get; set; }
        public bool Gelmedi { get; set; } = false;
        public DateTime? GelmediZamani { get; set; }
    }
}
