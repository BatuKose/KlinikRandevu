import { useCallback, useEffect, useMemo, useState } from 'react';
import { getApiErrorMessage } from '../../utils/apiError';
import Ikon from '../ui/Ikon';
import { Avatar, BosDurum, IskeletListe } from '../ui/Ortak';
import './DoktorPuanlari.css';

const SIRALAMALAR = [
  { deger: 'yeni', etiket: 'En yeni' },
  { deger: 'yuksek', etiket: 'En yüksek puan' },
  { deger: 'dusuk', etiket: 'En düşük puan' },
];

const puanFormat = (puan) => Number(puan || 0).toLocaleString('tr-TR', { minimumFractionDigits: 1, maximumFractionDigits: 1 });

const tarihFormat = (tarih) =>
  tarih ? new Date(tarih).toLocaleDateString('tr-TR', { day: '2-digit', month: 'long', year: 'numeric' }) : '';

function veriAl(res) {
  return (res?.data?.data ?? []).filter(Boolean);
}

function adParcala(tamAd = '') {
  const parcalar = tamAd.replace(/^(op\.\s*)?(doç\.\s*)?(prof\.\s*)?(uzm\.\s*)?dr\.?\s*/i, '').trim().split(/\s+/);
  return { ad: parcalar[0] ?? '', soyad: parcalar.length > 1 ? parcalar[parcalar.length - 1] : '' };
}

function YildizPuan({ puan, boyut }) {
  const yuzde = Math.max(0, Math.min(100, (Number(puan) / 5) * 100));
  const yildizlar = [1, 2, 3, 4, 5].map((d) => <Ikon key={d} ad="yildiz" />);
  return (
    <span className={`dp-yildiz${boyut ? ` dp-yildiz-${boyut}` : ''}`} role="img" aria-label={`5 üzerinden ${puanFormat(puan)}`}>
      <span className="dp-yildiz-bos">{yildizlar}</span>
      <span className="dp-yildiz-dolu" style={{ width: `${yuzde}%` }}>
        {yildizlar}
      </span>
    </span>
  );
}

function DoktorListesi({ doktorlar, onSec }) {
  const [arama, setArama] = useState('');

  const filtreli = useMemo(() => {
    const metin = arama.trim().toLocaleLowerCase('tr-TR');
    const sirali = [...doktorlar]
      .sort(
        (a, b) =>
          b.ortalamaPuan - a.ortalamaPuan ||
          b.degerlendirmeSayisi - a.degerlendirmeSayisi ||
          a.doktor.localeCompare(b.doktor, 'tr'),
      )
      .map((d, i) => ({ ...d, sira: i + 1 }));
    return metin ? sirali.filter((d) => d.doktor.toLocaleLowerCase('tr-TR').includes(metin)) : sirali;
  }, [doktorlar, arama]);

  return (
    <div className="dp-liste-kapsayici">
      <div className="dp-liste-ust">
        <label className="dp-arama">
          <Ikon ad="ara" />
          <input
            type="search"
            className="ui-input"
            placeholder="Doktor ara"
            value={arama}
            onChange={(e) => setArama(e.target.value)}
          />
        </label>
        <span className="dp-liste-bilgi">{doktorlar.length} doktor · puana göre sıralı</span>
      </div>

      {filtreli.length === 0 ? (
        <BosDurum ikon="ara" baslik="Eşleşen doktor yok" kompakt />
      ) : (
        <ul className="dp-liste">
          {filtreli.map((d) => {
            const { ad, soyad } = adParcala(d.doktor);
            return (
              <li key={d.doktorno}>
                <button type="button" className="ui-kart dp-doktor" onClick={() => onSec(d)}>
                  <span className={`dp-sira${d.sira <= 3 ? ` dp-sira-${d.sira}` : ''}`}>{d.sira}</span>
                  <Avatar ad={ad} soyad={soyad} />
                  <span className="dp-doktor-bilgi">
                    <strong>{d.doktor}</strong>
                    <span className="dp-doktor-puan">
                      <b>{puanFormat(d.ortalamaPuan)}</b>
                      <YildizPuan puan={d.ortalamaPuan} />
                      <span className="dp-soluk">({d.degerlendirmeSayisi} değerlendirme)</span>
                    </span>
                  </span>
                  <span className="dp-ok">
                    <Ikon ad="sagOk" />
                  </span>
                </button>
              </li>
            );
          })}
        </ul>
      )}
    </div>
  );
}

