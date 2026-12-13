import { useState } from 'react';
import { raporlamaService } from '../../../services/raporlamaService';
import Bildirim from '../../bildirim/Bildirim';
import DoktorPuanlari from '../../doktorPuanlari/DoktorPuanlari';

export default function DoktorDegerlendirmeleri() {
  const [hata, setHata] = useState('');

  return (
    <>
      <DoktorPuanlari
        listeGetir={raporlamaService.doktorPuanlari}
        detayGetir={raporlamaService.doktorDegerlendirmeDetay}
        onHata={setHata}
      />
      <Bildirim mesaj={hata} onKapat={() => setHata('')} />
    </>
  );
}
