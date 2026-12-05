import { useEffect, useState } from 'react';
import { useAuth } from '../../context/AuthContext';
import { authService } from '../../services/authService';
import { getApiErrorMessage } from '../../utils/apiError';
import { cepTelefonHatasi, cepTelefonSinirla, cepTelefonTemizle } from '../sistemYonetimi/kullaniciYardimci';
import Bildirim from '../bildirim/Bildirim';

const BOS_FORM = { name: '', surname: '', tckimlik: '', cepTelefon: '', email: '', password: '', passwordTekrar: '' };

function tcKimlikGecerliMi(tc) {
  if (!/^[1-9]\d{10}$/.test(tc)) return false;
  const d = [...tc].map(Number);
  const tekler = d[0] + d[2] + d[4] + d[6] + d[8];
  const ciftler = d[1] + d[3] + d[5] + d[7];
  if ((((tekler * 7 - ciftler) % 10) + 10) % 10 !== d[9]) return false;
  return d.slice(0, 10).reduce((t, x) => t + x, 0) % 10 === d[10];
}

function formHatasi(form) {
  if (!form.name.trim() || !form.surname.trim()) return 'Ad ve soyad zorunludur';
  if (!tcKimlikGecerliMi(form.tckimlik)) return 'Geçerli bir T.C. kimlik numarası giriniz';
  const telHata = cepTelefonHatasi(form.cepTelefon);
  if (telHata) return telHata;
  if (form.email.trim() && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(form.email.trim())) return 'E-posta adresi hatalı';
  if (form.password.length < 6) return 'Şifre en az 6 karakter olmalıdır';
  if (form.password !== form.passwordTekrar) return 'Şifreler eşleşmiyor';
  return '';
}

const kayitGovdesi = (form) => ({
  name: form.name.trim(),
  surname: form.surname.trim(),
  tckimlik: form.tckimlik,
  cepTelefon: cepTelefonTemizle(form.cepTelefon),
  email: form.email.trim() || null,
  password: form.password,
});

function useGeriSayim(baslangic) {
  const [bitis, setBitis] = useState(() => Date.now() + baslangic * 1000);
  const [simdi, setSimdi] = useState(() => Date.now());

  useEffect(() => {
    const zamanlayici = setInterval(() => setSimdi(Date.now()), 1000);
    return () => clearInterval(zamanlayici);
  }, []);

  const kalan = Math.max(0, Math.ceil((bitis - simdi) / 1000));
  const yenile = (saniye) => {
    const t = Date.now();
    setSimdi(t);
    setBitis(t + saniye * 1000);
  };
  return [kalan, yenile];
}

const sureMetni = (saniye) => `${Math.floor(saniye / 60)}:${String(saniye % 60).padStart(2, '0')}`;

function SmsKodAdimi({ dogrulama, onDogrula, onTekrarGonder, onDuzenle }) {
  const [kod, setKod] = useState('');
  const [hata, setHata] = useState('');
  const [islemde, setIslemde] = useState(false);
  const [tekrarKalan, tekrarYenile] = useGeriSayim(dogrulama.tekrarGondermeSaniye);
  const [gecerlilikKalan, gecerlilikYenile] = useGeriSayim(dogrulama.gecerlilikSaniye);

  const dogrula = async (e) => {
    e.preventDefault();
    if (!/^\d{6}$/.test(kod)) {
      setHata('6 haneli doğrulama kodunu giriniz');
      return;
    }
    setHata('');
    setIslemde(true);
    try {
      await onDogrula(kod);
    } catch (err) {
      setHata(getApiErrorMessage(err, 'Doğrulama başarısız'));
      setIslemde(false);
    }
  };

  const tekrarGonder = async () => {
    setHata('');
    setIslemde(true);
    try {
      const yeni = await onTekrarGonder();
      setKod('');
      tekrarYenile(yeni.tekrarGondermeSaniye);
      gecerlilikYenile(yeni.gecerlilikSaniye);
    } catch (err) {
      setHata(getApiErrorMessage(err, 'Kod tekrar gönderilemedi'));
    } finally {
      setIslemde(false);
    }
  };

  return (
    <form className="login-kayit-form" onSubmit={dogrula} noValidate>
      <p className="login-kayit-aciklama">
        <strong className="ui-sayi">{dogrulama.maskeliTelefon}</strong> numaralı telefonunuza 6 haneli bir doğrulama
        kodu gönderdik. Hesabınızı oluşturmak için kodu giriniz.
      </p>

      <label className="login-alan">
        <span>Doğrulama Kodu</span>
        <input
          className="ui-sayi login-kod-input"
          inputMode="numeric"
          autoComplete="one-time-code"
          value={kod}
          onChange={(e) => setKod(e.target.value.replace(/\D/g, '').slice(0, 6))}
          maxLength={6}
          placeholder="••••••"
          autoFocus
          disabled={islemde}
        />
      </label>

      <p className={`login-kod-sure${gecerlilikKalan === 0 ? ' login-kod-sure-doldu' : ''}`}>
        {gecerlilikKalan > 0
          ? `Kodun geçerlilik süresi: ${sureMetni(gecerlilikKalan)}`
          : 'Kodun süresi doldu, lütfen yeni kod isteyiniz.'}
      </p>

      <Bildirim mesaj={hata} onKapat={() => setHata('')} />

      <button type="submit" className="login-buton" disabled={islemde || gecerlilikKalan === 0}>
        {islemde ? 'Doğrulanıyor...' : 'Doğrula ve Hesabımı Oluştur'}
      </button>

      <p className="login-alt-link">
        Kod gelmedi mi?{' '}
        <button type="button" className="login-link-btn" onClick={tekrarGonder} disabled={islemde || tekrarKalan > 0}>
          {tekrarKalan > 0 ? `Tekrar gönder (${tekrarKalan} sn)` : 'Tekrar gönder'}
        </button>
        {' · '}
        <button type="button" className="login-link-btn" onClick={onDuzenle} disabled={islemde}>
          Bilgileri düzenle
        </button>
      </p>
    </form>
  );
}

