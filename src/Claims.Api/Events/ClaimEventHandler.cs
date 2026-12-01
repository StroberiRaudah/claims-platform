using Claims.Api.Data;
using Claims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Events;

public class ClaimEventHandler(ClaimsDbContext db, TimeProvider clock)
{
    public async Task HandleAsync(ClaimEvent claimEvent)
    {
        var message = MessageFor(claimEvent);
        var createdAt = clock.GetUtcNow();

        foreach (var userId in await RecipientsAsync(claimEvent))
        {
            db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ClaimId = claimEvent.ClaimId,
                Message = message,
                CreatedAt = createdAt
            });
        }

        await db.SaveChangesAsync();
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
