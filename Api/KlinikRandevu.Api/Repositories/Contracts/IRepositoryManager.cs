using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Repositories.Contracts
{
    public interface IRepositoryManager
    {
        Task saveAsyc();
        void Save();
        IPatientRepository Patient { get; }
        IMuayeneRepository Muayene { get; }
        ISistemParametresiRepository SistemParametresi { get; }
        IAuthenticationRepository Authentication { get; }
        IUserLogRepository UserLogRepository { get; }
        IUserYetkiRepository UserYetkiRepository { get; } 
        ITatilRepository TatilRepository { get; }
        IIcdApiRepository IcdApiRepository { get; }
        IRaporlamaRepository RaporlamaRepository { get; }
        IAiRepository AiRepository { get; }
        IHastaCagriRepository HastaCagri { get; }

    }
}
