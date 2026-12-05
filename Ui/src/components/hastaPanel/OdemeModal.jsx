import { useState } from 'react';
import { hastaPanelService } from '../../services/hastaPanelService';
import { getApiErrorMessage } from '../../utils/apiError';
import Bildirim from '../bildirim/Bildirim';
import Ikon from '../ui/Ikon';
import '../hastaKayit/HastaKayitModal.css';
import { kisaTarihFormat, paraFormat } from './hastaPanelYardimci';

const BOS_KART = { adSoyad: '', numara: '', skt: '', cvv: '' };

const numaraBicimle = (deger) =>
  deger.replace(/\D/g, '').slice(0, 16).replace(/(\d{4})(?=\d)/g, '$1 ');

function sktBicimle(deger) {
  const rakam = deger.replace(/\D/g, '').slice(0, 4);
  return rakam.length > 2 ? `${rakam.slice(0, 2)}/${rakam.slice(2)}` : rakam;
}

function kartHatasi(kart) {
  if (kart.adSoyad.trim().length < 3) return 'Kart üzerindeki ad soyadı giriniz';
  if (kart.numara.replace(/\D/g, '').length !== 16) return 'Kart numarası 16 haneli olmalıdır';
  const m = /^(\d{2})\/(\d{2})$/.exec(kart.skt);
  if (!m || Number(m[1]) < 1 || Number(m[1]) > 12) return 'Son kullanma tarihini AA/YY formatında giriniz';
  const sonGun = new Date(2000 + Number(m[2]), Number(m[1]), 0, 23, 59, 59);
  if (sonGun < new Date()) return 'Kartın son kullanma tarihi geçmiş';
  if (!/^\d{3}$/.test(kart.cvv)) return 'CVV 3 haneli olmalıdır';
  return '';
}

export default function OdemeModal({ muayene, onOdendi, onKapat }) {
  const [kart, setKart] = useState(BOS_KART);
  const [hata, setHata] = useState('');
  const [gonderiliyor, setGonderiliyor] = useState(false);

  const degistir = (e) => {
    const { name, value } = e.target;
    let deger = value;
    if (name === 'numara') deger = numaraBicimle(value);
    if (name === 'skt') deger = sktBicimle(value);
    if (name === 'cvv') deger = value.replace(/\D/g, '').slice(0, 3);
    setKart((onceki) => ({ ...onceki, [name]: deger }));
  };

  const ode = async (e) => {
    e.preventDefault();
    const dogrulama = kartHatasi(kart);
    if (dogrulama) {
      setHata(dogrulama);
      return;
    }
    setHata('');
    setGonderiliyor(true);
    try {
      const res = await hastaPanelService.odemeYap(muayene.muayeneId);
      setKart(BOS_KART);
      onOdendi(res.data?.data ?? muayene.borc);
    } catch (err) {
      setHata(getApiErrorMessage(err, 'Ödeme yapılamadı'));
      setGonderiliyor(false);
    }
  };

  return (
    <div className="hkm-overlay" onClick={gonderiliyor ? undefined : onKapat}>
      <div className="hkm-kart hp-odeme-modal" onClick={(e) => e.stopPropagation()}>
        <div className="hkm-baslik">
          <div>
            <h2>Online Ödeme</h2>
            <p>{muayene.poliklinik} · {kisaTarihFormat(muayene.tarih)}</p>
          </div>
          <button className="hkm-kapat-btn" type="button" onClick={onKapat} disabled={gonderiliyor}>✕</button>
        </div>

        <div className="hp-odeme-tutar">
          <span>Ödenecek tutar</span>
          <strong className="ui-sayi">{paraFormat(muayene.borc)}</strong>
        </div>

        <p className="hp-odeme-not">
          <Ikon ad="kilit" />
          <span>
            Bu ekran deneme amaçlıdır: kart bilgileriniz yalnızca biçim kontrolü için kullanılır, hiçbir yere gönderilmez
            ve saklanmaz.
          </span>
        </p>

        <form onSubmit={ode} autoComplete="off">
          <label className="hkm-alan">
            <span>Kart Üzerindeki Ad Soyad</span>
            <input name="adSoyad" value={kart.adSoyad} onChange={degistir} maxLength={60} disabled={gonderiliyor} autoComplete="off" />
          </label>
          <label className="hkm-alan">
            <span>Kart Numarası</span>
            <input
              name="numara"
              className="ui-sayi"
              inputMode="numeric"
              value={kart.numara}
              onChange={degistir}
              placeholder="0000 0000 0000 0000"
              disabled={gonderiliyor}
              autoComplete="off"
            />
          </label>
          <div className="hkm-satir-2">
            <label className="hkm-alan">
              <span>Son Kullanma (AA/YY)</span>
              <input
                name="skt"
                className="ui-sayi"
                inputMode="numeric"
                value={kart.skt}
                onChange={degistir}
                placeholder="AA/YY"
                disabled={gonderiliyor}
                autoComplete="off"
              />
            </label>
            <label className="hkm-alan">
              <span>CVV</span>
              <input
                name="cvv"
                type="password"
                className="ui-sayi"
                inputMode="numeric"
                value={kart.cvv}
                onChange={degistir}
                placeholder="•••"
                disabled={gonderiliyor}
                autoComplete="off"
              />
            </label>
          </div>

          <Bildirim mesaj={hata} onKapat={() => setHata('')} />

          <div className="hkm-footer">
            <button type="button" className="hkm-btn" onClick={onKapat} disabled={gonderiliyor}>Vazgeç</button>
            <button type="submit" className="hkm-btn hkm-btn-birincil" disabled={gonderiliyor}>
              {gonderiliyor ? 'Ödeme alınıyor...' : `${paraFormat(muayene.borc)} Öde`}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
