import api from './api';

export const raporlamaService = {
  uzmanlikBazliHastaGelisleri: (baslangic, bitis) =>
    api.get('/api/Raporlama/uzmanlikbazlihastagelisleri', { params: { baslangic, bitis } }),
  teshisRaporu: (baslangic, bitis) =>
    api.get('/api/Raporlama/teshisraporu', { params: { baslangic, bitis } }),
  randevuyaGelmeyenlerRaporu: (baslangic, bitis) =>
    api.get('/api/Raporlama/randevuyagelmeyenlerraporu', { params: { baslangic, bitis } }),
  doktorPuanlari: () => api.get('/api/Poliklinik/PersonelMuayeneDegerlendirmeList'),
  doktorDegerlendirmeDetay: (doktorNo) =>
    api.get('/api/Poliklinik/PersonelMuayeneDegerlendirmeDetayList', { params: { doktorNo } }),
};
