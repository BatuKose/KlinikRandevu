const paraBicimi = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' });

export const paraFormat = (tutar) => paraBicimi.format(Number(tutar) || 0);

export const tarihFormat = (tarih) =>
  new Date(tarih).toLocaleDateString('tr-TR', { day: '2-digit', month: 'long', year: 'numeric', weekday: 'long' });

export const kisaTarihFormat = (tarih) =>
  new Date(tarih).toLocaleDateString('tr-TR', { day: '2-digit', month: '2-digit', year: 'numeric' });

export const saatFormat = (tarih) =>
  new Date(tarih).toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' });

const GUN_KISA = ['Paz', 'Pzt', 'Sal', 'Çar', 'Per', 'Cum', 'Cmt'];
const GUN_INGILIZCE = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

export function gunKisaAd(gun) {
  const index = typeof gun === 'number' ? gun : GUN_INGILIZCE.indexOf(gun);
  return GUN_KISA[index] ?? String(gun);
}

export const yaklasanMi = (randevu) => !randevu.iptal && new Date(randevu.randevuTarihi) > new Date();
