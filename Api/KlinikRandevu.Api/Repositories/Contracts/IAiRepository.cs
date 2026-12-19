using Entities.Data_Transfer_Objects.Ai;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Repositories.Contracts
{
    public interface IAiRepository
    {
        Task<string?> GroqKeyGetirAsync();
    }
}
