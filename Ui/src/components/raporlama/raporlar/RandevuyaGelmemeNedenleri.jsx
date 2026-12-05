import { useMemo, useState } from 'react';
import { raporlamaService } from '../../../services/raporlamaService';
import Ikon from '../../ui/Ikon';
import { IstatistikKart } from '../../ui/Ortak';
import SiralamaGrafik from '../grafik/SiralamaGrafik';
import { DIGER_RENGI, sayiFormat } from '../grafik/grafikYardimci';
import { csvIndir, serileriKatla, useTarihliRapor } from '../raporYardimci';
import TarihAraligiFiltresi, { RaporDurumu } from '../TarihAraligiFiltresi';

const BELIRTILMEMIS = 'Neden belirtilmemiş';

const GORUNUMLER = [
  { id: 'siralama', etiket: 'Sıralama' },
  { id: 'tablo', etiket: 'Tablo' },
];

const yuzde = (pay, toplam) => (toplam ? `%${((pay / toplam) * 100).toFixed(1)}` : '%0');

// Tüm nedenlerin toplam içindeki payı: tek satırlık %100 yığılmış çubuk + lejant.
function PayDagilimi({ nedenler, seriler, toplam }) {
  return (
    <div className="gn-pay">
      <div className="gn-pay-cubuk" role="img" aria-label="Gelmeme nedenlerinin toplam içindeki payları">
        {seriler.map((s) => (
          <span
            key={s.ad}
            className="gn-pay-dilim"
            style={{ flexGrow: s.toplam, background: s.renk }}
            title={`${s.ad}: ${sayiFormat(s.toplam)} randevu (${yuzde(s.toplam, toplam)})`}
          />
        ))}
      </div>
      <ul className="gn-lejant">
        {seriler.map((s) => (
          <li key={s.ad}>
            <span className="grf-lejant-isaret" style={{ background: s.renk }} />
            <span className="gn-lejant-ad" title={s.ad}>
              {s.ad}
              {s.icerik ? ` (${s.icerik} neden)` : ''}
            </span>
            <strong>{yuzde(s.toplam, toplam)}</strong>
          </li>
        ))}
      </ul>
      {nedenler.length > seriler.length && (
        <p className="ts-not">İlk {seriler.length - 1} neden renkli gösterilir; kalanlar “Diğer” altında toplanır.</p>
      )}
    </div>
  );
}

