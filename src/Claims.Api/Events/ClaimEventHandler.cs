using Claims.Api.Data;
using Claims.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Claims.Api.Events;

public class ClaimEventHandler(ClaimsDbContext db, TimeProvider clock)
{
    public async Task<bool> HandleAsync(ClaimEvent claimEvent)
    {
        if (await db.ProcessedEvents.AnyAsync(p => p.EventId == claimEvent.EventId))
        {
            return false;
        }

        var message = MessageFor(claimEvent);
        var now = clock.GetUtcNow();

        foreach (var userId in await RecipientsAsync(claimEvent))
        {
            db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ClaimId = claimEvent.ClaimId,
                Message = message,
                CreatedAt = now
            });
        }

        db.ProcessedEvents.Add(new ProcessedEvent { EventId = claimEvent.EventId, ProcessedAt = now });

        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    public static string MessageFor(ClaimEvent claimEvent) => claimEvent.Type switch
    {
        ClaimEventType.ClaimSubmitted => $"New claim {claimEvent.ClaimNumber} is waiting in the queue.",
        ClaimEventType.ClaimAssigned => $"Your claim {claimEvent.ClaimNumber} is now under review.",
        ClaimEventType.InfoRequested => $"More information is needed for claim {claimEvent.ClaimNumber}.",
        ClaimEventType.InfoProvided => $"The claimant responded on claim {claimEvent.ClaimNumber}.",
        ClaimEventType.ClaimSettled => $"Your claim {claimEvent.ClaimNumber} has been settled.",
        ClaimEventType.ClaimRejected => $"Your claim {claimEvent.ClaimNumber} was rejected.",
        _ => throw new ArgumentOutOfRangeException(nameof(claimEvent), claimEvent.Type, "Unknown claim event type.")
    };

    private async Task<IReadOnlyList<Guid>> RecipientsAsync(ClaimEvent claimEvent)
    {
        if (claimEvent.Type == ClaimEventType.ClaimSubmitted)
        {
            return await db.Users.Where(u => u.Role == UserRole.Officer).Select(u => u.Id).ToListAsync();
        }

        if (claimEvent.Type == ClaimEventType.InfoProvided)
        {
            return claimEvent.OfficerId is { } officerId ? [officerId] : [];
        }

        return [claimEvent.ClaimantId];
    }
}