function DoktorDetay({ doktor, detayGetir, onGeri, onHata }) {
  const [yorumlar, setYorumlar] = useState([]);
  const [yukleniyor, setYukleniyor] = useState(true);
  const [siralama, setSiralama] = useState('yeni');
  const [yildizFiltre, setYildizFiltre] = useState(0);
  const [sadeceYorumlu, setSadeceYorumlu] = useState(false);

  useEffect(() => {
    let iptal = false;
    detayGetir(doktor.doktorno)
      .then((res) => {
        if (!iptal) setYorumlar(veriAl(res));
      })
      .catch((err) => {
        if (!iptal) onHata?.(getApiErrorMessage(err, 'Doktor değerlendirmeleri yüklenemedi'));
      })
      .finally(() => {
        if (!iptal) setYukleniyor(false);
      });
    return () => {
      iptal = true;
    };
  }, [doktor.doktorno, detayGetir, onHata]);

  const ozet = useMemo(() => {
    const dagilim = [0, 0, 0, 0, 0, 0];
    for (const y of yorumlar) dagilim[y.puan] = (dagilim[y.puan] ?? 0) + 1;
    const toplam = yorumlar.length;
    const ortalama = toplam ? yorumlar.reduce((t, y) => t + y.puan, 0) / toplam : doktor.ortalamaPuan;
    const yorumlu = yorumlar.filter((y) => y.yorum?.trim()).length;
    return { dagilim, toplam: toplam || doktor.degerlendirmeSayisi, ortalama, yorumlu };
  }, [yorumlar, doktor]);

  const gorunen = useMemo(() => {
    const liste = yorumlar.filter(
      (y) => (!yildizFiltre || y.puan === yildizFiltre) && (!sadeceYorumlu || y.yorum?.trim()),
    );
    const tarih = (y) => new Date(y.degerlendirmetarihi).getTime();
    return [...liste].sort((a, b) => {
      if (siralama === 'yuksek') return b.puan - a.puan || tarih(b) - tarih(a);
      if (siralama === 'dusuk') return a.puan - b.puan || tarih(b) - tarih(a);
      return tarih(b) - tarih(a);
    });
  }, [yorumlar, yildizFiltre, sadeceYorumlu, siralama]);

  const { ad, soyad } = adParcala(doktor.doktor);
  const enYuksekSayi = Math.max(1, ...ozet.dagilim);

  return (
    <div className="dp-detay">
      <button type="button" className="ui-btn ui-btn-kucuk dp-geri" onClick={onGeri}>
        <Ikon ad="solOk" />
        Tüm doktorlar
      </button>

      <section className="ui-kart dp-ozet">
        <div className="dp-ozet-kimlik">
          <Avatar ad={ad} soyad={soyad} boyut="buyuk" />
          <div>
            <h2>{doktor.doktor}</h2>
            <span className="dp-soluk">
              {ozet.toplam} değerlendirme · {ozet.yorumlu} yorum
            </span>
          </div>
        </div>

        <div className="dp-ozet-govde">
          <div className="dp-ozet-puan">
            <span className="dp-ozet-sayi">{puanFormat(ozet.ortalama)}</span>
            <YildizPuan puan={ozet.ortalama} boyut="buyuk" />
            <span className="dp-soluk">{ozet.toplam} değerlendirme</span>
          </div>

          <div className="dp-dagilim" aria-label="Puan dağılımı">
            {[5, 4, 3, 2, 1].map((p) => (
              <button
                key={p}
                type="button"
                className={`dp-dagilim-satir${yildizFiltre === p ? ' dp-dagilim-aktif' : ''}`}
                onClick={() => setYildizFiltre(yildizFiltre === p ? 0 : p)}
                disabled={!ozet.dagilim[p]}
                title={`${p} yıldızlı değerlendirmeleri ${yildizFiltre === p ? 'göstermeyi bırak' : 'göster'}`}
              >
                <span className="dp-dagilim-etiket">{p}</span>
                <span className="dp-dagilim-cubuk">
                  <span style={{ width: `${(ozet.dagilim[p] / enYuksekSayi) * 100}%` }} />
                </span>
                <span className="dp-dagilim-sayi">{ozet.dagilim[p]}</span>
              </button>
            ))}
          </div>
        </div>
      </section>

      <section className="dp-yorumlar">
        <div className="dp-yorum-ust">
          <h3>Değerlendirmeler</h3>
          <div className="dp-yorum-filtreler">
            {yildizFiltre > 0 && (
              <button type="button" className="ui-rozet ui-rozet-bilgi dp-filtre-rozet" onClick={() => setYildizFiltre(0)}>
                {yildizFiltre} yıldız ✕
              </button>
            )}
            <label className="dp-checkbox">
              <input type="checkbox" checked={sadeceYorumlu} onChange={(e) => setSadeceYorumlu(e.target.checked)} />
              Yalnızca yorumlu
            </label>
            <select className="ui-input dp-siralama" value={siralama} onChange={(e) => setSiralama(e.target.value)}>
              {SIRALAMALAR.map((s) => (
                <option key={s.deger} value={s.deger}>
                  {s.etiket}
                </option>
              ))}
            </select>
          </div>
        </div>

        {yukleniyor ? (
          <IskeletListe satir={3} />
        ) : gorunen.length === 0 ? (
          <BosDurum
            ikon="yildiz"
            baslik={yorumlar.length ? 'Bu filtreye uyan değerlendirme yok' : 'Henüz değerlendirme yok'}
            kompakt
          />
        ) : (
          <ul className="dp-yorum-liste">
            {gorunen.map((y, i) => {
              const anonim = !y.hasta || y.hasta === 'Anonim Hasta';
              const hasta = adParcala(y.hasta ?? '');
              return (
                <li key={`${y.degerlendirmetarihi}-${i}`} className="ui-kart dp-yorum">
                  <div className="dp-yorum-baslik">
                    {anonim ? (
                      <span className="dp-anonim-avatar" aria-hidden="true">
                        <Ikon ad="kullanici" />
                      </span>
                    ) : (
                      <Avatar ad={hasta.ad} soyad={hasta.soyad} boyut="kucuk" />
                    )}
                    <div>
                      <strong className={anonim ? 'dp-soluk' : ''}>{y.hasta || 'Anonim Hasta'}</strong>
                      <div className="dp-yorum-meta">
                        <YildizPuan puan={y.puan} />
                        <span className="dp-soluk">{tarihFormat(y.degerlendirmetarihi)}</span>
                      </div>
                    </div>
                  </div>
                  {y.yorum?.trim() ? (
                    <p className="dp-yorum-metin">{y.yorum}</p>
                  ) : (
                    <p className="dp-yorum-metin dp-soluk">Yorum yazılmamış, yalnızca puan verilmiş.</p>
                  )}
                </li>
              );
            })}
          </ul>
        )}
      </section>
    </div>
  );
}