export default function RandevuyaGelmemeNedenleri() {
  const veri = useTarihliRapor(raporlamaService.randevuyaGelmeyenlerRaporu);
  const { baslangic, bitis, kayitlar, yukleniyor, aralikHatasi } = veri;
  const [gorunum, setGorunum] = useState('siralama');

  // API satırları (neden, toplam) → aynı ada sahip satırlar birleştirilir, büyükten küçüğe sıralanır.
  const rapor = useMemo(() => {
    if (aralikHatasi) return null;
    const harita = new Map();
    for (const k of kayitlar) {
      const ad = (k.randevuIptalNedeni ?? k.RandevuIptalNedeni)?.trim() || BELIRTILMEMIS;
      harita.set(ad, (harita.get(ad) ?? 0) + (k.toplam ?? k.Toplam ?? 0));
    }
    const nedenler = [...harita.entries()]
      .map(([ad, toplam]) => ({ ad, toplam }))
      .filter((n) => n.toplam > 0)
      .sort((a, b) => b.toplam - a.toplam || a.ad.localeCompare(b.ad, 'tr'));
    const { seriler, renkHaritasi } = serileriKatla(nedenler);
    const genelToplam = nedenler.reduce((t, n) => t + n.toplam, 0);
    const belirtilmemis = harita.get(BELIRTILMEMIS) ?? 0;
    return { nedenler, seriler, renkHaritasi, genelToplam, belirtilmemis };
  }, [kayitlar, aralikHatasi]);

  const csv = () =>
    csvIndir(`randevuya-gelmeme-nedenleri_${baslangic}_${bitis}.csv`, [
      ['Gelmeme Nedeni', 'Randevu Sayısı', 'Pay'],
      ...rapor.nedenler.map((n) => [n.ad, n.toplam, yuzde(n.toplam, rapor.genelToplam)]),
      ['Toplam', rapor.genelToplam, '%100'],
    ]);

  const veriVar = rapor && rapor.genelToplam > 0;
  const enSik = rapor?.nedenler[0];
  const renk = (ad) => rapor.renkHaritasi.get(ad) ?? DIGER_RENGI;

  return (
    <>
      <TarihAraligiFiltresi rapor={veri} onCsv={csv} csvAktif={veriVar} />
      <RaporDurumu rapor={veri} veriVar={veriVar} bosBaslik="Bu aralıkta iptal edilen / gelinmeyen randevu yok" />

      {veriVar && (
        <div className={`rp-sonuc${yukleniyor ? ' rp-sonuc-yenileniyor' : ''}`}>
          <div className="ui-istatistik-grid rp-ozet">
            <IstatistikKart
              ikon="takvim"
              ton="bilgi"
              deger={sayiFormat(rapor.genelToplam)}
              etiket="Gelinmeyen / iptal randevu"
            />
            <IstatistikKart ikon="liste" deger={sayiFormat(rapor.nedenler.length)} etiket="Farklı neden" />
            <IstatistikKart
              ikon="trend"
              ton="uyari"
              deger={enSik.ad}
              etiket={`En sık neden · ${sayiFormat(enSik.toplam)} randevu (${yuzde(enSik.toplam, rapor.genelToplam)})`}
            />
            <IstatistikKart
              ikon="bilgi"
              ton={rapor.belirtilmemis ? 'tehlike' : 'basari'}
              deger={sayiFormat(rapor.belirtilmemis)}
              etiket={`Nedeni girilmemiş · ${yuzde(rapor.belirtilmemis, rapor.genelToplam)}`}
            />
          </div>

          <section className="ui-kart">
            <div className="ui-kart-baslik">
              <h2>
                <Ikon ad="grafik" /> Nedenlerin toplam içindeki payı
              </h2>
            </div>
            <div className="ui-kart-govde">
              <PayDagilimi nedenler={rapor.nedenler} seriler={rapor.seriler} toplam={rapor.genelToplam} />
            </div>
          </section>

          <section className="ui-kart">
            <div className="ui-kart-baslik rp-grafik-baslik">
              <h2>
                <Ikon ad="liste" /> Nedenlere göre randevu sayısı
              </h2>
              <div className="ui-segment" role="tablist" aria-label="Görünüm">
                {GORUNUMLER.map((g) => (
                  <button
                    type="button"
                    role="tab"
                    aria-selected={gorunum === g.id}
                    key={g.id}
                    className={gorunum === g.id ? 'ui-segment-aktif' : ''}
                    onClick={() => setGorunum(g.id)}
                  >
                    {g.etiket}
                  </button>
                ))}
              </div>
            </div>

            {gorunum === 'siralama' ? (
              <div className="ui-kart-govde">
                <SiralamaGrafik
                  satirlar={rapor.nedenler.map((n) => ({ ad: n.ad, deger: n.toplam }))}
                  renkler={rapor.renkHaritasi}
                  birim="randevu"
                  ariaEtiket="Gelmeme nedenlerine göre randevu sayısı sıralaması"
                />
              </div>
            ) : (
              <div className="ui-tablo-kapsayici">
                <table className="ui-tablo rp-tablo">
                  <thead>
                    <tr>
                      <th>#</th>
                      <th>Gelmeme Nedeni</th>
                      <th className="ui-tablo-sag">Randevu</th>
                      <th className="ui-tablo-sag">Pay</th>
                    </tr>
                  </thead>
                  <tbody>
                    {rapor.nedenler.map((n, i) => (
                      <tr key={n.ad}>
                        <td className="ui-soluk">{i + 1}</td>
                        <td className="rp-tablo-brans">
                          <span className="grf-lejant-isaret" style={{ background: renk(n.ad) }} />
                          <span className={n.ad === BELIRTILMEMIS ? 'ui-soluk' : ''}>{n.ad}</span>
                        </td>
                        <td className="ui-tablo-sag ui-sayi rp-tablo-toplam">{sayiFormat(n.toplam)}</td>
                        <td className="ui-tablo-sag ui-sayi">{yuzde(n.toplam, rapor.genelToplam)}</td>
                      </tr>
                    ))}
                  </tbody>
                  <tfoot>
                    <tr>
                      <td />
                      <td>Toplam</td>
                      <td className="ui-tablo-sag ui-sayi">{sayiFormat(rapor.genelToplam)}</td>
                      <td className="ui-tablo-sag ui-sayi">%100</td>
                    </tr>
                  </tfoot>
                </table>
              </div>
            )}
          </section>
        </div>
      )}
    </>
  );
}
