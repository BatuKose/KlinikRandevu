import UzmanlikBazliHastaGelisleri from './raporlar/UzmanlikBazliHastaGelisleri';
import TeshisRaporu from './raporlar/TeshisRaporu';
import RandevuyaGelmemeNedenleri from './raporlar/RandevuyaGelmemeNedenleri';
import DoktorDegerlendirmeleri from './raporlar/DoktorDegerlendirmeleri';
import HastaCagriRaporu from './raporlar/HastaCagriRaporu';

// Raporlama ekranındaki tüm raporlar buradan beslenir. Yeni rapor eklemek için:
// 1) components/raporlama/raporlar altına bileşenini yaz (kendi filtreleri + grafiği),
// 2) bu listeye bir kayıt ekle. Sayfa, katalog ve URL (?rapor=id) otomatik çalışır.
export const RAPORLAR = [
  {
    id: 'uzmanlik-bazli-hasta-gelisleri',
    baslik: 'Uzmanlık Bazlı Hasta Gelişleri',
    aciklama: 'Branşlara göre aylık muayene sayıları, eğilim ve dağılım',
    kategori: 'Hasta & Muayene',
    ikon: 'stetoskop',
    bilesen: UzmanlikBazliHastaGelisleri,
  },
  {
    id: 'teshis-raporu',
    baslik: 'Teşhis Raporu',
    aciklama: 'Aylara göre girilen teşhis sayısı, en sık teşhisler ve branş dağılımı',
    kategori: 'Hasta & Muayene',
    ikon: 'dosya',
    bilesen: TeshisRaporu,
  },
  {
    id: 'randevuya-gelmeme-nedenleri',
    baslik: 'Randevuya Gelmeme Nedenleri',
    aciklama: 'İptal edilen randevuların nedenlere göre dağılımı ve payları',
    kategori: 'Randevu',
    ikon: 'takvim',
    bilesen: RandevuyaGelmemeNedenleri,
  },
  {
    id: 'doktor-degerlendirmeleri',
    baslik: 'Doktor Değerlendirmeleri',
    aciklama: 'Hasta puanlarına göre doktor sıralaması, puan dağılımı ve yorumlar',
    kategori: 'Hasta Memnuniyeti',
    ikon: 'yildiz',
    bilesen: DoktorDegerlendirmeleri,
  },
  {
    id: 'hasta-cagri-raporu',
    baslik: 'Hasta Çağrı Raporu',
    aciklama: 'Polikliniklere göre çağrı, tekrar çağrı ve çağrıya gelmeyen hasta sayıları',
    kategori: 'Hasta & Muayene',
    ikon: 'gonder',
    bilesen: HastaCagriRaporu,
  },
];

export function raporBul(id) {
  return RAPORLAR.find((r) => r.id === id);
}
