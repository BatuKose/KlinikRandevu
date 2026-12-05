import { useSyncExternalStore } from 'react';

// Açık / koyu tema. İlk değer index.html'deki satır içi script ile <html data-tema> üzerine
// boyamadan önce yazılır; burada sadece okunur ve değiştirilir. Tüm renkler index.css'teki
// değişkenlerden geldiği için tema değişimi tek bir attribute güncellemesidir.

const ANAHTAR = 'tema';
const dinleyiciler = new Set();

const mevcutTema = () => (document.documentElement.dataset.tema === 'koyu' ? 'koyu' : 'acik');

export function temaAyarla(tema) {
  document.documentElement.dataset.tema = tema;
  try {
    localStorage.setItem(ANAHTAR, tema);
  } catch {
    // gizli sekme vb.: tercih sadece bu oturumda geçerli kalır
  }
  dinleyiciler.forEach((d) => d());
}

function abone(dinleyici) {
  dinleyiciler.add(dinleyici);
  // Kullanıcı hiç seçim yapmadıysa işletim sistemi teması değişince takip et.
  const sorgu = window.matchMedia('(prefers-color-scheme: dark)');
  const sistemDegisti = (e) => {
    if (localStorage.getItem(ANAHTAR)) return;
    document.documentElement.dataset.tema = e.matches ? 'koyu' : 'acik';
    dinleyici();
  };
  sorgu.addEventListener('change', sistemDegisti);
  return () => {
    dinleyiciler.delete(dinleyici);
    sorgu.removeEventListener('change', sistemDegisti);
  };
}

export function useTema() {
  const tema = useSyncExternalStore(abone, mevcutTema);
  return { tema, koyu: tema === 'koyu', degistir: () => temaAyarla(tema === 'koyu' ? 'acik' : 'koyu') };
}
