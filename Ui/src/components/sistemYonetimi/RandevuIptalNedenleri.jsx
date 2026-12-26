import { useState, useEffect, useCallback } from 'react';
import { parametreService } from '../../services/parametreService';
import { getApiErrorMessage } from '../../utils/apiError';
import Bildirim from '../bildirim/Bildirim';
import './EmailAyarlari.css';

function IptalNedeniModal({ neden, onKaydet, onKapat }) {
  const [form, setForm] = useState({
    randevuIptalNedeni: neden?.randevuIptalNedeni || '',
    aciklamaZorunlu: neden?.aciklamaZorunlu ?? false,
    sadeceHastaGirebilir: neden?.sadeceHastaGirebilir ?? false,
  });
  const [yukleniyor, setYukleniyor] = useState(false);
  const [hata, setHata] = useState('');

  const handleSubmit = async (e) => {
    e.preventDefault();
    setHata('');
    setYukleniyor(true);
    try {
      await onKaydet({
        randevuIptalNedeni: form.randevuIptalNedeni.trim(),
        aciklamaZorunlu: form.aciklamaZorunlu,
        sadeceHastaGirebilir: form.sadeceHastaGirebilir,
      });
    } catch (err) {
      setHata(getApiErrorMessage(err, 'İptal nedeni kaydedilemedi'));
    } finally {
      setYukleniyor(false);
    }
  };

  return (
    <div className="modal-overlay" onClick={onKapat}>
      <div className="modal-kart" onClick={(e) => e.stopPropagation()}>
        <div className="modal-baslik">
          <h2>{neden ? 'İptal Nedeni Güncelle' : 'Yeni İptal Nedeni'}</h2>
          <button className="kapat-btn" onClick={onKapat}>✕</button>
        </div>
        <form onSubmit={handleSubmit}>
          <div className="form-alani">
            <label>İptal Nedeni <span className="zorunlu">*</span></label>
            <input
              value={form.randevuIptalNedeni}
              onChange={(e) => setForm((f) => ({ ...f, randevuIptalNedeni: e.target.value }))}
              required
              maxLength={200}
              autoFocus
              placeholder="Örn. Hasta talebiyle, Doktor izinli"
            />
          </div>
          <label className="form-alani iptal-nedeni-checkbox">
            <input
              type="checkbox"
              checked={form.aciklamaZorunlu}
              onChange={(e) => setForm((f) => ({ ...f, aciklamaZorunlu: e.target.checked }))}
            />
            <span>İptal ederken açıklama girilmesi zorunlu olsun</span>
          </label>
          <label className="form-alani iptal-nedeni-checkbox">
            <input
              type="checkbox"
              checked={form.sadeceHastaGirebilir}
              onChange={(e) => setForm((f) => ({ ...f, sadeceHastaGirebilir: e.target.checked }))}
            />
            <span>Bu nedeni sadece hasta seçebilsin</span>
          </label>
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

export default function RandevuIptalNedenleri() {
  const [nedenler, setNedenler] = useState([]);
  const [yukleniyor, setYukleniyor] = useState(false);
  const [islemdekiId, setIslemdekiId] = useState(null);
  const [mesaj, setMesaj] = useState({ tip: '', metin: '' });
  const [modalAcik, setModalAcik] = useState(false);
  const [seciliNeden, setSeciliNeden] = useState(null);
  const [silinenleriGoster, setSilinenleriGoster] = useState(false);

  const nedenleriYukle = useCallback(async () => {
    setYukleniyor(true);
    try {
      const res = await parametreService.iptalNedenleriGetir(false);
      setNedenler(res.data?.data || []);
    } catch (err) {
      setMesaj({ tip: 'hata', metin: getApiErrorMessage(err, 'İptal nedenleri yüklenemedi') });
    } finally {
      setYukleniyor(false);
    }
  }, []);

  useEffect(() => {
    // eslint-disable-next-line react/set-state-in-effect
    nedenleriYukle();
  }, [nedenleriYukle]);

  const modalAc = (neden = null) => {
    setSeciliNeden(neden);
    setModalAcik(true);
  };

  const modalKapat = () => {
    setModalAcik(false);
    setSeciliNeden(null);
  };

  const kaydet = async (form) => {
    if (seciliNeden) {
      await parametreService.iptalNedeniGuncelle(seciliNeden.id, form);
      setMesaj({ tip: 'basari', metin: 'İptal nedeni güncellendi.' });
    } else {
      await parametreService.iptalNedeniEkle(form);
      setMesaj({ tip: 'basari', metin: 'İptal nedeni eklendi.' });
    }
    modalKapat();
    nedenleriYukle();
  };

  const sil = async (neden) => {
    if (!window.confirm(`"${neden.randevuIptalNedeni}" silinsin mi? Randevu iptalinde artık seçilemeyecek.`)) return;
    setIslemdekiId(neden.id);
    try {
      await parametreService.iptalNedeniSil(neden.id);
      setMesaj({ tip: 'basari', metin: 'İptal nedeni silindi.' });
      nedenleriYukle();
    } catch (err) {
      setMesaj({ tip: 'hata', metin: getApiErrorMessage(err, 'İptal nedeni silinemedi') });
    } finally {
      setIslemdekiId(null);
    }
  };

  const aktifSayisi = nedenler.filter((n) => n.aktif).length;
  const gosterilecek = silinenleriGoster ? nedenler : nedenler.filter((n) => n.aktif);

  return (
    <>
      <div className="ust-bar">
        <div>
          {!yukleniyor && aktifSayisi === 0 && (
            <span className="email-uyari">Tanımlı iptal nedeni yok — randevular iptal edilemez.</span>
          )}
        </div>
        <div className="buton-grup">
          <label className="iptal-nedeni-filtre">
            <input
              type="checkbox"
              checked={silinenleriGoster}
              onChange={(e) => setSilinenleriGoster(e.target.checked)}
            />
            Silinenleri göster
          </label>
          <button className="ekle-btn" onClick={() => modalAc()}>+ Yeni İptal Nedeni</button>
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
                <th>ID</th>
                <th>İptal Nedeni</th>
                <th>Açıklama</th>
                <th>Seçebilen</th>
                <th>Durum</th>
                <th>İşlem</th>
              </tr>
            </thead>
            <tbody>
              {gosterilecek.length === 0 ? (
                <tr>
                  <td colSpan={6} className="bos-satir">Tanımlı iptal nedeni bulunamadı</td>
                </tr>
              ) : (
                gosterilecek.map((n) => (
                  <tr key={n.id}>
                    <td>{n.id}</td>
                    <td className="parametre-adi">{n.randevuIptalNedeni}</td>
                    <td>
                      <span className={`badge ${n.aciklamaZorunlu ? 'badge-aktif' : 'badge-pasif'}`}>
                        {n.aciklamaZorunlu ? 'Zorunlu' : 'İsteğe bağlı'}
                      </span>
                    </td>
                    <td>
                      <span className={`badge ${n.sadeceHastaGirebilir ? 'badge-aktif' : 'badge-pasif'}`}>
                        {n.sadeceHastaGirebilir ? 'Sadece hasta' : 'Herkes'}
                      </span>
                    </td>
                    <td>
                      <span className={`badge ${n.aktif ? 'badge-aktif' : 'badge-pasif'}`}>
                        {n.aktif ? 'Aktif' : 'Silindi'}
                      </span>
                    </td>
                    <td>
                      {n.aktif && (
                        <div className="email-islemler">
                          <button className="duzenle-btn" onClick={() => modalAc(n)}>Düzenle</button>
                          <button
                            className="email-durum-btn pasif-yap"
                            onClick={() => sil(n)}
                            disabled={islemdekiId === n.id}
                          >
                            {islemdekiId === n.id ? '...' : 'Sil'}
                          </button>
                        </div>
                      )}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}

      {modalAcik && (
        <IptalNedeniModal
          key={seciliNeden?.id ?? 'yeni'}
          neden={seciliNeden}
          onKaydet={kaydet}
          onKapat={modalKapat}
        />
      )}
    </>
  );
}
