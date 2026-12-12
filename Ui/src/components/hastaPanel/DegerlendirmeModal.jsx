import { useState } from 'react';
import { getApiErrorMessage } from '../../utils/apiError';
import Bildirim from '../bildirim/Bildirim';
import Ikon from '../ui/Ikon';
import '../hastaKayit/HastaKayitModal.css';
import { kisaTarihFormat } from './hastaPanelYardimci';

const PUAN_ETIKETLERI = ['', 'Çok kötü', 'Kötü', 'Orta', 'İyi', 'Çok iyi'];
const YORUM_MIN = 10;
const YORUM_MAX = 500;

export default function DegerlendirmeModal({ bilgi, mevcut, onGonder, onKaydedildi, onKapat }) {
  const duzenleme = Boolean(mevcut);
  const [puan, setPuan] = useState(mevcut?.puan ?? 0);
  const [uzerinde, setUzerinde] = useState(0);
  const [yorum, setYorum] = useState(mevcut?.yorum ?? '');
  const [anonim, setAnonim] = useState(mevcut?.anonim ?? false);
  const [hata, setHata] = useState('');
  const [gonderiliyor, setGonderiliyor] = useState(false);

  const gosterilen = uzerinde || puan;
  const yorumUzunluk = yorum.trim().length;

  const gonder = async (e) => {
    e.preventDefault();
    if (puan < 1) {
      setHata('Lütfen 1 ile 5 arasında bir puan veriniz');
      return;
    }
    if (yorumUzunluk > 0 && yorumUzunluk < YORUM_MIN) {
      setHata(`Yorum en az ${YORUM_MIN} karakter olmalıdır`);
      return;
    }
    setHata('');
    setGonderiliyor(true);
    try {
      await onGonder({ puan, yorum: yorumUzunluk > 0 ? yorum.trim() : null, anonim });
      onKaydedildi();
    } catch (err) {
      setHata(getApiErrorMessage(err, 'Değerlendirmeniz kaydedilemedi'));
      setGonderiliyor(false);
    }
  };

  return (
    <div className="hkm-overlay" onClick={gonderiliyor ? undefined : onKapat}>
      <div className="hkm-kart hp-degerlendirme-modal" onClick={(e) => e.stopPropagation()}>
        <div className="hkm-baslik">
          <div>
            <h2>{duzenleme ? 'Değerlendirmeyi Güncelle' : 'Muayeneyi Değerlendir'}</h2>
            <p>{[bilgi.doktor, bilgi.poliklinik, kisaTarihFormat(bilgi.tarih)].filter(Boolean).join(' · ')}</p>
          </div>
          <button className="hkm-kapat-btn" type="button" onClick={onKapat} disabled={gonderiliyor}>✕</button>
        </div>

        <form onSubmit={gonder}>
          <div className="hp-puan">
            <span className="hp-puan-baslik">Muayene deneyiminizi nasıl puanlarsınız?</span>
            <div className="hp-yildizlar" role="radiogroup" aria-label="Puan" onMouseLeave={() => setUzerinde(0)}>
              {[1, 2, 3, 4, 5].map((deger) => (
                <button
                  key={deger}
                  type="button"
                  role="radio"
                  aria-checked={puan === deger}
                  aria-label={`${deger} - ${PUAN_ETIKETLERI[deger]}`}
                  className={`hp-yildiz${deger <= gosterilen ? ' hp-yildiz-dolu' : ''}`}
                  onMouseEnter={() => setUzerinde(deger)}
                  onClick={() => setPuan(deger)}
                  disabled={gonderiliyor}
                >
                  <Ikon ad="yildiz" />
                </button>
              ))}
            </div>
            <span className="hp-puan-etiket">{gosterilen ? PUAN_ETIKETLERI[gosterilen] : 'Puan seçiniz'}</span>
          </div>

          <label className="hkm-alan">
            <span>Yorumunuz <em className="hp-istege">(isteğe bağlı)</em></span>
            <textarea
              rows={4}
              value={yorum}
              maxLength={YORUM_MAX}
              onChange={(e) => setYorum(e.target.value)}
              placeholder="Deneyiminizi kısaca anlatabilirsiniz"
              disabled={gonderiliyor}
            />
            <small className="hp-karakter-sayac">{yorumUzunluk}/{YORUM_MAX}</small>
          </label>

          <label className="hp-checkbox">
            <input type="checkbox" checked={anonim} onChange={(e) => setAnonim(e.target.checked)} disabled={gonderiliyor} />
            Değerlendirmem anonim olarak paylaşılsın
          </label>

          <Bildirim mesaj={hata} onKapat={() => setHata('')} />

          <div className="hkm-footer">
            <button type="button" className="hkm-btn" onClick={onKapat} disabled={gonderiliyor}>Vazgeç</button>
            <button type="submit" className="hkm-btn hkm-btn-birincil" disabled={gonderiliyor || puan < 1}>
              {gonderiliyor ? 'Kaydediliyor...' : duzenleme ? 'Güncelle' : 'Değerlendirmeyi Gönder'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
