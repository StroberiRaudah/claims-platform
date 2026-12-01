namespace Claims.Api.Events;

public interface IEventPublisher
{
    Task PublishAsync(ClaimEvent claimEvent);
}
