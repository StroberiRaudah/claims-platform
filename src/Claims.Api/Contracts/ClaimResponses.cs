using Claims.Api.Domain;

namespace Claims.Api.Contracts;

public record PolicyResponse(
    Guid Id,
    string PolicyNumber,
    InsuranceType Type,
    string Market,
    string Currency,
    decimal CoverageLimit,
    DateOnly StartDate,
    DateOnly EndDate);

public record ClaimSummaryResponse(
    Guid Id,
    string ClaimNumber,
    InsuranceType Type,
    ClaimStatus Status,
    string PolicyNumber,
    string ClaimantName,
    string? AssignedOfficerName,
    DateOnly IncidentDate,
    decimal EstimatedAmount,
    decimal? ReserveAmount,
    string Currency,
    DateTimeOffset SubmittedAt,
    DateTimeOffset UpdatedAt);

public record ClaimDetailResponse(
    Guid Id,
    string ClaimNumber,
    InsuranceType Type,
    ClaimStatus Status,
    PolicyResponse Policy,
    string ClaimantName,
    string? AssignedOfficerName,
    DateOnly IncidentDate,
    string Location,
    string Description,
    decimal EstimatedAmount,
    decimal? ReserveAmount,
    decimal? SettledAmount,
    string? RejectionReason,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? DecidedAt,
    IReadOnlyList<InfoRequestResponse> InfoRequests,
    IReadOnlyList<StatusChangeResponse> Timeline,
    IReadOnlyList<string> AllowedActions);

public record InfoRequestResponse(
    Guid Id,
    string Question,
    string RequestedByName,
    DateTimeOffset RequestedAt,
    string? Response,
    DateTimeOffset? RespondedAt);

public record StatusChangeResponse(
    ClaimStatus? FromStatus,
    ClaimStatus ToStatus,
    string ActorName,
    string? Note,
    DateTimeOffset ChangedAt);
