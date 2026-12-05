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

const BOS_FORM = {
  name: '',
  surname: '',
  kimlikNumarasi: '',
  cepTelefon: '',
  email: '',
  password: '',
  aktifMi: true,
};

function HastaKullaniciModal({ hasta, onKaydet, onKapat }) {
  const duzenleme = !!hasta;
  const [form, setForm] = useState(() =>
    hasta
      ? {
          ...BOS_FORM,
          name: hasta.name || '',
          surname: hasta.surname || '',
          kimlikNumarasi: hasta.kimlikNumarasi || '',
          cepTelefon: telefonGoster(hasta.cepTelefon),
          email: hasta.email || '',
          aktifMi: !!hasta.aktifMi,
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
      : { ...ortak, password: form.password };

    setYukleniyor(true);
    try {
      await onKaydet(govde);
    } catch (err) {
      setHata(getApiErrorMessage(err, 'Hasta kullanıcısı kaydedilemedi'));
    } finally {
      setYukleniyor(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onKapat}>
      <div className="modal-kart kullanici-modal" onClick={(e) => e.stopPropagation()}>
        <div className="modal-baslik">
          <h2>{duzenleme ? 'Hasta Kullanıcısı Güncelle' : 'Yeni Hasta Kullanıcısı'}</h2>
          <button className="kapat-btn" onClick={onKapat}>✕</button>
        </div>
        <form onSubmit={handleSubmit} className="kullanici-form">
          <div className="form-satir">
            <div className="form-alani">
              <label>Ad <span className="zorunlu">*</span></label>
              <input name="name" value={form.name} onChange={handleChange} required maxLength={50} placeholder="Ad" autoFocus />
            </div>
            <div className="form-alani">
              <label>Soyad <span className="zorunlu">*</span></label>
              <input name="surname" value={form.surname} onChange={handleChange} required maxLength={50} placeholder="Soyad" />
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
              <label>E-posta</label>
              <input name="email" type="email" value={form.email} onChange={handleChange} maxLength={100} placeholder="ornek@mail.com" />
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
          </div>

          {duzenleme ? (
            <div className="kullanici-secenekler">
              <label className="iptal-nedeni-checkbox">
                <input type="checkbox" name="aktifMi" checked={form.aktifMi} onChange={handleChange} />
                <span>Aktif</span>
              </label>
            </div>
          ) : null}
          <p className="kullanici-not">
            Hasta, hasta paneline <strong>T.C. kimlik numarası</strong> ve bu şifre ile giriş yapar.
          </p>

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

export default function HastaKullanicilar() {
  const [hastalar, setHastalar] = useState([]);
  const [yukleniyor, setYukleniyor] = useState(false);
  const [mesaj, setMesaj] = useState({ tip: '', metin: '' });
  const [modalAcik, setModalAcik] = useState(false);
  const [secili, setSecili] = useState(null);
  const [pasifleriGoster, setPasifleriGoster] = useState(false);
  const [arama, setArama] = useState('');
  const [islemdekiId, setIslemdekiId] = useState(null);

  const yukle = useCallback(async () => {
    setYukleniyor(true);
    try {
      const res = await parametreService.hastaKullanicilariGetir();
      setHastalar(res.data?.data || []);
    } catch (err) {
      setMesaj({ tip: 'hata', metin: getApiErrorMessage(err, 'Hasta kullanıcıları yüklenemedi') });
    } finally {
      setYukleniyor(false);
    }
  }, []);

  useEffect(() => {
    // eslint-disable-next-line react/set-state-in-effect
    yukle();
  }, [yukle]);

  const modalAc = (hasta = null) => {
    setSecili(hasta);
    setModalAcik(true);
  };

  const modalKapat = () => {
    setModalAcik(false);
    setSecili(null);
  };

  const kaydet = async (govde) => {
    if (secili) {
      await parametreService.hastaKullaniciGuncelle(secili.userID, govde);
      setMesaj({ tip: 'basari', metin: 'Hasta kullanıcısı güncellendi.' });
    } else {
      await parametreService.hastaKullaniciEkle(govde);
      setMesaj({ tip: 'basari', metin: 'Hasta kullanıcısı eklendi.' });
    }
    modalKapat();
    yukle();
  };

  const sil = async (hasta) => {
    if (!window.confirm(`${hasta.name} ${hasta.surname} hasta kullanıcısı silinsin mi? Hasta paneline artık giriş yapamayacak.`)) return;
    setIslemdekiId(hasta.userID);
    try {
      await parametreService.hastaKullaniciSil(hasta.userID);
      setMesaj({ tip: 'basari', metin: 'Hasta kullanıcısı silindi.' });
      yukle();
    } catch (err) {
      setMesaj({ tip: 'hata', metin: getApiErrorMessage(err, 'Hasta kullanıcısı silinemedi') });
    } finally {
      setIslemdekiId(null);
    }
  };

  const gosterilecek = useMemo(() => {
    const metin = arama.trim().toLocaleLowerCase('tr-TR');
    return hastalar.filter((h) => {
      if (!pasifleriGoster && !h.aktifMi) return false;
      if (!metin) return true;
      return [h.name, h.surname, h.kimlikNumarasi, h.cepTelefon, telefonGoster(h.cepTelefon), h.email]
        .join(' ')
        .toLocaleLowerCase('tr-TR')
        .includes(metin);
    });
  }, [hastalar, pasifleriGoster, arama]);

  const pasifSayisi = hastalar.filter((h) => !h.aktifMi).length;

  return (
    <>
      <div className="ust-bar">
        <input
          type="search"
          className="kullanici-arama"
          placeholder="Ad, T.C. veya telefon ara"
          value={arama}
          onChange={(e) => setArama(e.target.value)}
        />
        <div className="buton-grup">
          <label className="iptal-nedeni-filtre">
            <input type="checkbox" checked={pasifleriGoster} onChange={(e) => setPasifleriGoster(e.target.checked)} />
            Silinenleri göster{pasifSayisi > 0 && ` (${pasifSayisi})`}
          </label>
          <button className="ekle-btn" onClick={() => modalAc()}>+ Yeni Hasta Kullanıcısı</button>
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
                  <td colSpan={6} className="bos-satir">
                    {hastalar.length === 0 ? 'Henüz hasta kullanıcısı eklenmemiş' : 'Hasta kullanıcısı bulunamadı'}
                  </td>
                </tr>
              ) : (
                gosterilecek.map((h) => (
                  <tr key={h.userID} className={h.aktifMi ? '' : 'kullanici-pasif-satir'}>
                    <td className="parametre-adi">{`${h.name} ${h.surname}`}</td>
                    <td className="ui-sayi">{h.kimlikNumarasi}</td>
                    <td className="ui-sayi">{telefonGoster(h.cepTelefon)}</td>
                    <td>{h.email || '—'}</td>
                    <td>
                      <span className={`badge ${h.aktifMi ? 'badge-aktif' : 'badge-pasif'}`}>
                        {h.aktifMi ? 'Aktif' : 'Silindi'}
                      </span>
                    </td>
                    <td>
                      <div className="email-islemler">
                        <button className="duzenle-btn" onClick={() => modalAc(h)}>Düzenle</button>
                        {h.aktifMi && (
                          <button
                            className="email-durum-btn pasif-yap"
                            onClick={() => sil(h)}
                            disabled={islemdekiId === h.userID}
                          >
                            {islemdekiId === h.userID ? '...' : 'Sil'}
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}

      {modalAcik && <HastaKullaniciModal hasta={secili} onKaydet={kaydet} onKapat={modalKapat} />}
    </>
  );
}
