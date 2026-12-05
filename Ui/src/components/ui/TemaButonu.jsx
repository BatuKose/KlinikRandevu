import { useTema } from '../../utils/tema';

const svgOzellik = {
  viewBox: '0 0 24 24',
  fill: 'none',
  stroke: 'currentColor',
  strokeWidth: 2,
  strokeLinecap: 'round',
  strokeLinejoin: 'round',
  'aria-hidden': true,
};

const IkonGunes = () => (
  <svg {...svgOzellik}>
    <circle cx="12" cy="12" r="4" />
    <path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M6.34 17.66l-1.41 1.41M19.07 4.93l-1.41 1.41" />
  </svg>
);

const IkonAy = () => (
  <svg {...svgOzellik}>
    <path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z" />
  </svg>
);

// className ile yerleşime göre stil verilir (sidebar, mobil üst bar, giriş ekranı).
export default function TemaButonu({ className = '' }) {
  const { koyu, degistir } = useTema();
  const etiket = koyu ? 'Açık temaya geç' : 'Koyu temaya geç';
  return (
    <button type="button" className={`tema-btn ${className}`} onClick={degistir} title={etiket} aria-label={etiket}>
      {koyu ? <IkonGunes /> : <IkonAy />}
    </button>
  );
}
