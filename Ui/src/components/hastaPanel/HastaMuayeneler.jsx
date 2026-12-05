import { useState } from 'react';
import { BosDurum } from '../ui/Ortak';
import MuayeneDetayModal from './MuayeneDetayModal';
import OdemeModal from './OdemeModal';
import { kisaTarihFormat, paraFormat } from './hastaPanelYardimci';

function odemeDurumu(m) {
  if (m.toplamTutar <= 0) return { metin: 'Ücret yok', sinif: '' };
  if (m.borc > 0) return { metin: 'Borç var', sinif: 'ui-rozet-uyari' };
  return { metin: 'Ödendi', sinif: 'ui-rozet-basari' };
}

function taahutnameDurumu(t) {
  if (t.iptal) return { metin: 'İptal', sinif: '' };
  if (t.odendi) return { metin: 'Ödendi', sinif: 'ui-rozet-basari' };
  if (new Date(t.sonOdemeTarihi) < new Date()) return { metin: 'Vadesi geçti', sinif: 'ui-rozet-tehlike' };
  return { metin: 'Bekliyor', sinif: 'ui-rozet-uyari' };
}

export default function HastaMuayeneler({ muayeneler, taahutnameler, onOdemeYapildi }) {
  const [detayId, setDetayId] = useState(null);
  const [odenecek, setOdenecek] = useState(null);

  const toplamBorc = muayeneler.reduce((t, m) => t + m.borc, 0);
  const borcluSayisi = muayeneler.filter((m) => m.borc > 0).length;

  const odemeAc = (m) => {
    setDetayId(null);
    setOdenecek(m);
  };

  const odendi = (tutar) => {
    setOdenecek(null);
    onOdemeYapildi?.(`${paraFormat(tutar)} tutarındaki ödemeniz alındı. Teşekkür ederiz.`);
  };

  return (
    <div className="hp-muayeneler">
      {toplamBorc > 0 && (
        <div className="hp-borc-banner">
          <div>
            <strong>Ödenmemiş borcunuz var</strong>
            <span>{borcluSayisi} muayene için toplam <b className="ui-sayi">{paraFormat(toplamBorc)}</b></span>
          </div>
        </div>
      )}

      {muayeneler.length === 0 ? (
        <BosDurum ikon="stetoskop" baslik="Muayene kaydınız bulunmuyor" aciklama="Kliniğimizde yapılan muayeneleriniz burada listelenir." />
      ) : (
        <div className="ui-kart">
          <div className="ui-tablo-kapsayici">
            <table className="ui-tablo hp-muayene-tablo">
              <thead>
                <tr>
                  <th>Tarih</th>
                  <th>Poliklinik / Doktor</th>
                  <th className="ui-tablo-sag">Toplam</th>
                  <th className="ui-tablo-sag">Kalan Borç</th>
                  <th>Durum</th>
                  <th className="ui-tablo-sag">İşlem</th>
                </tr>
              </thead>
              <tbody>
                {muayeneler.map((m) => {
                  const d = odemeDurumu(m);
                  return (
                    <tr key={m.muayeneId}>
                      <td className="ui-sayi">{kisaTarihFormat(m.tarih)}</td>
                      <td>
                        <div className="hp-hucre-ana">{m.poliklinik}</div>
                        <div className="hp-hucre-alt">{m.doktor}</div>
                      </td>
                      <td className="ui-tablo-sag ui-sayi">{paraFormat(m.toplamTutar)}</td>
                      <td className={`ui-tablo-sag ui-sayi${m.borc > 0 ? ' hp-borc' : ''}`}>{paraFormat(m.borc)}</td>
                      <td><span className={`ui-rozet ${d.sinif}`}>{d.metin}</span></td>
                      <td className="ui-tablo-sag">
                        <div className="hp-islemler">
                          <button type="button" className="ui-btn ui-btn-kucuk" onClick={() => setDetayId(m.muayeneId)}>Detay</button>
                          {m.borc > 0 && (
                            <button type="button" className="ui-btn ui-btn-kucuk ui-btn-birincil" onClick={() => odemeAc(m)}>Öde</button>
                          )}
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {taahutnameler.length > 0 && (
        <section className="hp-taahut">
          <h3 className="hp-bolum-baslik">Taahhütnamelerim</h3>
          <div className="ui-kart">
            <div className="ui-tablo-kapsayici">
              <table className="ui-tablo">
                <thead>
                  <tr>
                    <th>Muayene</th>
                    <th>Poliklinik</th>
                    <th className="ui-tablo-sag">Tutar</th>
                    <th>Son Ödeme</th>
                    <th>Durum</th>
                  </tr>
                </thead>
                <tbody>
                  {taahutnameler.map((t) => {
                    const d = taahutnameDurumu(t);
                    return (
                      <tr key={t.id}>
                        <td className="ui-sayi">{kisaTarihFormat(t.muayeneTarihi)}</td>
                        <td>{t.polAdi}</td>
                        <td className="ui-tablo-sag ui-sayi">{paraFormat(t.toplamBorc)}</td>
                        <td className="ui-sayi">{kisaTarihFormat(t.sonOdemeTarihi)}</td>
                        <td><span className={`ui-rozet ${d.sinif}`}>{d.metin}</span></td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </div>
        </section>
      )}

      {detayId && <MuayeneDetayModal muayeneId={detayId} onOde={odemeAc} onKapat={() => setDetayId(null)} />}
      {odenecek && <OdemeModal muayene={odenecek} onOdendi={odendi} onKapat={() => setOdenecek(null)} />}
    </div>
  );
}
