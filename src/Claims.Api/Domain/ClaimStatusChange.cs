namespace Claims.Api.Domain;

public class ClaimStatusChange
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public Claim Claim { get; set; } = null!;
    public ClaimStatus? FromStatus { get; set; }
    public ClaimStatus ToStatus { get; set; }
    public Guid ActorId { get; set; }
    public User Actor { get; set; } = null!;
    public string? Note { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
}
