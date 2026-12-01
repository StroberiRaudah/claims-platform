using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace Claims.Api.Events;

public sealed class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly IProducer<string, string> producer;
    private readonly string topic;
    private readonly ILogger<KafkaEventPublisher> logger;

    public KafkaEventPublisher(IOptions<KafkaOptions> options, ILogger<KafkaEventPublisher> logger)
    {
        var config = new ProducerConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            Acks = Acks.All,
            EnableIdempotence = true,
            MessageTimeoutMs = 5000
        };

        producer = new ProducerBuilder<string, string>(config).Build();
        topic = options.Value.Topic;
        this.logger = logger;
    }

    public async Task PublishAsync(ClaimEvent claimEvent)
    {
        try
        {
            await producer.ProduceAsync(topic, new Message<string, string>
            {
                Key = claimEvent.ClaimId.ToString(),
                Value = claimEvent.ToJson()
            });
        }
        catch (ProduceException<string, string> exception)
        {
            logger.LogError(exception, "Could not publish {EventType} {EventId} for claim {ClaimId}",
                claimEvent.Type, claimEvent.EventId, claimEvent.ClaimId);
        }
    }

    public void Dispose()
    {
        producer.Flush(TimeSpan.FromSeconds(5));
        producer.Dispose();
    }
}
