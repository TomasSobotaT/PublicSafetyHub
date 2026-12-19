using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;
using PublicSafetyHub.Localization.Server.Auth;

namespace PublicSafetyHub.Host.Auth;

public sealed class LocalizedIdentityErrorDescriber(IStringLocalizer<AuthMessages> localizer) : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => Describe(nameof(DefaultError));
    public override IdentityError InvalidEmail(string email) => Describe(nameof(InvalidEmail), email);
    public override IdentityError InvalidUserName(string userName) => Describe(nameof(InvalidUserName), userName);
    public override IdentityError DuplicateEmail(string email) => Describe(nameof(DuplicateEmail), email);
    public override IdentityError DuplicateUserName(string userName) => Describe(nameof(DuplicateUserName), userName);
    public override IdentityError PasswordTooShort(int length) => Describe(nameof(PasswordTooShort), length);
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Describe(nameof(PasswordRequiresUniqueChars), uniqueChars);
    public override IdentityError PasswordRequiresNonAlphanumeric() => Describe(nameof(PasswordRequiresNonAlphanumeric));
    public override IdentityError PasswordRequiresDigit() => Describe(nameof(PasswordRequiresDigit));
    public override IdentityError PasswordRequiresLower() => Describe(nameof(PasswordRequiresLower));
    public override IdentityError PasswordRequiresUpper() => Describe(nameof(PasswordRequiresUpper));

    private IdentityError Describe(string code, params object[] arguments) => new()
    {
        Code = code,
        Description = localizer[$"Identity_{code}", arguments]
    };
}
