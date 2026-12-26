namespace Entities.Data_Transfer_Objects.HastaCagri
{
    public class HastaCagriEkranDTO
    {
        public int Id { get; set; }
        public int MuayeneId { get; set; }
        public int SiraNo { get; set; }
        public int CagriNo { get; set; }
        public string? HastaGorunenAd { get; set; }
        public string PoliklinikAd { get; set; } = string.Empty;
        public string? OdaNo { get; set; }
        public int PolNo { get; set; }
        public string? DoktorAd { get; set; }
        public DateTime CagrilmaZamani { get; set; }
        public bool Gelmedi { get; set; }
    }

    public class HastaCagriEkranKaynakDTO
    {
        public int Id { get; set; }
        public int MuayeneId { get; set; }
        public int SiraNo { get; set; }
        public int CagriNo { get; set; }
        public string HastaAd { get; set; } = string.Empty;
        public string HastaSoyad { get; set; } = string.Empty;
        public string PoliklinikAd { get; set; } = string.Empty;
        public string? OdaNo { get; set; }
        public int PolNo { get; set; }
        public string? DoktorAd { get; set; }
        public DateTime CagrilmaZamani { get; set; }
        public bool Gelmedi { get; set; }
    }

    public class HastaCagriDurumDTO
    {
        public int MuayeneId { get; set; }
        public int SiraNo { get; set; }
        public int CagriSayisi { get; set; }
        public DateTime? SonCagriZamani { get; set; }
        public bool Gelmedi { get; set; }
    }

    public class HastaCagriEkranAyarDTO
    {
        public string Anahtar { get; set; } = string.Empty;
        public string Gosterim { get; set; } = string.Empty;
        public List<HastaCagriPoliklinikDTO> Poliklinikler { get; set; } = new();
    }

    public class HastaCagriPoliklinikDTO
    {
        public int PolNo { get; set; }
        public string Ad { get; set; } = string.Empty;
    }

    public class HastaCagriEkranVeriDTO
    {
        public List<HastaCagriPoliklinikDTO> Poliklinikler { get; set; } = new();
        public List<HastaCagriEkranDTO> Cagrilar { get; set; } = new();
    }

    public class HastaCagriRaporDTO
    {
        public int PolNo { get; set; }
        public string PoliklinikAd { get; set; } = string.Empty;
        public int CagriSayisi { get; set; }
        public int HastaSayisi { get; set; }
        public int TekrarCagriSayisi { get; set; }
        public int GelmediSayisi { get; set; }
    }
}
