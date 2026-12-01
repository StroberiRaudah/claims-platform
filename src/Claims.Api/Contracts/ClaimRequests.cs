using System.ComponentModel.DataAnnotations;
using Claims.Api.Domain;

namespace Claims.Api.Contracts;

public class SubmitClaimRequest
{
    [Required]
    public Guid? PolicyId { get; init; }

    [Required]
    public DateOnly? IncidentDate { get; init; }

    [Required, StringLength(200, MinimumLength = 3)]
    public string Location { get; init; } = "";

    [Required, StringLength(2000, MinimumLength = 10)]
    public string Description { get; init; } = "";

    [Required, Range(0.01, 100_000_000)]
    public decimal? EstimatedAmount { get; init; }
}

public class RespondToInfoRequest
{
    [Required, StringLength(2000, MinimumLength = 1)]
    public string Response { get; init; } = "";
}

public class RequestInfoRequest
{
    [Required, StringLength(1000, MinimumLength = 5)]
    public string Question { get; init; } = "";
}

public class SetReserveRequest
{
    [Required, Range(0.01, 100_000_000)]
    public decimal? Amount { get; init; }
}

public class SettleClaimRequest
{
    [Required, Range(0.01, 100_000_000)]
    public decimal? Amount { get; init; }
}

public class RejectClaimRequest
{
    [Required, StringLength(1000, MinimumLength = 5)]
    public string Reason { get; init; } = "";
}

public class ClaimQueueFilter
{
    public ClaimStatus? Status { get; init; }
    public InsuranceType? Type { get; init; }
    public bool AssignedToMe { get; init; }
}
