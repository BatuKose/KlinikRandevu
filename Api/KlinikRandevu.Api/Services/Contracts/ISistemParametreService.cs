using Entities.Data_Transfer_Objects.Parametre;
using Entities.Data_Transfer_Objects.User;
using Entities.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Contracts
{
    public interface ISistemParametreService
    {
        Task<SistemParametresi?> GetirAsync(string parametreAdi);
        Task<List<SistemParametresi>> HepsiniGetirAsync();
        Task<bool> AktifMi(string parametreAdi);
        Task<ParametreEkleDTO> ParametreEkleAsync(ParametreEkleDTO parametre);
        Task<ParametreEkleDTO> ParametreGuncelle(ParametreEkleDTO parametre, int id);
        public void RedisAll();
        public void userEkle(userEkleDTO user);
        Task<List<UserListeDTO>> UserListeleAsync();
        Task UserGuncelleAsync(int id, userGuncelleDTO user);
        Task<List<UserListeDTO>> HastaKullaniciListeleAsync();
        Task HastaKullaniciEkleAsync(HastaKullaniciEkleDTO hasta);
        Task HastaKullaniciGuncelleAsync(int id, HastaKullaniciGuncelleDTO hasta);
        Task HastaKullaniciSilAsync(int id);
        Task<List<RandevuIptalNedeniListeDTO>> RandevuIptalNedenleriListeleAsync(bool sadeceAktif);
        Task<int> RandevuIptalNedeniEkleAsync(RandevuIptalNedeniKaydetDTO model);
        Task RandevuIptalNedeniGuncelleAsync(int id, RandevuIptalNedeniKaydetDTO model);
        Task RandevuIptalNedeniSilAsync(int id);
    }
}
