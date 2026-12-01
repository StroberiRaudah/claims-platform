using System.Collections.Concurrent;
using Claims.Api.Events;

namespace Claims.Api.Tests;

public class FakeEventPublisher : IEventPublisher
{
    private readonly ConcurrentQueue<ClaimEvent> published = new();

    public IReadOnlyList<ClaimEvent> Published => published.ToList();

    public Task PublishAsync(ClaimEvent claimEvent)
    {
        published.Enqueue(claimEvent);
        return Task.CompletedTask;
    }
}
