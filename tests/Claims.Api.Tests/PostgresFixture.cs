using Claims.Api.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Claims.Api.Tests;

public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:17").Build();

    public Guid ClaimantId { get; private set; }
    public Guid OtherClaimantId { get; private set; }
    public Guid OfficerId { get; private set; }
    public Guid OtherOfficerId { get; private set; }
    public Guid ClaimantMotorPolicyId { get; private set; }

    public ClaimsDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ClaimsDbContext>().UseNpgsql(container.GetConnectionString()).Options);

    public async Task InitializeAsync()
    {
        await container.StartAsync();

        await using var db = CreateContext();
        await db.Database.MigrateAsync();
        await DbSeeder.SeedAsync(db);

        ClaimantId = await UserIdAsync(db, "claimant@demo.local");
        OtherClaimantId = await UserIdAsync(db, "claimant2@demo.local");
        OfficerId = await UserIdAsync(db, "officer@demo.local");
        OtherOfficerId = await UserIdAsync(db, "officer2@demo.local");
        ClaimantMotorPolicyId = (await db.Policies.SingleAsync(p => p.PolicyNumber == "POL-MY-M-0001")).Id;
    }

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    private static async Task<Guid> UserIdAsync(ClaimsDbContext db, string email) =>
        (await db.Users.SingleAsync(u => u.Email == email)).Id;
}
