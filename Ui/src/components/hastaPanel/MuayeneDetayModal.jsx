import { useEffect, useState } from 'react';
import { hastaPanelService } from '../../services/hastaPanelService';
import { getApiErrorMessage } from '../../utils/apiError';
import Bildirim from '../bildirim/Bildirim';
import { IskeletListe } from '../ui/Ortak';
import '../hastaKayit/HastaKayitModal.css';
import { kisaTarihFormat, paraFormat, saatFormat, tarihFormat } from './hastaPanelYardimci';

export default function MuayeneDetayModal({ muayeneId, onOde, onKapat }) {
  const [detay, setDetay] = useState(null);
  const [hata, setHata] = useState('');

  useEffect(() => {
    let iptal = false;
    hastaPanelService
      .muayeneDetayGetir(muayeneId)
      .then((res) => {
        if (!iptal) setDetay(res.data?.data || null);
      })
      .catch((err) => {
        if (!iptal) setHata(getApiErrorMessage(err, 'Muayene detayı yüklenemedi'));
      });
    return () => {
      iptal = true;
    };
  }, [muayeneId]);

  const m = detay?.muayene;

  return (
    <div className="hkm-overlay" onClick={onKapat}>
      <div className="hkm-kart hp-detay-modal" onClick={(e) => e.stopPropagation()}>
        <div className="hkm-baslik">
          <div>
            <h2>Muayene Detayı</h2>
            {m && <p>{m.poliklinik} · {m.doktor}</p>}
          </div>
          <button className="hkm-kapat-btn" type="button" onClick={onKapat}>✕</button>
        </div>

        {!detay && !hata && <IskeletListe satir={3} avatar={false} />}

        {m && (
          <div className="hp-detay">
            <div className="hp-detay-ozet">
              <div><span>Tarih</span><strong>{tarihFormat(m.tarih)} {saatFormat(m.tarih)}</strong></div>
              <div><span>Toplam</span><strong className="ui-sayi">{paraFormat(m.toplamTutar)}</strong></div>
              <div><span>Ödenen</span><strong className="ui-sayi">{paraFormat(m.odenenTutar)}</strong></div>
              <div><span>Kalan Borç</span><strong className={`ui-sayi${m.borc > 0 ? ' hp-borc' : ''}`}>{paraFormat(m.borc)}</strong></div>
            </div>

            <section>
              <h3 className="hp-detay-baslik">Teşhisler</h3>
              {detay.teshisler.length === 0 ? (
                <p className="ui-soluk">Teşhis girilmemiş.</p>
              ) : (
                <ul className="hp-teshis-liste">
                  {detay.teshisler.map((t, i) => (
                    <li key={`${t.kod}-${i}`}>
                      {t.kod && <span className="ui-rozet">{t.kod}</span>}
                      <span>{t.ad}</span>
                    </li>
                  ))}
                </ul>
              )}
            </section>

            <section>
              <h3 className="hp-detay-baslik">Tedavi ve Hizmetler</h3>
              {detay.tedaviler.length === 0 ? (
                <p className="ui-soluk">Tedavi kaydı yok.</p>
              ) : (
                <div className="ui-tablo-kapsayici">
                  <table className="ui-tablo">
                    <thead>
                      <tr>
                        <th>Hizmet</th>
                        <th className="ui-tablo-sag">Tutar</th>
                        <th>Durum</th>
                      </tr>
                    </thead>
                    <tbody>
                      {detay.tedaviler.map((t) => (
                        <tr key={t.tedaviId}>
                          <td>{t.ad}{t.kod && <span className="ui-soluk"> · {t.kod}</span>}</td>
                          <td className="ui-tablo-sag ui-sayi">{paraFormat(t.fiyat)}</td>
                          <td>
                            <span className={`ui-rozet ${t.odendi ? 'ui-rozet-basari' : 'ui-rozet-uyari'}`}>
                              {t.odendi ? 'Ödendi' : 'Ödenmedi'}
                            </span>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </section>

            {detay.odemeler.length > 0 && (
              <section>
                <h3 className="hp-detay-baslik">Ödemeler</h3>
                <ul className="hp-odeme-liste">
                  {detay.odemeler.map((o, i) => (
                    <li key={i}>
                      <span>{kisaTarihFormat(o.tarih)}</span>
                      <strong className="ui-sayi">{paraFormat(o.tutar)}</strong>
                    </li>
                  ))}
                </ul>
              </section>
            )}
          </div>
        )}

        <Bildirim mesaj={hata} onKapat={() => setHata('')} />

        <div className="hkm-footer">
          <button type="button" className="hkm-btn" onClick={onKapat}>Kapat</button>
          {m?.borc > 0 && (
            <button type="button" className="hkm-btn hkm-btn-birincil" onClick={() => onOde(m)}>
              {paraFormat(m.borc)} Öde
            </button>
          )}
        </div>
      </div>
    </div>
  );
}
