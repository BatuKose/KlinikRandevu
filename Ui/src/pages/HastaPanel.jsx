import { useCallback, useEffect, useMemo, useState } from 'react';
import { useAuth } from '../context/AuthContext';
import { hastaPanelService } from '../services/hastaPanelService';
import { getApiErrorMessage } from '../utils/apiError';
import Bildirim from '../components/bildirim/Bildirim';
import TemaButonu from '../components/ui/TemaButonu';
import Ikon from '../components/ui/Ikon';
import { Avatar, BosDurum, IskeletListe, IstatistikKart } from '../components/ui/Ortak';
import HastaRandevuAl from '../components/hastaPanel/HastaRandevuAl';
import HastaRandevularim from '../components/hastaPanel/HastaRandevularim';
import HastaMuayeneler from '../components/hastaPanel/HastaMuayeneler';
import KlinikKaydiFormu from '../components/hastaPanel/KlinikKaydiFormu';
import HastaDegerlendirmeler from '../components/hastaPanel/HastaDegerlendirmeler';
import HastaAiAsistan from '../components/hastaPanel/HastaAiAsistan';
import DoktorPuanlari from '../components/doktorPuanlari/DoktorPuanlari';
import { paraFormat, saatFormat, tarihFormat, yaklasanMi } from '../components/hastaPanel/hastaPanelYardimci';
import hastaPanelResmi from '../assets/hasta-panel-klinik.jpg';
import './HastaPanel.css';

const SEKMELER = [
  { deger: 'randevular', etiket: 'Randevularım', ikon: 'takvim' },
  { deger: 'randevuAl', etiket: 'Randevu Al', ikon: 'takvimArti' },
  { deger: 'muayeneler', etiket: 'Muayene ve Ödemeler', ikon: 'dosya' },
  { deger: 'degerlendirme', etiket: 'Muayene Değerlendirme', ikon: 'yildiz' },
  { deger: 'doktorPuanlari', etiket: 'Doktor Puanları', ikon: 'stetoskop' },
  { deger: 'asistan', etiket: 'Sağlık Asistanı', ikon: 'asistan' },
];

function veriAl(sonuc) {
  return sonuc.status === 'fulfilled' ? sonuc.value.data?.data ?? [] : [];
}

