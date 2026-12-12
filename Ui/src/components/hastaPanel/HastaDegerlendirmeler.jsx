import { useCallback, useEffect, useState } from 'react';
import { hastaPanelService } from '../../services/hastaPanelService';
import { getApiErrorMessage } from '../../utils/apiError';
import Ikon from '../ui/Ikon';
import { BosDurum, IskeletListe, TarihKutu } from '../ui/Ortak';
import DegerlendirmeModal from './DegerlendirmeModal';
import { kisaTarihFormat, tarihFormat } from './hastaPanelYardimci';

const FILTRELER = [
  { deger: 'bekleyen', etiket: 'Değerlendirilecekler' },
  { deger: 'yapilan', etiket: 'Değerlendirdiklerim' },
];

function veriAl(sonuc) {
  return sonuc.status === 'fulfilled' ? sonuc.value.data?.data ?? [] : [];
}

function YildizGosterge({ puan }) {
  return (
    <span className="hp-yildiz-gosterge" aria-label={`${puan} / 5`}>
      {[1, 2, 3, 4, 5].map((d) => (
        <Ikon key={d} ad="yildiz" className={d <= puan ? 'hp-yildiz-dolu' : ''} />
      ))}
    </span>
  );
}

export default function HastaDegerlendirmeler({ onBasari, onHata }) {
  const [bekleyenler, setBekleyenler] = useState([]);
  const [yapilanlar, setYapilanlar] = useState([]);
  const [yukleniyor, setYukleniyor] = useState(true);
  const [filtre, setFiltre] = useState('bekleyen');
  const [modal, setModal] = useState(null);

  const getir = useCallback(async () => {
    const [b, y] = await Promise.allSettled([
      hastaPanelService.degerlendirilecekMuayenelerGetir(),
      hastaPanelService.degerlendirmelerimGetir(),
    ]);
    const hata = [b, y].find((s) => s.status === 'rejected');
    return { bekleyen: veriAl(b), yapilan: veriAl(y), hata };
  }, []);

  const uygula = useCallback(
    ({ bekleyen, yapilan, hata }) => {
      setBekleyenler(bekleyen);
      setYapilanlar(yapilan);
      if (hata) onHata?.(getApiErrorMessage(hata.reason, 'Değerlendirmeler yüklenemedi'));
    },
    [onHata],
  );

  useEffect(() => {
    let iptal = false;
    getir().then((sonuc) => {
      if (iptal) return;
      uygula(sonuc);
      setYukleniyor(false);
    });
    return () => {
      iptal = true;
    };
  }, [getir, uygula]);

  const yenile = async () => uygula(await getir());

  const yeniDegerlendirmeAc = (m) =>
    setModal({
      bilgi: { doktor: m.doktor, poliklinik: m.poladi, tarih: m.muayenetarihi },
      mevcut: null,
      gonder: (dto) => hastaPanelService.muayeneDegerlendir({ ...dto, muayeneId: m.id }),
      basariMetni: `${m.doktor} muayeneniz için değerlendirmeniz alındı. Teşekkür ederiz.`,
    });

  const duzenlemeAc = (d) =>
    setModal({
      bilgi: { doktor: d.doktor, poliklinik: d.polAdi, tarih: d.muayeneTarihi },
      mevcut: d,
      gonder: (dto) => hastaPanelService.muayeneDegerlendirmeGuncelle(d.id, dto),
      basariMetni: 'Değerlendirmeniz güncellendi.',
    });

  const kaydedildi = async () => {
    const metin = modal.basariMetni;
    const yeniKayit = !modal.mevcut;
    setModal(null);
    onBasari?.(metin);
    await yenile();
    if (yeniKayit) setFiltre('yapilan');
  };

  if (yukleniyor) return <IskeletListe satir={3} />;

  const sayilar = { bekleyen: bekleyenler.length, yapilan: yapilanlar.length };

  return (
    <div className="hp-degerlendirmeler">
      <div className="hp-liste-ust">
        <div className="ui-segment" role="tablist">
          {FILTRELER.map((f) => (
            <button
              key={f.deger}
              type="button"
              role="tab"
              aria-selected={filtre === f.deger}
              className={filtre === f.deger ? 'ui-segment-aktif' : ''}
              onClick={() => setFiltre(f.deger)}
            >
              {f.etiket}
              <span className="ui-sayac">{sayilar[f.deger]}</span>
            </button>
          ))}
        </div>
      </div>

      <p className="hp-degerlendirme-aciklama">
        <Ikon ad="bilgi" />
        <span>
          {filtre === 'bekleyen'
            ? 'Son 4 gün içinde gerçekleşen ve henüz değerlendirmediğiniz muayeneleriniz listelenir.'
            : 'Değerlendirmenizi muayene tarihinden itibaren 4 gün içinde güncelleyebilirsiniz.'}
        </span>
      </p>

      {filtre === 'bekleyen' &&
        (bekleyenler.length === 0 ? (
          <BosDurum
            ikon="yildiz"
            baslik="Değerlendirilecek muayeneniz yok"
            aciklama="Muayeneniz tamamlandıktan sonra deneyiminizi burada puanlayabilirsiniz."
          />
        ) : (
          <ul className="hp-randevu-liste">
            {bekleyenler.map((m) => (
              <li key={m.id} className="ui-kart hp-randevu">
                <TarihKutu tarih={m.muayenetarihi} pasif />
                <div className="hp-randevu-bilgi">
                  <div className="hp-randevu-doktor">{m.doktor}</div>
                  <div className="hp-randevu-alt">{m.poladi}</div>
                  <div className="hp-randevu-alt">{tarihFormat(m.muayenetarihi)}</div>
                </div>
                <button
                  type="button"
                  className="ui-btn ui-btn-birincil ui-btn-kucuk hp-degerlendir-btn"
                  onClick={() => yeniDegerlendirmeAc(m)}
                >
                  <Ikon ad="yildiz" />
                  Değerlendir
                </button>
              </li>
            ))}
          </ul>
        ))}

      {filtre === 'yapilan' &&
        (yapilanlar.length === 0 ? (
          <BosDurum ikon="yildiz" baslik="Henüz değerlendirme yapmadınız" />
        ) : (
          <ul className="hp-randevu-liste">
            {yapilanlar.map((d) => (
              <li key={d.id} className="ui-kart hp-randevu">
                <TarihKutu tarih={d.muayeneTarihi} pasif />
                <div className="hp-randevu-bilgi">
                  <div className="hp-randevu-satir">
                    <YildizGosterge puan={d.puan} />
                    {d.anonim && <span className="ui-rozet">Anonim</span>}
                  </div>
                  <div className="hp-randevu-doktor">{d.doktor}</div>
                  <div className="hp-randevu-alt">{d.polAdi}</div>
                  <div className="hp-randevu-alt">{tarihFormat(d.muayeneTarihi)}</div>
                  {d.yorum && <p className="hp-degerlendirme-yorum">“{d.yorum}”</p>}
                  {d.guncellemeTarihi && (
                    <div className="hp-randevu-alt">Son güncelleme: {kisaTarihFormat(d.guncellemeTarihi)}</div>
                  )}
                </div>
                {d.guncellenebilir ? (
                  <button type="button" className="ui-btn ui-btn-kucuk hp-degerlendir-btn" onClick={() => duzenlemeAc(d)}>
                    Düzenle
                  </button>
                ) : (
                  <span className="ui-rozet hp-degerlendir-btn">Düzenleme süresi doldu</span>
                )}
              </li>
            ))}
          </ul>
        ))}

      {modal && (
        <DegerlendirmeModal
          bilgi={modal.bilgi}
          mevcut={modal.mevcut}
          onGonder={modal.gonder}
          onKaydedildi={kaydedildi}
          onKapat={() => setModal(null)}
        />
      )}
    </div>
  );
}
