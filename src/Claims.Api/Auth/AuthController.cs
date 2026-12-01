using Claims.Api.Data;
using Claims.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Auth;

[ApiController]
[Route("api/auth")]
public class AuthController(
    ClaimsDbContext db,
    TokenService tokenService,
    IPasswordHasher<User> passwordHasher,
    LoginAttemptLimiter loginAttemptLimiter) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        if (loginAttemptLimiter.IsBlocked(email, ipAddress))
        {
            return Problem(title: "Too many failed login attempts. Try again in a minute.", statusCode: StatusCodes.Status429TooManyRequests);
        }

        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email);

        if (user is null || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            loginAttemptLimiter.RecordFailure(email, ipAddress);
            return Problem(title: "Invalid email or password.", statusCode: StatusCodes.Status401Unauthorized);
        }

        loginAttemptLimiter.Reset(email, ipAddress);
        var (token, expiresAt) = tokenService.CreateToken(user);
        return new LoginResponse(token, expiresAt, ToResponse(user));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me()
    {
        var user = await db.Users.FindAsync(User.GetUserId());
        return user is null ? Unauthorized() : ToResponse(user);
    }

    private static UserResponse ToResponse(User user) =>
        new(user.Id, user.FullName, user.Email, user.Role.ToString());
}
