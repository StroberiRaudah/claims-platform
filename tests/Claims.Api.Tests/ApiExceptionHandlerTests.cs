using Claims.Api.Errors;
using Claims.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Tests;

public class ApiExceptionHandlerTests
{
    public static TheoryData<Exception, int> MappedExceptions() => new()
    {
        { new ClaimRuleViolationException("Settle is not allowed when the claim is Rejected."), StatusCodes.Status409Conflict },
        { new DbUpdateConcurrencyException("Row changed."), StatusCodes.Status409Conflict },
        { new ClaimNotFoundException("Claim not found."), StatusCodes.Status404NotFound },
        { new ClaimForbiddenException("Only the assigned officer can do this."), StatusCodes.Status403Forbidden }
    };

    [Theory]
    [MemberData(nameof(MappedExceptions))]
    public async Task Maps_claim_exceptions_to_status_codes(Exception exception, int expectedStatusCode)
    {
        var httpContext = new DefaultHttpContext { Response = { Body = new MemoryStream() } };

        var handled = await new ApiExceptionHandler().TryHandleAsync(httpContext, exception, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(expectedStatusCode, httpContext.Response.StatusCode);
        Assert.Equal("application/problem+json", httpContext.Response.ContentType);
    }

    [Fact]
    public async Task Leaves_unknown_exceptions_to_the_default_500_handler()
    {
        var httpContext = new DefaultHttpContext();

        var handled = await new ApiExceptionHandler().TryHandleAsync(httpContext, new InvalidOperationException(), CancellationToken.None);

        Assert.False(handled);
    }
}
