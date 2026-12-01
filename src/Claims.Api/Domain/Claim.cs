namespace Claims.Api.Domain;

public class Claim
{
    public Guid Id { get; set; }
    public string ClaimNumber { get; set; } = "";
    public Guid PolicyId { get; set; }
    public Policy Policy { get; set; } = null!;
    public Guid ClaimantId { get; set; }
    public User Claimant { get; set; } = null!;
    public Guid? AssignedOfficerId { get; set; }
    public User? AssignedOfficer { get; set; }
    public InsuranceType Type { get; set; }
    public DateOnly IncidentDate { get; set; }
    public string Location { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal EstimatedAmount { get; set; }
    public decimal ReserveAmount { get; set; }
    public decimal? SettledAmount { get; set; }
    public string? RejectionReason { get; set; }
    public ClaimStatus Status { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public uint Version { get; set; }
    public List<InfoRequest> InfoRequests { get; set; } = [];
    public List<ClaimStatusChange> StatusChanges { get; set; } = [];
}
