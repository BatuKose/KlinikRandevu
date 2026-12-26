import { useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { baseURL } from '../services/api';
import { hastaCagriService, CAGRI_HUB_YOLU } from '../services/hastaCagriService';
import { getApiErrorMessage } from '../utils/apiError';
import TemaButonu from '../components/ui/TemaButonu';
import './CagriEkrani.css';

const VURGU_SURESI = 9000;
const LISTE_ADEDI = 5;
const YENILEME_ARALIGI = 5 * 60 * 1000;

const DURUM_ETIKETI = {
  baglaniyor: 'Bağlanıyor',
  bagli: 'Canlı',
  yeniden: 'Yeniden bağlanıyor',
  kopuk: 'Bağlantı yok',
};

function saatYaz(deger) {
  return new Date(deger).toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' });
}

function konumMetni(c) {
  return [c.poliklinikAd, c.odaNo ? `Oda ${c.odaNo}` : null].filter(Boolean).join(' · ');
}

function anonsMetni(c) {
  const ad = c.hastaGorunenAd && !c.hastaGorunenAd.includes('*') ? `, ${c.hastaGorunenAd}` : '';
  const oda = c.odaNo ? `, ${c.odaNo} numaralı oda` : '';
  return `${c.siraNo} numaralı hasta${ad}. ${c.poliklinikAd || ''}${oda}. Lütfen muayeneye geliniz.`;
}

function zilCal(baglam) {
  if (!baglam) return;
  const simdi = baglam.currentTime;
  [
    { frekans: 880, baslangic: 0 },
    { frekans: 660, baslangic: 0.35 },
  ].forEach(({ frekans, baslangic }) => {
    const osilator = baglam.createOscillator();
    const kazanc = baglam.createGain();
    osilator.type = 'sine';
    osilator.frequency.value = frekans;
    kazanc.gain.setValueAtTime(0.0001, simdi + baslangic);
    kazanc.gain.exponentialRampToValueAtTime(0.35, simdi + baslangic + 0.03);
    kazanc.gain.exponentialRampToValueAtTime(0.0001, simdi + baslangic + 0.6);
    osilator.connect(kazanc).connect(baglam.destination);
    osilator.start(simdi + baslangic);
    osilator.stop(simdi + baslangic + 0.65);
  });
}

function seslendir(metin) {
  if (!('speechSynthesis' in window)) return;
  const soz = new SpeechSynthesisUtterance(metin);
  soz.lang = 'tr-TR';
  soz.rate = 0.9;
  const turkce = window.speechSynthesis.getVoices().find((v) => v.lang?.toLowerCase().startsWith('tr'));
  if (turkce) soz.voice = turkce;
  window.speechSynthesis.speak(soz);
}

function anonsKuyrugu({ onGoster, onBitti }) {
  const kuyruk = [];
  let mesgul = false;
  let zamanlayici = null;
  const ilerle = () => {
    if (mesgul) return;
    const cagri = kuyruk.shift();
    if (!cagri) {
      onBitti();
      return;
    }
    mesgul = true;
    onGoster(cagri);
    zamanlayici = setTimeout(() => {
      mesgul = false;
      ilerle();
    }, VURGU_SURESI);
  };
  return {
    ekle(cagri) {
      kuyruk.push(cagri);
      ilerle();
    },
    durdur() {
      clearTimeout(zamanlayici);
      kuyruk.length = 0;
      mesgul = false;
    },
  };
}

function Saat() {
  const [simdi, setSimdi] = useState(() => new Date());
  useEffect(() => {
    const id = setInterval(() => setSimdi(new Date()), 1000);
    return () => clearInterval(id);
  }, []);
  return (
    <div className="ce-saat">
      <strong>{simdi.toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' })}</strong>
      <span>{simdi.toLocaleDateString('tr-TR', { weekday: 'long', day: 'numeric', month: 'long' })}</span>
    </div>
  );
}

export default function CagriEkrani() {
  const [parametreler] = useSearchParams();
  const anahtar = parametreler.get('anahtar') || '';
  const pol = parametreler.get('pol') || '';

  const [cagrilar, setCagrilar] = useState([]);
  const [poliklinikler, setPoliklinikler] = useState([]);
  const [onCagri, setOnCagri] = useState(null);
  const [vurguAktif, setVurguAktif] = useState(false);
  const [durum, setDurum] = useState('baglaniyor');
  const [hata, setHata] = useState(anahtar ? '' : 'Ekran bağlantı adresi eksik. Çağrı ekranını Poliklinik sayfasındaki "Çağrı Ekranı" butonundan açınız.');
  const [basladi, setBasladi] = useState(false);

  const basladiRef = useRef(false);
  const sesRef = useRef(null);

  useEffect(() => {
    if (!anahtar) return undefined;
    let iptal = false;
    let yenidenDeneme = null;

    const kuyruk = anonsKuyrugu({
      onGoster: (c) => {
        setOnCagri(c);
        setVurguAktif(true);
        if (!basladiRef.current) return;
        zilCal(sesRef.current);
        setTimeout(() => seslendir(anonsMetni(c)), 900);
      },
      onBitti: () => setVurguAktif(false),
    });

    const sonCagrilariYukle = async () => {
      try {
        const { data } = await hastaCagriService.ekranVerisi(anahtar, pol);
        if (iptal) return true;
        const liste = data?.data?.cagrilar || [];
        setPoliklinikler(data?.data?.poliklinikler || []);
        setCagrilar(liste);
        setOnCagri((mevcut) => (mevcut && liste.some((c) => c.id === mevcut.id) ? mevcut : liste[0] ?? null));
        setHata('');
        return true;
      } catch (err) {
        if (iptal) return false;
        if (err?.response?.status === 400) {
          setHata(getApiErrorMessage(err, 'Ekran anahtarı geçersiz'));
          return false;
        }
        return true;
      }
    };

    const baglanti = new HubConnectionBuilder()
      .withUrl(`${baseURL}${CAGRI_HUB_YOLU}?${new URLSearchParams({ anahtar, ...(pol ? { pol } : {}) })}`, {
        withCredentials: false,
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (ctx) => Math.min(30000, 2000 * (ctx.previousRetryCount + 1)),
      })
      .configureLogging(LogLevel.Warning)
      .build();

    baglanti.on('HastaCagrildi', (c) => {
      setCagrilar((liste) => [c, ...liste.filter((x) => x.muayeneId !== c.muayeneId)].slice(0, 12));
      kuyruk.ekle(c);
    });
    baglanti.on('CagriGuncellendi', (c) => {
      setCagrilar((liste) => liste.map((x) => (x.id === c.id ? c : x)));
      setOnCagri((mevcut) => (mevcut && mevcut.id === c.id ? c : mevcut));
    });
    baglanti.onreconnecting(() => setDurum('yeniden'));
    baglanti.onreconnected(() => {
      setDurum('bagli');
      sonCagrilariYukle();
    });

    const baglan = async () => {
      if (iptal) return;
      try {
        await baglanti.start();
        if (!iptal) setDurum('bagli');
      } catch {
        if (iptal) return;
        setDurum('kopuk');
        yenidenDeneme = setTimeout(baglan, 10000);
      }
    };
    baglanti.onclose(() => {
      if (iptal) return;
      setDurum('kopuk');
      yenidenDeneme = setTimeout(baglan, 10000);
    });

    sonCagrilariYukle().then((devam) => {
      if (devam) baglan();
    });
    const yenileme = setInterval(sonCagrilariYukle, YENILEME_ARALIGI);

    return () => {
      iptal = true;
      clearTimeout(yenidenDeneme);
      clearInterval(yenileme);
      kuyruk.durdur();
      baglanti.stop();
    };
  }, [anahtar, pol]);

  const ekraniBaslat = () => {
    try {
      const SesBaglami = window.AudioContext || window.webkitAudioContext;
      if (SesBaglami && !sesRef.current) sesRef.current = new SesBaglami();
      sesRef.current?.resume();
    } catch {
      sesRef.current = null;
    }
    if ('speechSynthesis' in window) {
      window.speechSynthesis.getVoices();
      window.speechSynthesis.speak(new SpeechSynthesisUtterance(''));
    }
    document.documentElement.requestFullscreen?.().catch(() => {});
    basladiRef.current = true;
    setBasladi(true);
  };

  const sonCagrilar = cagrilar.filter((c) => c.id !== onCagri?.id).slice(0, LISTE_ADEDI);
  const salonAdi = !pol
    ? 'Tüm Poliklinikler'
    : poliklinikler.length > 0
      ? poliklinikler.map((p) => p.ad).join(' · ')
      : 'Poliklinik Bekleme Salonu';

  if (hata) {
    return (
      <div className="ce-sayfa ce-hata-sayfa">
        <div className="ce-hata-kart">
          <h1>Çağrı ekranı açılamadı</h1>
          <p>{hata}</p>
        </div>
      </div>
    );
  }

  return (
    <div className="ce-sayfa">
      <header className="ce-ust">
        <div className="ce-marka">
          <div className="ce-marka-ikon">
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <path d="M22 12h-4l-3 9L9 3l-3 9H2" />
            </svg>
          </div>
          <div>
            <div className="ce-marka-ad">Klinik Randevu</div>
            <div className="ce-marka-alt">{salonAdi}</div>
          </div>
        </div>
        <div className="ce-ust-sag">
          <span className={`ce-durum ce-durum-${durum}`}>
            <span className="ce-durum-nokta" />
            {DURUM_ETIKETI[durum]}
          </span>
          <Saat />
          <TemaButonu className="ce-tema-btn" />
        </div>
      </header>

      <main className="ce-govde">
        <section className={`ce-aktif${vurguAktif ? ' ce-aktif-vurgu' : ''}`} aria-live="assertive">
          <div className="ce-aktif-etiket">Şimdi Çağrılan</div>
          {onCagri ? (
            <>
              <div className="ce-aktif-sira">{onCagri.siraNo}</div>
              {onCagri.hastaGorunenAd && <div className="ce-aktif-ad">{onCagri.hastaGorunenAd}</div>}
              <div className="ce-aktif-konum">{konumMetni(onCagri) || 'Muayene odası'}</div>
              {onCagri.doktorAd && <div className="ce-aktif-doktor">{onCagri.doktorAd}</div>}
              <div className="ce-aktif-rozetler">
                {onCagri.cagriNo > 1 && <span className="ce-rozet ce-rozet-uyari">{onCagri.cagriNo}. çağrı</span>}
                {onCagri.gelmedi && <span className="ce-rozet ce-rozet-tehlike">Gelmedi</span>}
                <span className="ce-rozet">{saatYaz(onCagri.cagrilmaZamani)}</span>
              </div>
            </>
          ) : (
            <div className="ce-bos">
              <strong>Henüz çağrı yok</strong>
              <span>Sıranız geldiğinde numaranız burada görünecek.</span>
            </div>
          )}
        </section>

        <aside className="ce-liste">
          <h2>Son Çağrılar</h2>
          {sonCagrilar.length === 0 ? (
            <p className="ce-liste-bos">Bugün başka çağrı yapılmadı.</p>
          ) : (
            <ul>
              {sonCagrilar.map((c) => (
                <li key={c.id} className={c.gelmedi ? 'ce-satir-gelmedi' : ''}>
                  <span className="ce-satir-sira">{c.siraNo}</span>
                  <div className="ce-satir-bilgi">
                    <strong>{c.hastaGorunenAd || `${c.siraNo} numaralı hasta`}</strong>
                    <span>{konumMetni(c)}</span>
                  </div>
                  <div className="ce-satir-sag">
                    <span>{saatYaz(c.cagrilmaZamani)}</span>
                    {c.gelmedi && <em>Gelmedi</em>}
                  </div>
                </li>
              ))}
            </ul>
          )}
        </aside>
      </main>

      <footer className="ce-alt">
        Numaranız çağrıldığında lütfen ekranda yazan odaya geçiniz. Geçmiş olsun.
      </footer>

      {!basladi && (
        <div className="ce-baslat-ortu">
          <div className="ce-baslat-kart">
            <h1>Hasta Çağırma Ekranı</h1>
            <p>
              Tarayıcılar ilk dokunuştan önce ses çalmaya izin vermez. Sesli anonslar ve tam ekran için ekranı bir kez
              başlatın.
            </p>
            <button type="button" className="ce-baslat-btn" onClick={ekraniBaslat}>
              Ekranı Başlat
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
