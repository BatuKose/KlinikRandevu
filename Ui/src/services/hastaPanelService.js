import api from './api';

const TABAN = '/api/HastaPanel';

export const hastaPanelService = {
  profilGetir: () => api.get(`${TABAN}/profil`),
  klinikKaydiOlustur: (dto) => api.post(`${TABAN}/klinik-kaydi`, dto),
  randevuSecenekleriGetir: () => api.get(`${TABAN}/randevu-secenekleri`),
  musaitSlotlariGetir: (doktorNo, polNo, tarih) =>
    api.get(`${TABAN}/musait-slotlar`, { params: { doktorNo, polNo, tarih } }),
  randevularimGetir: () => api.get(`${TABAN}/randevularim`),
  randevuAl: (dto) => api.post(`${TABAN}/randevu`, dto),
  iptalNedenleriGetir: () => api.get(`${TABAN}/iptal-nedenleri`),
  randevuIptal: (randevuId, dto) => api.patch(`${TABAN}/randevu/${randevuId}/iptal`, dto),
  muayenelerimGetir: () => api.get(`${TABAN}/muayenelerim`),
  muayeneDetayGetir: (muayeneId) => api.get(`${TABAN}/muayene/${muayeneId}`),
  odemeYap: (muayeneId) => api.post(`${TABAN}/muayene/${muayeneId}/odeme`),
  taahutnamelerimGetir: () => api.get(`${TABAN}/taahutnamelerim`),
  degerlendirilecekMuayenelerGetir: () => api.get(`${TABAN}/degerlendirilecek-muayeneler`),
  muayeneDegerlendir: (dto) => api.post(`${TABAN}/muayene-degerlendirme`, dto),
  degerlendirmelerimGetir: () => api.get(`${TABAN}/degerlendirmelerim`),
  muayeneDegerlendirmeGuncelle: (degerlendirmeId, dto) =>
    api.put(`${TABAN}/muayene-degerlendirme/${degerlendirmeId}`, dto),
  doktorPuanlariGetir: () => api.get(`${TABAN}/HastaMuayeneDegerlendirmeList`),
  doktorDegerlendirmeDetayGetir: (doktorNo) =>
    api.get(`${TABAN}/HastaMuayeneDegerlendirmeDetayList`, { params: { doktorNo } }),
  aiSoruSor: (soru) => api.post(`${TABAN}/ai/grog/sor`, null, { params: { soru } }),
};
