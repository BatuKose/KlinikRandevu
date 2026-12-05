using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Contracts
{
    public interface IJobService
    {
        Task HatirlatmalariGonderAsync();
        Task DoktorGunlukProgramHatirlatmaGonderAsync();
        Task MuayeneOnayiVerilmemisKayitlariKapat();
        Task OtomatikMuayeneAc();
        Task TaahütnameBilgilendirme();
        Task RandevuBekletenHastalariBildir();
        Task RandevuOzelMesajGonder();
        Task LoginBilgiMailGonder(string username,string ip);
        Task RandevuKırmızıListeyeEkleme();
        Task KirimiListeHastalarininDurumuKapatma();
    }
}