export default function HastaPanel() {
  const { logout } = useAuth();
  const [profil, setProfil] = useState(null);
  const [randevular, setRandevular] = useState([]);
  const [muayeneler, setMuayeneler] = useState([]);
  const [taahutnameler, setTaahutnameler] = useState([]);
  const [yukleniyor, setYukleniyor] = useState(true);
  const [sekme, setSekme] = useState('randevular');
  const [mesaj, setMesaj] = useState({ tip: '', metin: '' });
  const [asistanMesajlari, setAsistanMesajlari] = useState([]);

  const verileriYukle = useCallback(async (klinikKaydiVar) => {
    if (!klinikKaydiVar) return;
    const [r, m, t] = await Promise.allSettled([
      hastaPanelService.randevularimGetir(),
      hastaPanelService.muayenelerimGetir(),
      hastaPanelService.taahutnamelerimGetir(),
    ]);
    setRandevular(veriAl(r));
    setMuayeneler(veriAl(m));
    setTaahutnameler(veriAl(t));
    const hata = [r, m, t].find((s) => s.status === 'rejected');
    if (hata) setMesaj({ tip: 'hata', metin: getApiErrorMessage(hata.reason, 'Bazı bilgiler yüklenemedi') });
  }, []);

  useEffect(() => {
    let iptal = false;
    (async () => {
      try {
        const res = await hastaPanelService.profilGetir();
        const p = res.data?.data;
        if (iptal) return;
        setProfil(p);
        await verileriYukle(p?.klinikKaydiVar);
      } catch (err) {
        if (!iptal) setMesaj({ tip: 'hata', metin: getApiErrorMessage(err, 'Bilgileriniz yüklenemedi') });
      } finally {
        if (!iptal) setYukleniyor(false);
      }
    })();
    return () => {
      iptal = true;
    };
  }, [verileriYukle]);

  const basariliIslem = (metin, hedefSekme) => {
    setMesaj({ tip: 'basari', metin });
    if (hedefSekme) setSekme(hedefSekme);
    verileriYukle(profil?.klinikKaydiVar);
  };

  const degerlendirmeHatasi = useCallback((metin) => setMesaj({ tip: 'hata', metin }), []);
  const degerlendirmeBasarili = useCallback((metin) => setMesaj({ tip: 'basari', metin }), []);

  const klinikKaydiAcildi = async (yeniProfil) => {
    const guncelProfil = yeniProfil ?? { ...profil, klinikKaydiVar: true };
    setProfil(guncelProfil);
    setSekme('randevuAl');
    setMesaj({ tip: 'basari', metin: 'Hasta kaydınız oluşturuldu. Şimdi randevu alabilirsiniz.' });
    await verileriYukle(guncelProfil.klinikKaydiVar);
  };

  const ozet = useMemo(() => {
    const yaklasan = randevular.filter(yaklasanMi).sort((a, b) => new Date(a.randevuTarihi) - new Date(b.randevuTarihi));
    return {
      yaklasanSayisi: yaklasan.length,
      siradaki: yaklasan[0],
      toplamBorc: muayeneler.reduce((t, m) => t + m.borc, 0),
    };
  }, [randevular, muayeneler]);

  return (
    <div className="hp-sayfa" style={{ '--hp-resim': `url(${hastaPanelResmi})` }}>
      <header className="hp-ust">
        <div className="hp-ust-ic">
          <div className="hp-marka">
            <div className="hp-marka-ikon">
              <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <path d="M22 12h-4l-3 9L9 3l-3 9H2" />
              </svg>
            </div>
            <div>
              <div className="hp-marka-ad">Klinik Randevu</div>
              <div className="hp-marka-alt">Hasta Paneli</div>
            </div>
          </div>
          <div className="hp-ust-sag">
            {profil && (
              <div className="hp-kullanici">
                <Avatar ad={profil.ad} soyad={profil.soyad} boyut="kucuk" />
                <span>{profil.ad} {profil.soyad}</span>
              </div>
            )}
            <TemaButonu className="hp-tema-btn" />
            <button type="button" className="ui-btn ui-btn-kucuk" onClick={logout}>Çıkış</button>
          </div>
        </div>
      </header>

      <main className="hp-icerik">
        {yukleniyor ? (
          <IskeletListe satir={5} />
        ) : !profil ? (
          <BosDurum ikon="bilgi" baslik="Bilgileriniz yüklenemedi" aciklama="Lütfen sayfayı yenileyiniz ya da tekrar giriş yapınız." />
        ) : (
          <>
            <section className="hp-karsilama">
              <h1>Merhaba, {profil.ad}</h1>
              <p>Randevularınızı, muayenelerinizi ve ödemelerinizi buradan takip edebilirsiniz.</p>
            </section>

            {!profil.klinikKaydiVar ? (
              <KlinikKaydiFormu profil={profil} onKaydedildi={klinikKaydiAcildi} />
            ) : (
              <>
                <div className="ui-istatistik-grid hp-ozet-grid">
                  <IstatistikKart ikon="takvim" ton="bilgi" deger={ozet.yaklasanSayisi} etiket="Yaklaşan randevu" />
                  <IstatistikKart
                    ikon="saat"
                    ton="basari"
                    deger={ozet.siradaki ? saatFormat(ozet.siradaki.randevuTarihi) : '—'}
                    etiket={ozet.siradaki ? `Sıradaki: ${tarihFormat(ozet.siradaki.randevuTarihi)}` : 'Sıradaki randevu yok'}
                  />
                  <IstatistikKart
                    ikon="kalp"
                    ton={ozet.toplamBorc > 0 ? 'uyari' : 'basari'}
                    deger={paraFormat(ozet.toplamBorc)}
                    etiket={ozet.toplamBorc > 0 ? 'Ödenmemiş borç' : 'Borcunuz bulunmuyor'}
                  />
                </div>

                <nav className="ui-sekmeler" role="tablist">
                  {SEKMELER.map((s) => (
                    <button
                      key={s.deger}
                      type="button"
                      role="tab"
                      aria-selected={sekme === s.deger}
                      className={`ui-sekme${sekme === s.deger ? ' ui-sekme-aktif' : ''}`}
                      onClick={() => setSekme(s.deger)}
                    >
                      <Ikon ad={s.ikon} />
                      {s.etiket}
                    </button>
                  ))}
                </nav>

                {sekme === 'randevular' && (
                  <HastaRandevularim
                    randevular={randevular}
                    onDegisti={(metin) => basariliIslem(metin)}
                    onRandevuAlTikla={() => setSekme('randevuAl')}
                  />
                )}
                {sekme === 'randevuAl' && (
                  <HastaRandevuAl onRandevuAlindi={(metin) => basariliIslem(metin, 'randevular')} />
                )}
                {sekme === 'muayeneler' && (
                  <HastaMuayeneler
                    muayeneler={muayeneler}
                    taahutnameler={taahutnameler}
                    onOdemeYapildi={(metin) => basariliIslem(metin)}
                  />
                )}
                {sekme === 'degerlendirme' && (
                  <HastaDegerlendirmeler onBasari={degerlendirmeBasarili} onHata={degerlendirmeHatasi} />
                )}
                {sekme === 'doktorPuanlari' && (
                  <DoktorPuanlari
                    listeGetir={hastaPanelService.doktorPuanlariGetir}
                    detayGetir={hastaPanelService.doktorDegerlendirmeDetayGetir}
                    onHata={degerlendirmeHatasi}
                  />
                )}
                {sekme === 'asistan' && (
                  <HastaAiAsistan
                    mesajlar={asistanMesajlari}
                    setMesajlar={setAsistanMesajlari}
                    onHata={degerlendirmeHatasi}
                    onRandevuAlTikla={() => setSekme('randevuAl')}
                  />
                )}
              </>
            )}
          </>
        )}
      </main>

      <Bildirim
        mesaj={mesaj.metin}
        tip={mesaj.tip === 'basari' ? 'basari' : 'hata'}
        onKapat={() => setMesaj({ tip: '', metin: '' })}
      />
    </div>
  );
}
