using Claims.Api.Auth;
using Claims.Api.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Claims.Api.Tests;

public class TokenServiceTests
{
    private readonly TokenService tokenService = new(Options.Create(new JwtOptions
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        Key = "test-signing-key-that-is-at-least-32-bytes-long",
        ExpiryMinutes = 30
    }));

    [Fact]
    public void Token_contains_user_id_and_role()
    {
        var officer = new User { Id = Guid.NewGuid(), FullName = "Test Officer", Email = "officer@test.local", Role = UserRole.Officer };

        var (token, _) = tokenService.CreateToken(officer);
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);

        Assert.Equal(officer.Id.ToString(), jwt.Subject);
        Assert.Equal("Officer", jwt.GetClaim(TokenService.RoleClaim).Value);
        Assert.Equal("test-issuer", jwt.Issuer);
    }

    [Fact]
    public void Token_expires_after_configured_minutes()
    {
        var claimant = new User { Id = Guid.NewGuid(), FullName = "Test Claimant", Email = "claimant@test.local", Role = UserRole.Claimant };

        var (_, expiresAt) = tokenService.CreateToken(claimant);

        Assert.InRange(expiresAt, DateTime.UtcNow.AddMinutes(29), DateTime.UtcNow.AddMinutes(31));
    }
}