export default function HastaKayitFormu({ onKayitTamam, onGiriseDon }) {
  const { hastaKayitOl } = useAuth();
  const [form, setForm] = useState(BOS_FORM);
  const [hata, setHata] = useState('');
  const [gonderiliyor, setGonderiliyor] = useState(false);
  const [dogrulama, setDogrulama] = useState(null);

  const degistir = (e) => {
    const { name, value } = e.target;
    let deger = value;
    if (name === 'tckimlik') deger = value.replace(/\D/g, '').slice(0, 11);
    if (name === 'cepTelefon') deger = cepTelefonSinirla(value);
    setForm((onceki) => ({ ...onceki, [name]: deger }));
  };

  const kodIste = async () => {
    const { data } = await authService.hastaKayitDogrulamaKodu(kayitGovdesi(form));
    return data;
  };

  const kodGonder = async (e) => {
    e.preventDefault();
    const formDogrulama = formHatasi(form);
    if (formDogrulama) {
      setHata(formDogrulama);
      return;
    }
    setHata('');
    setGonderiliyor(true);
    try {
      const sonuc = await kodIste();
      if (sonuc?.dogrulamaGerekli === true && sonuc.dogrulamaId) {
        setDogrulama(sonuc);
        setGonderiliyor(false);
        return;
      }
      if (sonuc?.dogrulamaGerekli !== false) {
        setHata('Doğrulama kodu alınamadı, lütfen tekrar deneyiniz');
        setGonderiliyor(false);
        return;
      }
      onKayitTamam(await hastaKayitOl(kayitGovdesi(form)));
    } catch (err) {
      setHata(getApiErrorMessage(err, 'Hesabınız oluşturulamadı'));
      setGonderiliyor(false);
    }
  };

  const koduDogrula = async (kod) => {
    const kullanici = await hastaKayitOl({
      ...kayitGovdesi(form),
      dogrulamaId: dogrulama.dogrulamaId,
      dogrulamaKodu: kod,
    });
    setForm(BOS_FORM);
    onKayitTamam(kullanici);
  };

  const tekrarGonder = async () => {
    const sonuc = await kodIste();
    setDogrulama(sonuc);
    return sonuc;
  };

  if (dogrulama) {
    return (
      <SmsKodAdimi
        dogrulama={dogrulama}
        onDogrula={koduDogrula}
        onTekrarGonder={tekrarGonder}
        onDuzenle={() => setDogrulama(null)}
      />
    );
  }

  return (
    <form className="login-kayit-form" onSubmit={kodGonder} noValidate>
      <p className="login-kayit-aciklama">
        İlk kez randevu alacaksanız hesabınızı oluşturun. Kliniğimizde daha önce kaydınız varsa, klinikte kayıtlı cep
        telefonunuzu giriniz.
      </p>

      <div className="login-satir">
        <label className="login-alan">
          <span>Ad</span>
          <input name="name" value={form.name} onChange={degistir} maxLength={50} autoComplete="given-name" autoFocus disabled={gonderiliyor} />
        </label>
        <label className="login-alan">
          <span>Soyad</span>
          <input name="surname" value={form.surname} onChange={degistir} maxLength={50} autoComplete="family-name" disabled={gonderiliyor} />
        </label>
      </div>

      <label className="login-alan">
        <span>T.C. Kimlik No</span>
        <input
          name="tckimlik"
          className="ui-sayi"
          inputMode="numeric"
          value={form.tckimlik}
          onChange={degistir}
          maxLength={11}
          placeholder="11 haneli T.C. kimlik no"
          autoComplete="username"
          disabled={gonderiliyor}
        />
      </label>

      <label className="login-alan">
        <span>Cep Telefonu</span>
        <input
          name="cepTelefon"
          type="tel"
          className="ui-sayi"
          inputMode="tel"
          value={form.cepTelefon}
          onChange={degistir}
          maxLength={20}
          placeholder="05xx xxx xx xx"
          autoComplete="tel"
          disabled={gonderiliyor}
        />
      </label>

      <label className="login-alan">
        <span>E-posta <em className="login-istege-bagli">(isteğe bağlı)</em></span>
        <input name="email" type="email" value={form.email} onChange={degistir} maxLength={100} autoComplete="email" disabled={gonderiliyor} />
      </label>

      <div className="login-satir">
        <label className="login-alan">
          <span>Şifre</span>
          <input
            name="password"
            type="password"
            value={form.password}
            onChange={degistir}
            maxLength={64}
            placeholder="En az 6 karakter"
            autoComplete="new-password"
            disabled={gonderiliyor}
          />
        </label>
        <label className="login-alan">
          <span>Şifre Tekrar</span>
          <input
            name="passwordTekrar"
            type="password"
            value={form.passwordTekrar}
            onChange={degistir}
            maxLength={64}
            autoComplete="new-password"
            disabled={gonderiliyor}
          />
        </label>
      </div>

      <Bildirim mesaj={hata} onKapat={() => setHata('')} />

      <button type="submit" className="login-buton" disabled={gonderiliyor}>
        {gonderiliyor ? 'Gönderiliyor...' : 'Doğrulama Kodu Gönder'}
      </button>

      <p className="login-alt-link">
        Zaten hesabınız var mı?{' '}
        <button type="button" className="login-link-btn" onClick={onGiriseDon} disabled={gonderiliyor}>Giriş yapın</button>
      </p>
    </form>
  );
}
