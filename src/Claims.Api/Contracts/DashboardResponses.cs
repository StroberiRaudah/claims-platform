namespace Claims.Api.Contracts;

public record ExposureResponse(IReadOnlyList<CurrencyExposure> ByCurrency);

public record CurrencyExposure(
    string Currency,
    decimal TotalReserve,
    int OutstandingClaims,
    IReadOnlyList<ExposureBreakdown> ByStatus,
    IReadOnlyList<ExposureBreakdown> ByType);

public record ExposureBreakdown(string Name, decimal TotalReserve, int Claims);

public record WorkloadResponse(IReadOnlyList<OfficerWorkload> Officers, int UnassignedClaims);

public record OfficerWorkload(
    Guid OfficerId,
    string OfficerName,
    int UnderReview,
    int InfoRequested,
    int OpenClaims,
    int DecidedLast30Days,
    double? AverageDaysToDecision);
