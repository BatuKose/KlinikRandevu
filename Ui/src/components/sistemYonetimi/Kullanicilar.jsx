import { useState, useEffect, useCallback, useMemo } from 'react';
import { parametreService } from '../../services/parametreService';
import { getApiErrorMessage } from '../../utils/apiError';
import Bildirim from '../bildirim/Bildirim';
import './EmailAyarlari.css';
import './Kullanicilar.css';
import {
  cepTelefonHatasi,
  cepTelefonSinirla,
  cepTelefonTemizle,
  kimlikHatasi,
  telefonGoster,
} from './kullaniciYardimci';

// Ekleme: userEkleDTO · Güncelleme: userGuncelleDTO (kullanıcı adı değişmez, şifre boşsa korunur).
const BOS_FORM = {
  name: '',
  surname: '',
  kimlikNumarasi: '',
  cepTelefon: '',
  username: '',
  email: '',
  password: '',
  aktifMi: true,
};

function KullaniciModal({ kullanici, onKaydet, onKapat }) {
  const duzenleme = !!kullanici;
  const [form, setForm] = useState(() =>
    kullanici
      ? {
          ...BOS_FORM,
          name: kullanici.name || '',
          surname: kullanici.surname || '',
          kimlikNumarasi: kullanici.kimlikNumarasi || '',
          cepTelefon: telefonGoster(kullanici.cepTelefon),
          username: kullanici.userName || '',
          email: kullanici.email || '',
          aktifMi: !!kullanici.aktifMi,
        }
      : BOS_FORM
  );
  const [yukleniyor, setYukleniyor] = useState(false);
  const [hata, setHata] = useState('');

  const handleChange = (e) => {
    const { name, value, type, checked } = e.target;
    let deger = type === 'checkbox' ? checked : value;
    if (name === 'kimlikNumarasi') deger = value.replace(/\D/g, '').slice(0, 11);
    if (name === 'cepTelefon') deger = cepTelefonSinirla(value);
    setForm((prev) => ({ ...prev, [name]: deger }));
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setHata('');
    const dogrulamaHatasi = kimlikHatasi(form.kimlikNumarasi) || cepTelefonHatasi(form.cepTelefon);
    if (dogrulamaHatasi) {
      setHata(dogrulamaHatasi);
      return;
    }

    const ortak = {
      name: form.name.trim(),
      surname: form.surname.trim(),
      kimlikNumarasi: form.kimlikNumarasi,
      cepTelefon: cepTelefonTemizle(form.cepTelefon),
      email: form.email.trim() || null,
    };
    const govde = duzenleme
      ? { ...ortak, aktifMi: form.aktifMi, yeniSifre: form.password || null }
      : { ...ortak, username: form.username.trim(), password: form.password };

    setYukleniyor(true);
    try {
      await onKaydet(govde);
    } catch (err) {
      setHata(getApiErrorMessage(err, 'Kullanıcı kaydedilemedi'));
    } finally {
      setYukleniyor(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onKapat}>
      <div className="modal-kart kullanici-modal" onClick={(e) => e.stopPropagation()}>
        <div className="modal-baslik">
          <h2>{duzenleme ? 'Kullanıcı Güncelle' : 'Yeni Kullanıcı'}</h2>
          <button className="kapat-btn" onClick={onKapat}>✕</button>
        </div>
        <form onSubmit={handleSubmit} className="kullanici-form">
          <div className="form-satir">
            <div className="form-alani">
              <label>Ad <span className="zorunlu">*</span></label>
              <input name="name" value={form.name} onChange={handleChange} required placeholder="Ad" autoFocus />
            </div>
            <div className="form-alani">
              <label>Soyad <span className="zorunlu">*</span></label>
              <input name="surname" value={form.surname} onChange={handleChange} required placeholder="Soyad" />
            </div>
          </div>
          <div className="form-satir">
            <div className="form-alani">
              <label>T.C. Kimlik No <span className="zorunlu">*</span></label>
              <input
                name="kimlikNumarasi"
                className="ui-sayi"
                value={form.kimlikNumarasi}
                onChange={handleChange}
                inputMode="numeric"
                maxLength={11}
                required
                placeholder="11 haneli T.C. kimlik no"
              />
            </div>
            <div className="form-alani">
              <label>Cep Telefonu <span className="zorunlu">*</span></label>
              <input
                name="cepTelefon"
                className="ui-sayi"
                type="tel"
                inputMode="tel"
                value={form.cepTelefon}
                onChange={handleChange}
                maxLength={20}
                required
                placeholder="05xx xxx xx xx"
              />
            </div>
          </div>
          <div className="form-satir">
            <div className="form-alani">
              <label>Kullanıcı Adı {!duzenleme && <span className="zorunlu">*</span>}</label>
              <input
                name="username"
                value={form.username}
                onChange={handleChange}
                required={!duzenleme}
                disabled={duzenleme}
                title={duzenleme ? 'Kullanıcı adı değiştirilemez' : undefined}
                placeholder="Kullanıcı adı"
              />
            </div>
            <div className="form-alani">
              <label>E-posta</label>
              <input name="email" type="email" value={form.email} onChange={handleChange} placeholder="ornek@mail.com" />
            </div>
          </div>
          <div className="form-alani">
            <label>
              {duzenleme ? 'Yeni Şifre' : 'Şifre'} {!duzenleme && <span className="zorunlu">*</span>}
            </label>
            <input
              name="password"
              type="password"
              value={form.password}
              onChange={handleChange}
              required={!duzenleme}
              minLength={4}
              autoComplete="new-password"
              placeholder={duzenleme ? 'Boş bırakılırsa şifre değişmez' : 'Şifre (min 4 karakter)'}
            />
          </div>

          {duzenleme ? (
            <div className="kullanici-secenekler">
              <label className="iptal-nedeni-checkbox">
                <input type="checkbox" name="aktifMi" checked={form.aktifMi} onChange={handleChange} />
                <span>Aktif</span>
              </label>
            </div>
          ) : (
            <p className="kullanici-not">Yeni kullanıcı personel olarak ve aktif durumda kaydedilir.</p>
          )}

          <Bildirim mesaj={hata} onKapat={() => setHata('')} />
          <div className="modal-footer">
            <button type="button" className="iptal-btn" onClick={onKapat}>Vazgeç</button>
            <button type="submit" className="kaydet-btn" disabled={yukleniyor}>
              {yukleniyor ? 'Kaydediliyor...' : 'Kaydet'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

export default function Kullanicilar() {
  const [kullanicilar, setKullanicilar] = useState([]);
  const [yukleniyor, setYukleniyor] = useState(false);
  const [mesaj, setMesaj] = useState({ tip: '', metin: '' });
  const [modalAcik, setModalAcik] = useState(false);
  const [secili, setSecili] = useState(null);
  const [pasifleriGoster, setPasifleriGoster] = useState(false);
  const [arama, setArama] = useState('');

  const yukle = useCallback(async () => {
    setYukleniyor(true);
    try {
      const res = await parametreService.kullanicilariGetir();
      setKullanicilar(res.data?.data || []);
    } catch (err) {
      setMesaj({ tip: 'hata', metin: getApiErrorMessage(err, 'Kullanıcılar yüklenemedi') });
    } finally {
      setYukleniyor(false);
    }
  }, []);

  useEffect(() => {
    // eslint-disable-next-line react/set-state-in-effect
    yukle();
  }, [yukle]);

  const modalAc = (kullanici = null) => {
    setSecili(kullanici);
    setModalAcik(true);
  };

  const modalKapat = () => {
    setModalAcik(false);
    setSecili(null);
  };

  const kaydet = async (govde) => {
    if (secili) {
      await parametreService.kullaniciGuncelle(secili.userID, govde);
      setMesaj({ tip: 'basari', metin: 'Kullanıcı güncellendi.' });
    } else {
      await parametreService.kullaniciEkle(govde);
      setMesaj({ tip: 'basari', metin: 'Kullanıcı başarıyla eklendi.' });
    }
    modalKapat();
    yukle();
  };

  const gosterilecek = useMemo(() => {
    const metin = arama.trim().toLocaleLowerCase('tr-TR');
    return kullanicilar.filter((k) => {
      if (!pasifleriGoster && !k.aktifMi) return false;
      if (!metin) return true;
      return [k.name, k.surname, k.userName, k.kimlikNumarasi, k.cepTelefon, k.email]
        .join(' ')
        .toLocaleLowerCase('tr-TR')
        .includes(metin);
    });
  }, [kullanicilar, pasifleriGoster, arama]);

  const pasifSayisi = kullanicilar.filter((k) => !k.aktifMi).length;

  return (
    <>
      <div className="ust-bar">
        <input
          type="search"
          className="kullanici-arama"
          placeholder="Ad, kullanıcı adı, T.C. veya telefon ara"
          value={arama}
          onChange={(e) => setArama(e.target.value)}
        />
        <div className="buton-grup">
          <label className="iptal-nedeni-filtre">
            <input type="checkbox" checked={pasifleriGoster} onChange={(e) => setPasifleriGoster(e.target.checked)} />
            Pasifleri göster{pasifSayisi > 0 && ` (${pasifSayisi})`}
          </label>
          <button className="ekle-btn" onClick={() => modalAc()}>+ Yeni Kullanıcı</button>
        </div>
      </div>

      <Bildirim
        mesaj={mesaj.metin}
        tip={mesaj.tip === 'basari' ? 'basari' : 'hata'}
        onKapat={() => setMesaj({ tip: '', metin: '' })}
      />

      {yukleniyor ? (
        <div className="yukleniyor">Yükleniyor...</div>
      ) : (
        <div className="tablo-kapsayici">
          <table className="tablo">
            <thead>
              <tr>
                <th>Ad Soyad</th>
                <th>Kullanıcı Adı</th>
                <th>T.C. Kimlik No</th>
                <th>Cep Telefonu</th>
                <th>E-posta</th>
                <th>Durum</th>
                <th>İşlem</th>
              </tr>
            </thead>
            <tbody>
              {gosterilecek.length === 0 ? (
                <tr>
                  <td colSpan={7} className="bos-satir">Kullanıcı bulunamadı</td>
                </tr>
              ) : (
                gosterilecek.map((k) => (
                  <tr key={k.userID} className={k.aktifMi ? '' : 'kullanici-pasif-satir'}>
                    <td className="parametre-adi">{`${k.name} ${k.surname}`}</td>
                    <td>{k.userName}</td>
                    <td className="ui-sayi">{k.kimlikNumarasi || <span className="kullanici-eksik">Girilmemiş</span>}</td>
                    <td className="ui-sayi">{telefonGoster(k.cepTelefon) || <span className="kullanici-eksik">Girilmemiş</span>}</td>
                    <td>{k.email || '—'}</td>
                    <td>
                      <span className={`badge ${k.aktifMi ? 'badge-aktif' : 'badge-pasif'}`}>
                        {k.aktifMi ? 'Aktif' : 'Pasif'}
                      </span>
                    </td>
                    <td>
                      <button className="duzenle-btn" onClick={() => modalAc(k)}>Düzenle</button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}

      {modalAcik && <KullaniciModal kullanici={secili} onKaydet={kaydet} onKapat={modalKapat} />}
    </>
  );
}
