import { useState } from 'react';
import { hastaPanelService } from '../../services/hastaPanelService';
import { getApiErrorMessage } from '../../utils/apiError';
import { CINSIYET_SECENEKLERI, KAN_GRUBU_SECENEKLERI } from '../../utils/hastaSecenekleri';
import { telefonGoster } from '../sistemYonetimi/kullaniciYardimci';
import Bildirim from '../bildirim/Bildirim';
import Ikon from '../ui/Ikon';

const BOS_FORM = { address: '', birthDate: '', gender: '', bloodType: '' };

function bugun() {
  const d = new Date();
  return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
}

export default function KlinikKaydiFormu({ profil, onKaydedildi }) {
  const [form, setForm] = useState(BOS_FORM);
  const [hata, setHata] = useState('');
  const [gonderiliyor, setGonderiliyor] = useState(false);

  const degistir = (alan, deger) => setForm((onceki) => ({ ...onceki, [alan]: deger }));

  const kaydet = async (e) => {
    e.preventDefault();
    if (!form.address.trim() || !form.birthDate || form.gender === '' || form.bloodType === '') {
      setHata('Lütfen tüm alanları doldurunuz');
      return;
    }
    if (form.birthDate > bugun()) {
      setHata('Doğum tarihi bugünden ileri olamaz');
      return;
    }
    setHata('');
    setGonderiliyor(true);
    try {
      const res = await hastaPanelService.klinikKaydiOlustur({
        address: form.address.trim(),
        birthDate: form.birthDate,
        gender: Number(form.gender),
        bloodType: Number(form.bloodType),
      });
      onKaydedildi(res.data?.data);
    } catch (err) {
      setHata(getApiErrorMessage(err, 'Hasta kaydınız oluşturulamadı'));
      setGonderiliyor(false);
    }
  };

  return (
    <div className="ui-kart hp-kayit-kart">
      <div className="hp-kayit-ust">
        <div className="hp-kayit-ikon"><Ikon ad="kimlik" /></div>
        <div>
          <h2>Hasta bilgilerinizi tamamlayın</h2>
          <p>
            Kliniğimizde henüz hasta kaydınız yok. Aşağıdaki birkaç bilgiyi doldurduğunuzda kaydınız açılır ve hemen
            randevu alabilirsiniz.
          </p>
        </div>
      </div>

      <dl className="hp-kayit-hesap">
        <div><dt>Ad Soyad</dt><dd>{profil.ad} {profil.soyad}</dd></div>
        <div><dt>T.C. Kimlik No</dt><dd className="ui-sayi">{profil.kimlikNumarasi}</dd></div>
        <div><dt>Cep Telefonu</dt><dd className="ui-sayi">{telefonGoster(profil.cepTelefon) || '—'}</dd></div>
        <div><dt>E-posta</dt><dd>{profil.email || '—'}</dd></div>
      </dl>
      <p className="hp-kayit-not">Bu bilgiler hesabınızdan alınır. Hatalıysa kliniğe başvurunuz.</p>

      <form className="hp-kayit-form" onSubmit={kaydet}>
        <label className="ui-alan hp-kayit-tam">
          <span>Adres<b className="ui-zorunlu">*</b></span>
          <textarea
            className="ui-input"
            rows={2}
            maxLength={250}
            value={form.address}
            onChange={(e) => degistir('address', e.target.value)}
            disabled={gonderiliyor}
            placeholder="Mahalle, sokak, no, ilçe / il"
          />
        </label>
        <label className="ui-alan">
          <span>Doğum Tarihi<b className="ui-zorunlu">*</b></span>
          <input
            className="ui-input"
            type="date"
            max={bugun()}
            value={form.birthDate}
            onChange={(e) => degistir('birthDate', e.target.value)}
            disabled={gonderiliyor}
          />
        </label>
        <label className="ui-alan">
          <span>Cinsiyet<b className="ui-zorunlu">*</b></span>
          <select className="ui-input" value={form.gender} onChange={(e) => degistir('gender', e.target.value)} disabled={gonderiliyor}>
            <option value="">Seçiniz</option>
            {CINSIYET_SECENEKLERI.map((c) => (
              <option key={c.deger} value={c.deger}>{c.etiket}</option>
            ))}
          </select>
        </label>
        <label className="ui-alan">
          <span>Kan Grubu<b className="ui-zorunlu">*</b></span>
          <select className="ui-input" value={form.bloodType} onChange={(e) => degistir('bloodType', e.target.value)} disabled={gonderiliyor}>
            <option value="">Seçiniz</option>
            {KAN_GRUBU_SECENEKLERI.map((k) => (
              <option key={k.deger} value={k.deger}>{k.etiket}</option>
            ))}
          </select>
        </label>

        <div className="hp-kayit-aksiyon">
          <button type="submit" className="ui-btn ui-btn-birincil" disabled={gonderiliyor}>
            {gonderiliyor ? 'Kaydediliyor...' : 'Kaydımı Oluştur'}
          </button>
        </div>
      </form>

      <Bildirim mesaj={hata} onKapat={() => setHata('')} />
    </div>
  );
}
