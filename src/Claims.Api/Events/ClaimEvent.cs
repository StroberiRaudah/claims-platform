using System.Text.Json;
using System.Text.Json.Serialization;

namespace Claims.Api.Events;

public enum ClaimEventType
{
    ClaimSubmitted,
    ClaimAssigned,
    InfoRequested,
    InfoProvided,
    ClaimSettled,
    ClaimRejected
}

public record ClaimEvent(
    Guid EventId,
    ClaimEventType Type,
    Guid ClaimId,
    string ClaimNumber,
    Guid ClaimantId,
    Guid? OfficerId,
    DateTimeOffset OccurredAt)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static ClaimEvent FromJson(string json) => JsonSerializer.Deserialize<ClaimEvent>(json, Json)!;
}
