namespace Entities.Data_Transfer_Objects.HastaPanel
{
    public class HastaPanelRandevuSecenekDTO
    {
        public int BransKod { get; set; }
        public string BransAd { get; set; }
        public int PolNo { get; set; }
        public string PolAdi { get; set; }
        public int DoktorNo { get; set; }
        public string DoktorAd { get; set; }
        public List<DayOfWeek> CalismaGunleri { get; set; } = new();
    }
}
