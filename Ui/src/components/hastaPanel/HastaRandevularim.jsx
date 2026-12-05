import { useMemo, useState } from 'react';
import { hastaPanelService } from '../../services/hastaPanelService';
import RandevuIptalModal from '../randevu/RandevuIptalModal';
import IptalNedeni from '../randevu/IptalNedeni';
import { BosDurum, TarihKutu } from '../ui/Ortak';
import { saatFormat, tarihFormat, yaklasanMi } from './hastaPanelYardimci';

const FILTRELER = [
  { deger: 'yaklasan', etiket: 'Yaklaşan' },
  { deger: 'gecmis', etiket: 'Geçmiş' },
  { deger: 'iptal', etiket: 'İptal Edilen' },
];

const nedenleriGetir = () => hastaPanelService.iptalNedenleriGetir();

function durum(randevu) {
  if (randevu.iptal) return { metin: 'İptal edildi', sinif: 'ui-rozet-tehlike' };
  if (yaklasanMi(randevu)) return { metin: 'Yaklaşan', sinif: 'ui-rozet-bilgi' };
  return { metin: 'Geçmiş', sinif: '' };
}

export default function HastaRandevularim({ randevular, onDegisti, onRandevuAlTikla }) {
  const [filtre, setFiltre] = useState('yaklasan');
  const [iptalEdilecek, setIptalEdilecek] = useState(null);

  const gruplar = useMemo(() => {
    const yaklasan = randevular.filter(yaklasanMi).sort((a, b) => new Date(a.randevuTarihi) - new Date(b.randevuTarihi));
    const gecmis = randevular.filter((r) => !r.iptal && !yaklasanMi(r));
    const iptal = randevular.filter((r) => r.iptal);
    return { yaklasan, gecmis, iptal };
  }, [randevular]);

  const liste = gruplar[filtre];

  const iptalOnayla = async (nedenId, aciklama) => {
    await hastaPanelService.randevuIptal(iptalEdilecek.randevuId, { iptalNedeniId: nedenId, aciklama: aciklama || null });
    const tarih = iptalEdilecek.randevuTarihi;
    setIptalEdilecek(null);
    onDegisti?.(`${tarihFormat(tarih)} saat ${saatFormat(tarih)} randevunuz iptal edildi.`);
  };

  return (
    <div className="hp-randevularim">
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
              <span className="ui-sayac">{gruplar[f.deger].length}</span>
            </button>
          ))}
        </div>
      </div>

      {liste.length === 0 ? (
        <BosDurum
          ikon="takvim"
          baslik={filtre === 'yaklasan' ? 'Yaklaşan randevunuz yok' : 'Kayıt bulunamadı'}
          aciklama={filtre === 'yaklasan' ? 'Yeni bir randevu almak için "Randevu Al" sekmesini kullanabilirsiniz.' : undefined}
        >
          {filtre === 'yaklasan' && (
            <button type="button" className="ui-btn ui-btn-birincil" onClick={onRandevuAlTikla}>Randevu Al</button>
          )}
        </BosDurum>
      ) : (
        <ul className="hp-randevu-liste">
          {liste.map((r) => {
            const d = durum(r);
            return (
              <li key={r.randevuId} className={`ui-kart hp-randevu${r.iptal ? ' hp-randevu-iptal' : ''}`}>
                <TarihKutu tarih={r.randevuTarihi} pasif={!yaklasanMi(r)} />
                <div className="hp-randevu-bilgi">
                  <div className="hp-randevu-satir">
                    <strong className="ui-sayi">{saatFormat(r.randevuTarihi)}</strong>
                    <span className={`ui-rozet ${d.sinif}`}>{d.metin}</span>
                  </div>
                  <div className="hp-randevu-doktor">{r.doktor}</div>
                  <div className="hp-randevu-alt">
                    {[r.poliklinik, r.uzmanlikDali].filter(Boolean).join(' · ')}
                  </div>
                  <div className="hp-randevu-alt">{tarihFormat(r.randevuTarihi)}</div>
                  <IptalNedeni kayit={r} kompakt />
                </div>
                {r.iptalEdilebilir && (
                  <button type="button" className="ui-btn ui-btn-kucuk hp-iptal-btn" onClick={() => setIptalEdilecek(r)}>
                    İptal Et
                  </button>
                )}
              </li>
            );
          })}
        </ul>
      )}

      {iptalEdilecek && (
        <RandevuIptalModal
          altBaslik={`${iptalEdilecek.doktor} · ${tarihFormat(iptalEdilecek.randevuTarihi)} ${saatFormat(iptalEdilecek.randevuTarihi)}`}
          nedenleriGetir={nedenleriGetir}
          bosMesaj="Şu an randevu iptali yapılamıyor. Lütfen kliniği arayınız."
          onOnayla={iptalOnayla}
          onKapat={() => setIptalEdilecek(null)}
        />
      )}
    </div>
  );
}
