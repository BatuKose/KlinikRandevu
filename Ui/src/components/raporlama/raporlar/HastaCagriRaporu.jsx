import { useMemo } from 'react';
import { hastaCagriService } from '../../../services/hastaCagriService';
import Ikon from '../../ui/Ikon';
import { IstatistikKart } from '../../ui/Ortak';
import SiralamaGrafik from '../grafik/SiralamaGrafik';
import { sayiFormat } from '../grafik/grafikYardimci';
import { csvIndir, useTarihliRapor } from '../raporYardimci';
import TarihAraligiFiltresi, { RaporDurumu } from '../TarihAraligiFiltresi';

const yuzde = (pay, toplam) => (toplam ? `%${((pay / toplam) * 100).toFixed(1)}` : '%0');

export default function HastaCagriRaporu() {
  const veri = useTarihliRapor(hastaCagriService.rapor);
  const { baslangic, bitis, kayitlar, yukleniyor, aralikHatasi } = veri;

  const rapor = useMemo(() => {
    if (aralikHatasi) return null;
    const satirlar = kayitlar
      .map((k) => ({
        polNo: k.polNo,
        ad: k.poliklinikAd || `Poliklinik ${k.polNo}`,
        cagri: k.cagriSayisi ?? 0,
        hasta: k.hastaSayisi ?? 0,
        tekrar: k.tekrarCagriSayisi ?? 0,
        gelmedi: k.gelmediSayisi ?? 0,
      }))
      .sort((a, b) => b.cagri - a.cagri || a.ad.localeCompare(b.ad, 'tr'));
    const toplam = satirlar.reduce(
      (t, s) => ({
        cagri: t.cagri + s.cagri,
        hasta: t.hasta + s.hasta,
        tekrar: t.tekrar + s.tekrar,
        gelmedi: t.gelmedi + s.gelmedi,
      }),
      { cagri: 0, hasta: 0, tekrar: 0, gelmedi: 0 }
    );
    return { satirlar, toplam };
  }, [kayitlar, aralikHatasi]);

  const csv = () =>
    csvIndir(`hasta-cagri-raporu_${baslangic}_${bitis}.csv`, [
      ['Poliklinik', 'Çağrı', 'Çağrılan Hasta', 'Tekrar Çağrı', 'Gelmedi', 'Gelmeme Oranı'],
      ...rapor.satirlar.map((s) => [s.ad, s.cagri, s.hasta, s.tekrar, s.gelmedi, yuzde(s.gelmedi, s.hasta)]),
      ['Toplam', rapor.toplam.cagri, rapor.toplam.hasta, rapor.toplam.tekrar, rapor.toplam.gelmedi, yuzde(rapor.toplam.gelmedi, rapor.toplam.hasta)],
    ]);

  const veriVar = rapor && rapor.toplam.cagri > 0;

  return (
    <>
      <TarihAraligiFiltresi rapor={veri} onCsv={csv} csvAktif={veriVar} />
      <RaporDurumu rapor={veri} veriVar={veriVar} bosBaslik="Bu aralıkta hasta çağrısı yapılmamış" />

      {veriVar && (
        <div className={`rp-sonuc${yukleniyor ? ' rp-sonuc-yenileniyor' : ''}`}>
          <div className="ui-istatistik-grid rp-ozet">
            <IstatistikKart ikon="gonder" ton="bilgi" deger={sayiFormat(rapor.toplam.cagri)} etiket="Toplam çağrı" />
            <IstatistikKart ikon="kullanicilar" deger={sayiFormat(rapor.toplam.hasta)} etiket="Çağrılan hasta" />
            <IstatistikKart
              ikon="yenile"
              ton="uyari"
              deger={sayiFormat(rapor.toplam.tekrar)}
              etiket={`Tekrar çağrı · ${yuzde(rapor.toplam.tekrar, rapor.toplam.cagri)}`}
            />
            <IstatistikKart
              ikon="takvimX"
              ton="tehlike"
              deger={sayiFormat(rapor.toplam.gelmedi)}
              etiket={`Çağrıya gelmeyen · ${yuzde(rapor.toplam.gelmedi, rapor.toplam.hasta)}`}
            />
          </div>

          <section className="ui-kart">
            <div className="ui-kart-baslik">
              <h2>
                <Ikon ad="liste" /> Polikliniklere göre çağrı sayısı
              </h2>
            </div>
            <div className="ui-kart-govde">
              <SiralamaGrafik
                satirlar={rapor.satirlar.map((s) => ({ ad: s.ad, deger: s.cagri }))}
                birim="çağrı"
                ariaEtiket="Polikliniklere göre hasta çağrı sayısı sıralaması"
              />
            </div>
          </section>

          <section className="ui-kart">
            <div className="ui-kart-baslik">
              <h2>
                <Ikon ad="grafik" /> Poliklinik detayları
              </h2>
            </div>
            <div className="ui-tablo-kapsayici">
              <table className="ui-tablo rp-tablo">
                <thead>
                  <tr>
                    <th>Poliklinik</th>
                    <th className="ui-tablo-sag">Çağrı</th>
                    <th className="ui-tablo-sag">Çağrılan Hasta</th>
                    <th className="ui-tablo-sag">Tekrar Çağrı</th>
                    <th className="ui-tablo-sag">Gelmedi</th>
                    <th className="ui-tablo-sag">Gelmeme Oranı</th>
                  </tr>
                </thead>
                <tbody>
                  {rapor.satirlar.map((s) => (
                    <tr key={s.polNo}>
                      <td>{s.ad}</td>
                      <td className="ui-tablo-sag ui-sayi rp-tablo-toplam">{sayiFormat(s.cagri)}</td>
                      <td className="ui-tablo-sag ui-sayi">{sayiFormat(s.hasta)}</td>
                      <td className="ui-tablo-sag ui-sayi">{sayiFormat(s.tekrar)}</td>
                      <td className="ui-tablo-sag ui-sayi">{sayiFormat(s.gelmedi)}</td>
                      <td className="ui-tablo-sag ui-sayi">{yuzde(s.gelmedi, s.hasta)}</td>
                    </tr>
                  ))}
                </tbody>
                <tfoot>
                  <tr>
                    <td>Toplam</td>
                    <td className="ui-tablo-sag ui-sayi">{sayiFormat(rapor.toplam.cagri)}</td>
                    <td className="ui-tablo-sag ui-sayi">{sayiFormat(rapor.toplam.hasta)}</td>
                    <td className="ui-tablo-sag ui-sayi">{sayiFormat(rapor.toplam.tekrar)}</td>
                    <td className="ui-tablo-sag ui-sayi">{sayiFormat(rapor.toplam.gelmedi)}</td>
                    <td className="ui-tablo-sag ui-sayi">{yuzde(rapor.toplam.gelmedi, rapor.toplam.hasta)}</td>
                  </tr>
                </tfoot>
              </table>
            </div>
          </section>
        </div>
      )}
    </>
  );
}
