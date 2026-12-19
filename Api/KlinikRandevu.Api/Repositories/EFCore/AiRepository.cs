using Entities.Data_Transfer_Objects.Ai;
using Microsoft.EntityFrameworkCore;
using Repositories.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Repositories.EFCore
{
    public class AiRepository: IAiRepository
    {
        private readonly RepositoryContext _repositoryContext;
        public AiRepository(RepositoryContext repositoryContext)
        {
            _repositoryContext=repositoryContext;
        }

        public async Task<string?> GroqKeyGetirAsync()
        {
            return await _repositoryContext.grogAiConfig
                .AsNoTracking()           
                .Where(a => a.Aktif)      
                .Select(a => a.Key)    
                .FirstOrDefaultAsync();
        }
    }
}
