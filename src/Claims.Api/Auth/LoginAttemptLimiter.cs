using Microsoft.Extensions.Caching.Memory;

namespace Claims.Api.Auth;

public class LoginAttemptLimiter(IMemoryCache cache, TimeProvider clock)
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public bool IsBlocked(string email, string ipAddress) =>
        CurrentWindow(Key(email, ipAddress)) is { Failures: >= MaxFailedAttempts };

    public void RecordFailure(string email, string ipAddress)
    {
        var key = Key(email, ipAddress);
        var window = CurrentWindow(key) ?? new FailedLoginWindow(0, clock.GetUtcNow() + Window);
        cache.Set(key, window with { Failures = window.Failures + 1 }, window.ExpiresAt);
    }

    public void Reset(string email, string ipAddress) => cache.Remove(Key(email, ipAddress));

    private FailedLoginWindow? CurrentWindow(string key) =>
        cache.TryGetValue(key, out FailedLoginWindow? window) && window!.ExpiresAt > clock.GetUtcNow()
            ? window
            : null;

    private static string Key(string email, string ipAddress) => $"login-failures:{email}:{ipAddress}";

    private record FailedLoginWindow(int Failures, DateTimeOffset ExpiresAt);
}
