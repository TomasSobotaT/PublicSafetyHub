using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Core.Repositories;
using PublicSafetyHub.Data.Context;

namespace PublicSafetyHub.Data.Repositories;

public class UserRepository(PublicSafetyHubDbContext dbContext)
    : ExtendedBaseRepository<UserEntity, int>(dbContext), IUserRepository
{
    public async Task<UserEntity> GetUserByEmailAsync(string email, bool ignoreQueryFilters = false)
    {
        var query = GetQueryable();

        if (ignoreQueryFilters)
        {
            query = query.IgnoreQueryFilters();
        }

        return await query.FirstOrDefaultAsync(user => user.NormalizedEmail == email);
    }

    public async Task<bool> UserExistsByEmailAsync(string email)
    {
        return await GetQueryable().IgnoreQueryFilters().AnyAsync(user => user.NormalizedEmail == email);
    }

    public async Task<UserEntity> GetUserByExternalLoginAsync(string loginProvider, string providerKey)
    {
        return await dbContext.UserLogins
            .Where(login => login.LoginProvider == loginProvider && login.ProviderKey == providerKey)
            .Join(GetQueryable().IgnoreQueryFilters(), login => login.UserId, user => user.Id, (_, user) => user)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> ExternalLoginExistsAsync(string loginProvider, string providerKey)
    {
        return await dbContext.UserLogins.AnyAsync(login => login.LoginProvider == loginProvider && login.ProviderKey == providerKey);
    }
}
