import { useEffect, useRef, useState } from 'react';
import { hastaPanelService } from '../../services/hastaPanelService';
import { getApiErrorMessage } from '../../utils/apiError';
import Ikon from '../ui/Ikon';

const SORU_MAX = 500;

const ORNEK_SORULAR = [
  'İki gündür başım ağrıyor ve halsizim, ne yapmalıyım?',
  'Boğazım ağrıyor ve hafif ateşim var, hangi bölüme gitmeliyim?',
  'Merdiven çıkarken dizlerim ağrıyor, hangi doktora gidebilirim?',
  'Son zamanlarda uykularım düzensiz ve kendimi yorgun hissediyorum.',
];

function saatYaz(tarih) {
  return tarih.toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' });
}

export default function HastaAiAsistan({ mesajlar, setMesajlar, onHata, onRandevuAlTikla }) {
  const [soru, setSoru] = useState('');
  const [bekliyor, setBekliyor] = useState(false);
  const listeRef = useRef(null);
  const girdiRef = useRef(null);

  useEffect(() => {
    const liste = listeRef.current;
    if (liste) liste.scrollTop = liste.scrollHeight;
  }, [mesajlar, bekliyor]);

  const temizSoru = soru.trim();
  const gonderilebilir = temizSoru.length > 0 && temizSoru.length <= SORU_MAX && !bekliyor;

  const sor = async (metin) => {
    const icerik = metin.trim();
    if (!icerik || icerik.length > SORU_MAX || bekliyor) return;
    setMesajlar((m) => [...m, { id: crypto.randomUUID(), rol: 'hasta', metin: icerik, zaman: new Date() }]);
    setSoru('');
    setBekliyor(true);
    try {
      const res = await hastaPanelService.aiSoruSor(icerik);
      const cevap = res.data?.data;
      if (!cevap) throw new Error('Asistan boş cevap döndü');
      setMesajlar((m) => [...m, { id: crypto.randomUUID(), rol: 'asistan', metin: cevap, zaman: new Date() }]);
    } catch (err) {
      setMesajlar((m) => [
        ...m,
        { id: crypto.randomUUID(), rol: 'asistan', hata: true, metin: 'Şu anda cevap veremiyorum. Lütfen biraz sonra tekrar deneyin.', zaman: new Date() },
      ]);
      onHata?.(getApiErrorMessage(err, 'Asistan şu anda cevap veremiyor'));
    } finally {
      setBekliyor(false);
      girdiRef.current?.focus();
    }
  };

  const gonder = (e) => {
    e.preventDefault();
    sor(soru);
  };

  const tusBasildi = (e) => {
    if (e.key === 'Enter' && !e.shiftKey && !e.nativeEvent.isComposing) {
      e.preventDefault();
      sor(soru);
    }
  };

  const sohbetBos = mesajlar.length === 0;

  return (
    <div className="hp-ai ui-kart">
      <div className="hp-ai-ust">
        <div className="hp-ai-baslik">
          <div className="hp-ai-avatar">
            <Ikon ad="asistan" />
          </div>
          <div>
            <h2>Sağlık Asistanı</h2>
            <p>Nasıl hissettiğinizi yazın, size hangi bölüme başvurabileceğinizi önersin.</p>
          </div>
        </div>
        {!sohbetBos && (
          <button type="button" className="ui-btn ui-btn-kucuk ui-btn-hayalet" onClick={() => setMesajlar([])} disabled={bekliyor}>
            <Ikon ad="yenile" />
            Yeni sohbet
          </button>
        )}
      </div>

      <div className="hp-ai-uyari">
        <Ikon ad="uyari" />
        <span>
          Asistan teşhis koymaz ve ilaç önermez; önerileri bilgilendirme amaçlıdır. Göğüs ağrısı, nefes darlığı, bilinç kaybı
          gibi acil durumlarda hemen <strong>112</strong>'yi arayın.
        </span>
      </div>

      <div className="hp-ai-sohbet" ref={listeRef} aria-live="polite">
        {sohbetBos ? (
          <div className="hp-ai-karsilama">
            <div className="hp-ai-karsilama-ikon">
              <Ikon ad="stetoskop" />
            </div>
            <h3>Bugün nasıl hissediyorsunuz?</h3>
            <p>Şikayetinizi kendi cümlelerinizle anlatın ya da aşağıdaki örneklerden birini seçin.</p>
            <div className="hp-ai-ornekler">
              {ORNEK_SORULAR.map((o) => (
                <button key={o} type="button" className="hp-ai-ornek" onClick={() => sor(o)} disabled={bekliyor}>
                  {o}
                </button>
              ))}
            </div>
          </div>
        ) : (
          mesajlar.map((m) => (
            <div key={m.id} className={`hp-ai-mesaj hp-ai-mesaj-${m.rol}${m.hata ? ' hp-ai-mesaj-hata' : ''}`}>
              {m.rol === 'asistan' && (
                <div className="hp-ai-mesaj-avatar">
                  <Ikon ad="asistan" />
                </div>
              )}
              <div className="hp-ai-balon-sarmal">
                <div className="hp-ai-balon">{m.metin}</div>
                <div className="hp-ai-mesaj-alt">
                  <span>{saatYaz(m.zaman)}</span>
                  {m.rol === 'asistan' && !m.hata && (
                    <button type="button" className="hp-ai-randevu-btn" onClick={onRandevuAlTikla}>
                      <Ikon ad="takvimArti" />
                      Randevu al
                    </button>
                  )}
                </div>
              </div>
            </div>
          ))
        )}
        {bekliyor && (
          <div className="hp-ai-mesaj hp-ai-mesaj-asistan">
            <div className="hp-ai-mesaj-avatar">
              <Ikon ad="asistan" />
            </div>
            <div className="hp-ai-balon hp-ai-yaziyor" aria-label="Asistan yazıyor">
              <span />
              <span />
              <span />
            </div>
          </div>
        )}
      </div>

      <form className="hp-ai-form" onSubmit={gonder}>
        <div className="hp-ai-girdi">
          <textarea
            ref={girdiRef}
            rows={2}
            value={soru}
            maxLength={SORU_MAX}
            onChange={(e) => setSoru(e.target.value)}
            onKeyDown={tusBasildi}
            placeholder="Örn: Bugün midem bulanıyor ve başım dönüyor, ne yapmalıyım?"
            disabled={bekliyor}
            aria-label="Asistana sorunuz"
          />
          <button type="submit" className="ui-btn ui-btn-birincil hp-ai-gonder" disabled={!gonderilebilir} aria-label="Gönder">
            <Ikon ad="gonder" />
          </button>
        </div>
        <div className="hp-ai-form-alt">
          <span>Göndermek için Enter, yeni satır için Shift + Enter</span>
          <span className={soru.length >= SORU_MAX ? 'hp-ai-sayac-dolu' : ''}>
            {soru.length}/{SORU_MAX}
          </span>
        </div>
      </form>
    </div>
  );
}
