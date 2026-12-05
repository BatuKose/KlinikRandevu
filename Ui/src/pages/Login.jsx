import { useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { getApiErrorMessage } from '../utils/apiError';
import { rolAnaSayfasi } from '../utils/jwt';
import './Login.css';
import Bildirim from '../components/bildirim/Bildirim';
import TemaButonu from '../components/ui/TemaButonu';

const GIRIS_TIPLERI = [
  { deger: 'personel', etiket: 'Personel Girişi' },
  { deger: 'hasta', etiket: 'Hasta Girişi' },
];

export default function Login() {
  const [girisTipi, setGirisTipi] = useState('personel');
  const [kimlik, setKimlik] = useState('');
  const [password, setPassword] = useState('');
  const [hata, setHata] = useState('');
  const [yukleniyor, setYukleniyor] = useState(false);

  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const hedefYol = location.state?.from?.pathname || '/';
  const hastaGirisi = girisTipi === 'hasta';

  const girisTipiDegistir = (tip) => {
    if (tip === girisTipi || yukleniyor) return;
    setGirisTipi(tip);
    setKimlik('');
    setPassword('');
    setHata('');
  };

  const kimlikDegisti = (e) => {
    const deger = e.target.value;
    setKimlik(hastaGirisi ? deger.replace(/\D/g, '').slice(0, 11) : deger);
  };

  const submit = async (e) => {
    e.preventDefault();
    const girilenKimlik = kimlik.trim();
    if (!girilenKimlik || !password.trim()) {
      setHata(hastaGirisi ? 'T.C. kimlik numarası ve şifre zorunludur' : 'Kullanıcı adı ve şifre zorunludur');
      return;
    }
    if (hastaGirisi && !/^[1-9]\d{10}$/.test(girilenKimlik)) {
      setHata('T.C. kimlik numarası 0 ile başlamayan 11 haneli olmalıdır');
      return;
    }

    setHata('');
    setYukleniyor(true);
    try {
      const kullanici = await login(girilenKimlik, password, hastaGirisi);
      const anaSayfa = rolAnaSayfasi(kullanici?.rol);
      const hedefUygun = anaSayfa === '/hasta' ? hedefYol.startsWith('/hasta') : !hedefYol.startsWith('/hasta');
      navigate(hedefUygun ? hedefYol : anaSayfa, { replace: true });
    } catch (err) {
      setHata(getApiErrorMessage(err, 'Giriş başarısız'));
    } finally {
      setYukleniyor(false);
    }
  };

  return (
    <div className="login-sayfa">
      <TemaButonu className="login-tema-btn" />
      <form className="login-kart" onSubmit={submit}>
        <div className="login-logo">
          <div className="login-logo-ikon">
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <path d="M22 12h-4l-3 9L9 3l-3 9H2" />
            </svg>
          </div>
          <div>
            <div className="login-baslik">Klinik Randevu</div>
            <div className="login-alt">{hastaGirisi ? 'Hasta Paneli' : 'Yönetim Paneli'}</div>
          </div>
        </div>

        <div className="login-tip-secici" role="radiogroup" aria-label="Giriş tipi">
          {GIRIS_TIPLERI.map((t) => (
            <button
              key={t.deger}
              type="button"
              role="radio"
              aria-checked={girisTipi === t.deger}
              className={`login-tip-btn ${girisTipi === t.deger ? 'aktif' : ''}`}
              onClick={() => girisTipiDegistir(t.deger)}
              disabled={yukleniyor}
            >
              {t.etiket}
            </button>
          ))}
        </div>

        <label className="login-alan">
          <span>{hastaGirisi ? 'T.C. Kimlik No' : 'Kullanıcı Adı'}</span>
          <input
            key={girisTipi}
            type="text"
            className={hastaGirisi ? 'ui-sayi' : undefined}
            value={kimlik}
            onChange={kimlikDegisti}
            inputMode={hastaGirisi ? 'numeric' : undefined}
            maxLength={hastaGirisi ? 11 : undefined}
            placeholder={hastaGirisi ? '11 haneli T.C. kimlik no' : undefined}
            autoFocus
            autoComplete="username"
            disabled={yukleniyor}
          />
        </label>

        <label className="login-alan">
          <span>Şifre</span>
          <input
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            autoComplete="current-password"
            disabled={yukleniyor}
          />
        </label>

        <Bildirim mesaj={hata} onKapat={() => setHata('')} />

        <button type="submit" className="login-buton" disabled={yukleniyor}>
          {yukleniyor ? 'Giriş yapılıyor...' : 'Giriş Yap'}
        </button>
      </form>
    </div>
  );
}
