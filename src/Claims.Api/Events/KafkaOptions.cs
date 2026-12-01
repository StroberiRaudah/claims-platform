namespace Claims.Api.Events;

public class KafkaOptions
{
    public string BootstrapServers { get; set; } = "";
    public string Topic { get; set; } = "claims.events";
    public string ConsumerGroup { get; set; } = "claims-notifications";
    public bool ConsumerEnabled { get; set; } = true;
}
