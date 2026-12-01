using Claims.Api.Events;
using Microsoft.Extensions.DependencyInjection;

namespace Claims.Api.Tests;

public class InProcessEventPublisher(IServiceScopeFactory scopeFactory) : IEventPublisher
{
    public async Task PublishAsync(ClaimEvent claimEvent)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ClaimEventHandler>().HandleAsync(claimEvent);
    }
}
