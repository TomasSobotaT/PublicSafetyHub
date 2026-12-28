using PublicSafetyHub.Base.Repositories;
using PublicSafetyHub.Core.Entities;

namespace PublicSafetyHub.Core.Repositories;

public interface IUserRepository : IExtendedBaseRepository<UserEntity, int>
{
    Task<UserEntity> GetUserByEmailAsync(string email, bool ignoreQueryFilters = false);

    Task<bool> UserExistsByEmailAsync(string email);

    Task<UserEntity> GetUserByExternalLoginAsync(string loginProvider, string providerKey);

    Task<bool> ExternalLoginExistsAsync(string loginProvider, string providerKey);
}