export default function DoktorPuanlari({ listeGetir, detayGetir, onHata }) {
  const [doktorlar, setDoktorlar] = useState([]);
  const [yukleniyor, setYukleniyor] = useState(true);
  const [secili, setSecili] = useState(null);

  const hataBildir = useCallback((metin) => onHata?.(metin), [onHata]);

  useEffect(() => {
    let iptal = false;
    listeGetir()
      .then((res) => {
        if (!iptal) setDoktorlar(veriAl(res));
      })
      .catch((err) => {
        if (!iptal) hataBildir(getApiErrorMessage(err, 'Doktor puanları yüklenemedi'));
      })
      .finally(() => {
        if (!iptal) setYukleniyor(false);
      });
    return () => {
      iptal = true;
    };
  }, [listeGetir, hataBildir]);

  if (yukleniyor) return <IskeletListe satir={4} />;

  if (secili) {
    return <DoktorDetay doktor={secili} detayGetir={detayGetir} onGeri={() => setSecili(null)} onHata={hataBildir} />;
  }

  if (doktorlar.length === 0) {
    return (
      <BosDurum
        ikon="yildiz"
        baslik="Henüz değerlendirilmiş doktor yok"
        aciklama="Hastalar muayenelerini değerlendirdikçe doktor puanları burada listelenir."
      />
    );
  }

  return <DoktorListesi doktorlar={doktorlar} onSec={setSecili} />;
}
