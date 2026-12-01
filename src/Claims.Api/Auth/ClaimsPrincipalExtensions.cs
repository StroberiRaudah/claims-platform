using System.Security.Claims;
using Claims.Api.Domain;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Claims.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    public static UserRole GetRole(this ClaimsPrincipal principal) =>
        Enum.Parse<UserRole>(principal.FindFirstValue(TokenService.RoleClaim)!);
}
