export function cepTelefonHatasi(tel) {
  const ham = tel.trim();
  let rakam = ham.replace(/\D/g, '');
  if (ham.startsWith('+') && !rakam.startsWith('90')) {
    return rakam.length >= 8 && rakam.length <= 15 ? '' : 'Cep telefonu numarası hatalı.';
  }
  if (rakam.startsWith('90') && rakam.length === 12) rakam = rakam.slice(2);
  else if (rakam.startsWith('0') && rakam.length === 11) rakam = rakam.slice(1);
  return /^5\d{9}$/.test(rakam) ? '' : 'Cep telefonu 5xx xxx xx xx formatında 10 haneli olmalıdır.';
}

export function cepTelefonSinirla(deger) {
  let v = deger.replace(/[^\d+ ]/g, '').replace(/(?!^)\+/g, '');
  const rakam = v.replace(/\D/g, '');
  let maks;
  if (v.startsWith('+')) maks = rakam === '' || rakam === '9' || rakam.startsWith('90') ? 12 : 15;
  else if (rakam.startsWith('0')) maks = 11;
  else if (rakam.startsWith('9')) maks = 12;
  else maks = 10;

  if (rakam.length <= maks) return v;
  let sayac = 0;
  let sonuc = '';
  for (const c of v) {
    if (/\d/.test(c)) {
      if (sayac === maks) break;
      sayac++;
    }
    sonuc += c;
  }
  return sonuc;
}

export const kimlikHatasi = (tc) =>
  /^[1-9]\d{10}$/.test(tc) ? '' : 'T.C. kimlik numarası 0 ile başlamayan 11 haneli olmalıdır.';

export const cepTelefonTemizle = (tel) => tel.replace(/[^\d+]/g, '');

export function telefonGoster(tel) {
  const m = /^\+90(5\d{2})(\d{3})(\d{2})(\d{2})$/.exec(tel || '');
  return m ? `0${m[1]} ${m[2]} ${m[3]} ${m[4]}` : tel || '';
}
