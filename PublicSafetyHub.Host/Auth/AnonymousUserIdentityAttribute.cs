namespace PublicSafetyHub.Host.Auth;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AnonymousUserIdentityAttribute : Attribute
{
}
