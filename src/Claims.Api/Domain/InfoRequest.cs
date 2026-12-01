namespace Claims.Api.Domain;

public class InfoRequest
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public Claim Claim { get; set; } = null!;
    public Guid RequestedById { get; set; }
    public User RequestedBy { get; set; } = null!;
    public string Question { get; set; } = "";
    public DateTimeOffset RequestedAt { get; set; }
    public string? Response { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
}
