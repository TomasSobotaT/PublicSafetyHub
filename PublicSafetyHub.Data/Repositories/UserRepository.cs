using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Data.Context;
using PublicSafetyHub.Core.Repositories;

namespace PublicSafetyHub.Data.Repositories;

public class UserRepository(PublicSafetyHubDbContext dbContext, UserManager<UserEntity> userManager)
    : ExtendedBaseRepository<UserEntity, int>(dbContext), IUserRepository
{
    public async Task<IdentityResult> CreateUserAsync(UserEntity user, string password)
    {
        user.CreatedAt = DateTime.UtcNow;
        user.UpdatedAt = null;

        return await userManager.CreateAsync(user, password);
    }

    public async Task<UserEntity> GetUserByEmailAsync(string email)
    {
        return await GetQueryable().FirstOrDefaultAsync(user => user.NormalizedEmail == email);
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
