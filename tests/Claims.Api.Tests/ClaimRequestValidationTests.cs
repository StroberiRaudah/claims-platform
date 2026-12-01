using System.ComponentModel.DataAnnotations;
using Claims.Api.Contracts;

namespace Claims.Api.Tests;

public class ClaimRequestValidationTests
{
    private static SubmitClaimRequest ValidSubmit() => new()
    {
        PolicyId = Guid.NewGuid(),
        IncidentDate = new DateOnly(2026, 11, 20),
        Location = "Jalan Ampang, Kuala Lumpur",
        Description = "Rear-ended at a traffic light, bumper damaged.",
        EstimatedAmount = 3500m
    };

    [Fact]
    public void Valid_submit_request_has_no_errors()
    {
        Assert.Empty(Validate(ValidSubmit()));
    }

    [Fact]
    public void Submit_without_policy_fails_on_policy_id()
    {
        var request = new SubmitClaimRequest
        {
            IncidentDate = new DateOnly(2026, 11, 20),
            Location = "Jalan Ampang",
            Description = "Rear-ended at a traffic light.",
            EstimatedAmount = 3500m
        };

        Assert.Contains(Validate(request), e => e.MemberNames.Contains(nameof(SubmitClaimRequest.PolicyId)));
    }

    [Fact]
    public void Submit_with_zero_estimate_fails()
    {
        var request = new SubmitClaimRequest
        {
            PolicyId = Guid.NewGuid(),
            IncidentDate = new DateOnly(2026, 11, 20),
            Location = "Jalan Ampang",
            Description = "Rear-ended at a traffic light.",
            EstimatedAmount = 0m
        };

        Assert.Contains(Validate(request), e => e.MemberNames.Contains(nameof(SubmitClaimRequest.EstimatedAmount)));
    }

    [Fact]
    public void Settle_with_zero_amount_fails()
    {
        Assert.NotEmpty(Validate(new SettleClaimRequest { Amount = 0m }));
    }

    [Fact]
    public void Reject_without_reason_fails()
    {
        Assert.NotEmpty(Validate(new RejectClaimRequest { Reason = "" }));
    }

    private static List<ValidationResult> Validate(object request)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), errors, validateAllProperties: true);
        return errors;
    }
}
