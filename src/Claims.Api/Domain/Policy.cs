namespace Claims.Api.Domain;

public class Policy
{
    public Guid Id { get; set; }
    public string PolicyNumber { get; set; } = "";
    public Guid HolderId { get; set; }
    public User Holder { get; set; } = null!;
    public InsuranceType Type { get; set; }
    public string Market { get; set; } = "";
    public string Currency { get; set; } = "";
    public decimal CoverageLimit { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
}
