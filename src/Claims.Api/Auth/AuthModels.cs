using System.ComponentModel.DataAnnotations;

namespace Claims.Api.Auth;

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record UserResponse(Guid Id, string FullName, string Email, string Role);

public record LoginResponse(string Token, DateTime ExpiresAt, UserResponse User);
