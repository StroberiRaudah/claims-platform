using Claims.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Data;

public static class DbSeeder
{
    public const string DemoPassword = "Demo@123";

    public static async Task SeedAsync(ClaimsDbContext db)
    {
        if (await db.Users.AnyAsync())
        {
            return;
        }

        var hasher = new PasswordHasher<User>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        User CreateUser(string fullName, string email, UserRole role)
        {
            var user = new User { Id = Guid.NewGuid(), FullName = fullName, Email = email, Role = role };
            user.PasswordHash = hasher.HashPassword(user, DemoPassword);
            return user;
        }

        Policy CreatePolicy(string number, User holder, InsuranceType type, string market, string currency, decimal coverageLimit) => new()
        {
            Id = Guid.NewGuid(),
            PolicyNumber = number,
            Holder = holder,
            Type = type,
            Market = market,
            Currency = currency,
            CoverageLimit = coverageLimit,
            StartDate = today.AddMonths(-6),
            EndDate = today.AddMonths(18)
        };

        var amir = CreateUser("Amir Hassan", "claimant@demo.local", UserRole.Claimant);
        var mei = CreateUser("Tan Mei Ling", "claimant2@demo.local", UserRole.Claimant);
        var sarah = CreateUser("Sarah Lim", "officer@demo.local", UserRole.Officer);
        var daniel = CreateUser("Daniel Wong", "officer2@demo.local", UserRole.Officer);

        db.Users.AddRange(amir, mei, sarah, daniel);
        db.Policies.AddRange(
            CreatePolicy("POL-MY-M-0001", amir, InsuranceType.Motor, "MY", "MYR", 60000m),
            CreatePolicy("POL-MY-P-0002", amir, InsuranceType.Property, "MY", "MYR", 400000m),
            CreatePolicy("POL-SG-M-0003", mei, InsuranceType.Motor, "SG", "SGD", 50000m));

        await db.SaveChangesAsync();
    }
}
