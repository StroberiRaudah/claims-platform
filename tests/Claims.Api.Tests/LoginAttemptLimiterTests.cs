using Claims.Api.Auth;
using Microsoft.Extensions.Caching.Memory;

namespace Claims.Api.Tests;

public class LoginAttemptLimiterTests
{
    private const string Email = "claimant@demo.local";
    private const string IpAddress = "10.0.0.1";

    private readonly ManualClock clock = new(DateTimeOffset.UtcNow);
    private readonly LoginAttemptLimiter limiter;

    public LoginAttemptLimiterTests()
    {
        limiter = new LoginAttemptLimiter(new MemoryCache(new MemoryCacheOptions()), clock);
    }

    [Fact]
    public void Blocks_after_five_failed_attempts()
    {
        RecordFailures(4);
        Assert.False(limiter.IsBlocked(Email, IpAddress));

        RecordFailures(1);
        Assert.True(limiter.IsBlocked(Email, IpAddress));
    }

    [Fact]
    public void Same_email_from_another_ip_is_not_blocked()
    {
        RecordFailures(5);

        Assert.False(limiter.IsBlocked(Email, "10.0.0.2"));
    }

    [Fact]
    public void Successful_login_resets_the_count()
    {
        RecordFailures(4);

        limiter.Reset(Email, IpAddress);
        RecordFailures(1);

        Assert.False(limiter.IsBlocked(Email, IpAddress));
    }

    [Fact]
    public void Unblocks_after_the_window_passes()
    {
        RecordFailures(5);

        clock.Advance(LoginAttemptLimiter.Window + TimeSpan.FromSeconds(1));

        Assert.False(limiter.IsBlocked(Email, IpAddress));
    }

    private void RecordFailures(int count)
    {
        for (var attempt = 0; attempt < count; attempt++)
        {
            limiter.RecordFailure(Email, IpAddress);
        }
    }

    private class ManualClock(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset now = start;

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan duration) => now += duration;
    }
}
