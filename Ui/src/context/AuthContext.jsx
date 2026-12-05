import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { authService } from '../services/authService';
import { setOnAuthFailure } from '../services/api';
import { tokenStorage } from '../services/tokenStorage';
import { ROLLER, decodeToken, getRoleFromToken, getUsernameFromToken, isTokenExpired } from '../utils/jwt';

const AuthContext = createContext(null);

function userFromAccessToken(accessToken) {
  const decoded = decodeToken(accessToken);
  if (!decoded || isTokenExpired(decoded)) return null;
  const rol = getRoleFromToken(decoded);
  if (!Object.values(ROLLER).includes(rol)) return null;
  return { username: getUsernameFromToken(decoded), rol };
}

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => userFromAccessToken(tokenStorage.getAccessToken()));
  const navigate = useNavigate();

  const logout = useCallback(() => {
    tokenStorage.clearTokens();
    setUser(null);
    navigate('/login', { replace: true });
  }, [navigate]);

  // api.js, refresh de dahil her yol başarısız olduğunda kullanıcıyı login'e
  // atabilmek için bu callback'e ihtiyaç duyuyor (döngüsel import olmasın diye).
  useEffect(() => {
    setOnAuthFailure(logout);
    return () => setOnAuthFailure(null);
  }, [logout]);

  const oturumAc = useCallback((data) => {
    tokenStorage.setTokens(data.accessToken, data.refreshToken);
    const yeniKullanici = userFromAccessToken(data.accessToken);
    setUser(yeniKullanici);
    return yeniKullanici;
  }, []);

  const login = useCallback(async (kimlik, password, hastaGirisi = false) => {
    const { data } = hastaGirisi
      ? await authService.hastaLogin(kimlik, password)
      : await authService.login(kimlik, password);
    return oturumAc(data);
  }, [oturumAc]);

  const hastaKayitOl = useCallback(async (dto) => {
    const { data } = await authService.hastaKayit(dto);
    return oturumAc(data);
  }, [oturumAc]);

  const value = {
    user,
    isAuthenticated: !!user,
    login,
    hastaKayitOl,
    logout,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth, AuthProvider içinde kullanılmalıdır');
  return ctx;
}
