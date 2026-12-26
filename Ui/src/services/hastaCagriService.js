import axios from 'axios';
import api, { baseURL } from './api';

const ekranApi = axios.create({ baseURL });

export const CAGRI_HUB_YOLU = '/hubs/cagri';

export const hastaCagriService = {
  cagir: (muayeneId) => api.post(`/api/HastaCagri/cagir/${muayeneId}`),
  gelmedi: (muayeneId) => api.post(`/api/HastaCagri/gelmedi/${muayeneId}`),
  durumlar: (polNo, tarih) => api.get('/api/HastaCagri/durumlar', { params: { polNo, tarih } }),
  ekranAyarlari: () => api.get('/api/HastaCagri/ekran-ayarlari'),
  rapor: (baslangic, bitis) => api.get('/api/HastaCagri/rapor', { params: { baslangic, bitis } }),
  ekranVerisi: (anahtar, pol) =>
    ekranApi.get('/api/HastaCagri/ekran/son-cagrilar', { params: { anahtar, pol: pol || undefined } }),
};

export function cagriEkraniAdresi(anahtar, polNolar = []) {
  const parametreler = new URLSearchParams({ anahtar });
  if (polNolar.length > 0) parametreler.set('pol', polNolar.join(','));
  return `${window.location.origin}/cagri-ekrani?${parametreler.toString()}`;
}
