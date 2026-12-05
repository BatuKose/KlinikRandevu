using Entities.Data_Transfer_Objects.Authentication;
using Entities.Models;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.EntityFrameworkCore;
using Repositories.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Repositories.EFCore
{
    public class AuthenticationRepository : IAuthenticationRepository
    {
        private readonly RepositoryContext _repositoryContext;

        public AuthenticationRepository(RepositoryContext repositoryContext)
        {
            _repositoryContext=repositoryContext;
        }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            return await _repositoryContext.Users
                .FirstOrDefaultAsync(u => u.personel && (u.UserName == username || u.Email==username));
        }

        public async Task<User?> GetUserByRefreshTokenAsync(string refreshToken)
        {
            return await _repositoryContext.Users
                .FirstOrDefaultAsync(u => u.RefreshToken == refreshToken);
        }

        public async Task UpdateRefreshTokenAsync(int userId, string refreshToken, DateTime expiry)
        {
            var user = await _repositoryContext.Users.FindAsync(userId);
            if (user is null) return;
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiry = expiry;
        }
        public async Task<User?>GetHastaUserByTc(string tckimlik)
        {
            return await _repositoryContext.Users.SingleOrDefaultAsync(u => u.AktifMi==true && u.personel==false && u.KimlikNumarasi==tckimlik);
        }
    }
}
