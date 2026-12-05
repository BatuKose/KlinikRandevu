import { useEffect, useMemo, useState } from 'react';
import { hastaPanelService } from '../../services/hastaPanelService';
import { getApiErrorMessage } from '../../utils/apiError';
import Bildirim from '../bildirim/Bildirim';
import SlotSecici from '../randevu/SlotSecici';
import Ikon from '../ui/Ikon';
import { BosDurum, IskeletListe } from '../ui/Ortak';
import { gunKisaAd, saatFormat, tarihFormat } from './hastaPanelYardimci';

const slotGetir = (doktorNo, polNo, tarih) => hastaPanelService.musaitSlotlariGetir(doktorNo, polNo, tarih);

export default function HastaRandevuAl({ onRandevuAlindi }) {
  const [secenekler, setSecenekler] = useState([]);
  const [yukleniyor, setYukleniyor] = useState(true);
  const [hata, setHata] = useState('');
  const [bransKod, setBransKod] = useState('');
  const [secim, setSecim] = useState(null);
  const [slot, setSlot] = useState(null);
  const [bekleme, setBekleme] = useState(false);
  const [notlar, setNotlar] = useState('');
  const [gonderiliyor, setGonderiliyor] = useState(false);

  useEffect(() => {
    let iptal = false;
    hastaPanelService
      .randevuSecenekleriGetir()
      .then((res) => {
        if (!iptal) setSecenekler(res.data?.data || []);
      })
      .catch((err) => {
        if (!iptal) setHata(getApiErrorMessage(err, 'Randevu seçenekleri yüklenemedi'));
      })
      .finally(() => {
        if (!iptal) setYukleniyor(false);
      });
    return () => {
      iptal = true;
    };
  }, []);

  const branslar = useMemo(() => {
    const harita = new Map();
    secenekler.forEach((s) => {
      if (!harita.has(s.bransKod)) harita.set(s.bransKod, { kod: s.bransKod, ad: s.bransAd, adet: 0 });
      harita.get(s.bransKod).adet += 1;
    });
    return [...harita.values()];
  }, [secenekler]);

  const doktorlar = useMemo(
    () => secenekler.filter((s) => String(s.bransKod) === String(bransKod)),
    [secenekler, bransKod]
  );

  const bransSec = (kod) => {
    setBransKod(kod);
    setSecim(null);
    setSlot(null);
  };

  const doktorSec = (s) => {
    setSecim(s);
    setSlot(null);
  };

  const temizle = () => {
    setSecim(null);
    setSlot(null);
    setBekleme(false);
    setNotlar('');
  };

  const randevuAl = async () => {
    if (!secim || !slot) return;
    setGonderiliyor(true);
    setHata('');
    try {
      await hastaPanelService.randevuAl({
        doktorNo: secim.doktorNo,
        polNo: secim.polNo,
        randevuTarihi: slot.baslangic,
        sureDakika: slot.sureDk,
        notlar: notlar.trim() || null,
        randevuBekleme: bekleme && slot.dolu,
      });
      temizle();
      onRandevuAlindi?.(`${tarihFormat(slot.baslangic)} saat ${saatFormat(slot.baslangic)} için randevunuz oluşturuldu.`);
    } catch (err) {
      const mesaj = getApiErrorMessage(err, 'Randevu alınamadı');
      if (slot.dolu && bekleme && /bekleme listesine alındınız/i.test(mesaj)) {
        temizle();
        onRandevuAlindi?.('Bekleme listesine alındınız. Yer açılırsa size e-posta/SMS ile bilgi verilecek.');
      } else {
        setHata(mesaj);
      }
    } finally {
      setGonderiliyor(false);
    }
  };

  if (yukleniyor) return <IskeletListe satir={4} />;

  if (secenekler.length === 0) {
    return (
      <>
        <Bildirim mesaj={hata} onKapat={() => setHata('')} />
        <BosDurum
          ikon="takvim"
          baslik="Şu an randevu verilebilecek doktor bulunmuyor"
          aciklama="Lütfen daha sonra tekrar deneyiniz ya da kliniği arayınız."
        />
      </>
    );
  }

  return (
    <div className="hp-randevu-al">
      <section className="hp-adim">
        <h3 className="hp-adim-baslik"><span className="hp-adim-no">1</span> Branş seçin</h3>
        <div className="hp-brans-grid">
          {branslar.map((b) => (
            <button
              key={b.kod}
              type="button"
              className={`hp-secim-kart${String(bransKod) === String(b.kod) ? ' hp-secim-kart-aktif' : ''}`}
              onClick={() => bransSec(b.kod)}
            >
              <Ikon ad="stetoskop" />
              <span className="hp-secim-ad">{b.ad}</span>
              <span className="hp-secim-alt">{b.adet} doktor</span>
            </button>
          ))}
        </div>
      </section>

      {bransKod !== '' && (
        <section className="hp-adim">
          <h3 className="hp-adim-baslik"><span className="hp-adim-no">2</span> Doktor seçin</h3>
          <div className="hp-doktor-grid">
            {doktorlar.map((d) => {
              const aktif = secim?.doktorNo === d.doktorNo && secim?.polNo === d.polNo;
              return (
                <button
                  key={`${d.polNo}-${d.doktorNo}`}
                  type="button"
                  className={`hp-secim-kart hp-doktor-kart${aktif ? ' hp-secim-kart-aktif' : ''}`}
                  onClick={() => doktorSec(d)}
                >
                  <span className="hp-secim-ad">{d.doktorAd}</span>
                  <span className="hp-secim-alt">{d.polAdi}</span>
                  <span className="hp-gunler">
                    {d.calismaGunleri.map((g) => (
                      <span key={g} className="hp-gun">{gunKisaAd(g)}</span>
                    ))}
                  </span>
                </button>
              );
            })}
          </div>
        </section>
      )}

      {secim && (
        <section className="hp-adim">
          <h3 className="hp-adim-baslik"><span className="hp-adim-no">3</span> Gün ve saat seçin</h3>
          <div className="ui-kart hp-slot-kart">
            <SlotSecici
              doktorNo={secim.doktorNo}
              polNo={secim.polNo}
              secili={slot}
              onSec={setSlot}
              beklemeIzinli={bekleme}
              slotGetir={slotGetir}
              planYokMesaji="Doktorun bu gün için çalışma saati bulunmuyor. Lütfen doktorun çalıştığı günlerden birini seçiniz."
            />
            <label className="hp-checkbox">
              <input type="checkbox" checked={bekleme} onChange={(e) => setBekleme(e.target.checked)} />
              <span>Dolu saatler için bekleme listesine girmek istiyorum</span>
            </label>
          </div>
        </section>
      )}

      {secim && slot && (
        <section className="hp-adim">
          <h3 className="hp-adim-baslik"><span className="hp-adim-no">4</span> Onaylayın</h3>
          <div className="ui-kart hp-ozet-kart">
            <dl className="hp-ozet">
              <div><dt>Doktor</dt><dd>{secim.doktorAd}</dd></div>
              <div><dt>Poliklinik</dt><dd>{secim.polAdi}</dd></div>
              <div><dt>Tarih</dt><dd>{tarihFormat(slot.baslangic)}</dd></div>
              <div><dt>Saat</dt><dd className="ui-sayi">{saatFormat(slot.baslangic)} ({slot.sureDk} dk)</dd></div>
            </dl>
            {slot.dolu && (
              <p className="hp-uyari-metin">
                Seçtiğiniz saat dolu. Onayladığınızda bekleme listesine alınırsınız; yer açılırsa size bilgi verilir.
              </p>
            )}
            <label className="ui-alan">
              <span>Not (isteğe bağlı)</span>
              <textarea
                className="ui-input"
                rows={2}
                maxLength={500}
                value={notlar}
                onChange={(e) => setNotlar(e.target.value)}
                placeholder="Doktorunuza iletmek istediğiniz bir not varsa yazınız"
              />
            </label>
            <div className="hp-ozet-aksiyon">
              <button type="button" className="ui-btn" onClick={temizle} disabled={gonderiliyor}>Vazgeç</button>
              <button type="button" className="ui-btn ui-btn-birincil" onClick={randevuAl} disabled={gonderiliyor}>
                {gonderiliyor ? 'Gönderiliyor...' : slot.dolu ? 'Bekleme Listesine Gir' : 'Randevuyu Onayla'}
              </button>
            </div>
          </div>
        </section>
      )}

      <Bildirim mesaj={hata} onKapat={() => setHata('')} />
    </div>
  );
}
