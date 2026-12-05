import './RandevuIptalModal.css';

/**
 * İptal edilmiş randevunun nedeni ve açıklaması.
 * Neden tanımlanmadan önce iptal edilmiş eski randevularda hiçbir şey göstermez.
 */
export default function IptalNedeni({ kayit, kompakt }) {
  if (!kayit?.iptal || (!kayit.iptalNedeni && !kayit.iptalAciklama)) return null;
  const tamMetin = [kayit.iptalNedeni, kayit.iptalAciklama].filter(Boolean).join(' — ');
  return (
    <div className={`iptal-nedeni${kompakt ? ' iptal-nedeni-kompakt' : ''}`} title={tamMetin}>
      {kayit.iptalNedeni && <strong>{kayit.iptalNedeni}</strong>}
      {kayit.iptalAciklama && <span>{kayit.iptalNedeni ? ` — ${kayit.iptalAciklama}` : kayit.iptalAciklama}</span>}
    </div>
  );
}
