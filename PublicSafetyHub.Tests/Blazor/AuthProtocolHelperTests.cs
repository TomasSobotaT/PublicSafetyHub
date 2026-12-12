using System.Security.Claims;
using System.Text;
using PublicSafetyHub.Blazor.Auth;
using Xunit;

namespace PublicSafetyHub.Tests.Blazor;

public class AuthProtocolHelperTests
{
    [Fact]
    public void CreateCodeChallenge_ReturnsRfc7636S256Value()
    {
        var challenge = AuthProtocolHelper.CreateCodeChallenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk");

        Assert.Equal("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM", challenge);
    }

    [Fact]
    public void CreateRandomValue_ReturnsUniqueUrlSafeValues()
    {
        var first = AuthProtocolHelper.CreateRandomValue();
        var second = AuthProtocolHelper.CreateRandomValue();

        Assert.NotEqual(first, second);
        Assert.Equal(43, first.Length);
        Assert.DoesNotContain(first, character => character is '+' or '/' or '=');
    }

    [Fact]
    public void CreatePrincipal_ExpandsRoleArrayIntoSeparateClaims()
    {
        var principal = AuthProtocolHelper.CreatePrincipal(CreateToken("""{"sub":"5","role":["Editor","Admin"],"nonce":"n"}"""), "user@example.cz");

        Assert.True(principal.Identity!.IsAuthenticated);
        Assert.Equal("user@example.cz", principal.Identity.Name);
        Assert.Equal("5", principal.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        Assert.True(principal.IsInRole("Editor"));
        Assert.True(principal.IsInRole("Admin"));
        Assert.Equal(2, principal.FindAll(ClaimTypes.Role).Count());
    }

    [Fact]
    public void CreatePrincipal_HandlesSingleRoleAndNoRoles()
    {
        var single = AuthProtocolHelper.CreatePrincipal(CreateToken("""{"sub":"5","role":"Admin"}"""), null);
        var none = AuthProtocolHelper.CreatePrincipal(CreateToken("""{"sub":"5"}"""), null);

        Assert.True(single.IsInRole("Admin"));
        Assert.Single(single.FindAll(ClaimTypes.Role));
        Assert.Empty(none.FindAll(ClaimTypes.Role));
    }

    [Fact]
    public void ReadJwtPayload_RejectsInvalidToken()
    {
        Assert.Throws<FormatException>(() => AuthProtocolHelper.ReadJwtPayload("invalid"));
    }

    private static string CreateToken(string payload) =>
        $"e30.{AuthProtocolHelper.Base64UrlEncode(Encoding.UTF8.GetBytes(payload))}.signature";
}
