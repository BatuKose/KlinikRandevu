import api from './api';

export const authService = {
  login: (username, password) => api.post('/Authentication/login', { username, password }),
  hastaLogin: (tckimlik, password) => api.post('/Authentication/Hastalogin', { tckimlik, password }),
  hastaKayitDogrulamaKodu: (dto) => api.post('/Authentication/hastakayit/dogrulama-kodu', dto),
  hastaKayit: (dto) => api.post('/Authentication/hastakayit', dto),
  refresh: (refreshToken) => api.post('/Authentication/refresh', { refreshToken }),
};
