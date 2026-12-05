using Entities.Data_Transfer_Objects.Authentication;
using Repositories.Contracts;
using Repositories.EFCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Contracts
{
    public interface IAuthService
    {
        Task<TokenResponseDTO> Login(LoginDTO loginDTO);
        Task<TokenResponseDTO> RefreshTokenAsync(string refreshToken);
        Task<TokenResponseDTO> HastaLogin(HastaLoginDTO loginDTO);
        Task<HastaKayitDogrulamaDTO> HastaKayitDogrulamaKoduGonderAsync(HastaKayitDTO kayit);
        Task<TokenResponseDTO> HastaKayitOlAsync(HastaKayitDTO kayit);
    }
}
