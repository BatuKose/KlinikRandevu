import { useEffect, useState } from 'react';
import { parametreService } from '../../services/parametreService';
import { getApiErrorMessage } from '../../utils/apiError';
import Bildirim from '../bildirim/Bildirim';
import '../hastaKayit/HastaKayitModal.css';
import './RandevuIptalModal.css';

const ACIKLAMA_MAX = 500;

/**
 * Randevu iptalinde neden seçtirir. Nedenler Sistem Yönetimi > İptal Nedenleri'nden gelir.
 * onOnayla(nedenId, aciklama) promise döner; hata fırlatırsa mesaj modalda gösterilir.
 */
const varsayilanNedenleriGetir = () => parametreService.iptalNedenleriGetir(true);

export default function RandevuIptalModal({
  altBaslik,
  onOnayla,
  onKapat,
  nedenleriGetir = varsayilanNedenleriGetir,
  bosMesaj = 'Tanımlı iptal nedeni yok. Sistem Yönetimi > İptal Nedenleri ekranından ekleyiniz.',
}) {
  const [nedenler, setNedenler] = useState([]);
  const [yukleniyor, setYukleniyor] = useState(true);
  const [seciliId, setSeciliId] = useState(null);
  const [aciklama, setAciklama] = useState('');
  const [gonderiliyor, setGonderiliyor] = useState(false);
  const [hata, setHata] = useState('');

  useEffect(() => {
    let iptal = false;
    nedenleriGetir()
      .then((res) => {
        if (!iptal) setNedenler(res.data?.data || []);
      })
      .catch((err) => {
        if (!iptal) setHata(getApiErrorMessage(err, 'İptal nedenleri yüklenemedi'));
      })
      .finally(() => {
        if (!iptal) setYukleniyor(false);
      });
    return () => {
      iptal = true;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const secili = nedenler.find((n) => n.id === seciliId);
  const aciklamaZorunlu = !!secili?.aciklamaZorunlu;

  const submit = async (e) => {
    e.preventDefault();
    if (!secili) {
      setHata('Lütfen bir iptal nedeni seçiniz');
      return;
    }
    if (aciklamaZorunlu && !aciklama.trim()) {
      setHata('Bu iptal nedeni için açıklama zorunludur');
      return;
    }
    setHata('');
    setGonderiliyor(true);
    try {
      await onOnayla(secili.id, aciklama.trim());
    } catch (err) {
      setHata(getApiErrorMessage(err, 'Randevu iptal edilemedi'));
      setGonderiliyor(false);
    }
  };

  return (
    <div className="hkm-overlay" onClick={gonderiliyor ? undefined : onKapat}>
      <div className="hkm-kart" onClick={(e) => e.stopPropagation()}>
        <div className="hkm-baslik">
          <div>
            <h2>Randevu İptali</h2>
            {altBaslik && <p>{altBaslik}</p>}
          </div>
          <button className="hkm-kapat-btn" onClick={onKapat} type="button" disabled={gonderiliyor}>✕</button>
        </div>

        <form onSubmit={submit}>
          <fieldset className="rim-nedenler" disabled={gonderiliyor}>
            <legend>İptal nedeni</legend>
            {yukleniyor && <div className="ui-soluk">Yükleniyor...</div>}
            {!yukleniyor && nedenler.length === 0 && !hata && (
              <div className="rim-bos">{bosMesaj}</div>
            )}
            {nedenler.map((n) => (
              <label key={n.id} className={`rim-neden${seciliId === n.id ? ' rim-neden-secili' : ''}`}>
                <input
                  type="radio"
                  name="iptalNedeni"
                  checked={seciliId === n.id}
                  onChange={() => {
                    setSeciliId(n.id);
                    setHata('');
                  }}
                />
                <span className="rim-neden-ad">{n.randevuIptalNedeni}</span>
                {n.aciklamaZorunlu && <span className="ui-rozet ui-rozet-uyari">Açıklama gerekli</span>}
              </label>
            ))}
          </fieldset>

          <label className="hkm-alan">
            <span>
              Açıklama {aciklamaZorunlu ? <em className="rim-zorunlu">*</em> : <em className="rim-istege">(isteğe bağlı)</em>}
            </span>
            <textarea
              rows={3}
              value={aciklama}
              maxLength={ACIKLAMA_MAX}
              onChange={(e) => setAciklama(e.target.value)}
              disabled={gonderiliyor}
              placeholder={aciklamaZorunlu ? 'İptal nedenini açıklayınız' : 'Eklemek istediğiniz bir not varsa yazınız'}
            />
            <small className="rim-sayac">{aciklama.length}/{ACIKLAMA_MAX}</small>
          </label>

          <Bildirim mesaj={hata} onKapat={() => setHata('')} />

          <div className="hkm-footer">
            <button type="button" className="hkm-btn" onClick={onKapat} disabled={gonderiliyor}>
              Vazgeç
            </button>
            <button
              type="submit"
              className="hkm-btn rim-onayla-btn"
              disabled={gonderiliyor || yukleniyor || nedenler.length === 0}
            >
              {gonderiliyor ? 'İptal ediliyor...' : 'Randevuyu İptal Et'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
