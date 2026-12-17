using System.Linq.Expressions;
using PublicSafetyHub.Core.Entities;
using PublicSafetyHub.Models.Users;

namespace PublicSafetyHub.Application.Projections;

public static class UserProjection
{
    public static readonly Expression<Func<UserEntity, User>> User = user => new User
    {
        Id = user.Id,
        Email = user.Email,
        IsBlocked = user.IsBlocked,
        CreatedAt = user.CreatedAt,
        UpdatedAt = user.UpdatedAt
    };
}
