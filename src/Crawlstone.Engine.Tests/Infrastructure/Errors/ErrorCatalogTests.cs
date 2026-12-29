using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Tests.Infrastructure.Errors;

// Every error code with its status on both APIs
public class ErrorCatalogTests : UnitTestBase
{
    [Theory]
    [InlineData(ErrorCode.InvalidRequest, "invalid_request", 400, 400)]
    [InlineData(ErrorCode.Unauthorized, "unauthorized", 401, 401)]
    [InlineData(ErrorCode.Forbidden, "forbidden", 403, 403)]
    [InlineData(ErrorCode.PaymentRequired, "payment_required", 402, 402)]
    [InlineData(ErrorCode.MethodNotAllowed, "method_not_allowed", 405, 405)]
    [InlineData(ErrorCode.BlockedAddress, "blocked_address", 400, 400)]
    [InlineData(ErrorCode.RobotsDenied, "robots_denied", 403, 403)]
    [InlineData(ErrorCode.NotFound, "not_found", 404, 404)]
    [InlineData(ErrorCode.Gone, "gone", 410, 410)]
    [InlineData(ErrorCode.NotCached, "not_cached", 404, 404)]
    [InlineData(ErrorCode.LockdownMiss, "lockdown_miss", 404, 404)]
    [InlineData(ErrorCode.IdempotencyConflict, "idempotency_conflict", 409, 400)]
    [InlineData(ErrorCode.Conflict, "conflict", 409, 409)]
    [InlineData(ErrorCode.Timeout, "timeout", 408, 408)]
    [InlineData(ErrorCode.TooLarge, "too_large", 413, 413)]
    [InlineData(ErrorCode.Unprocessable, "unprocessable", 422, 422)]
    [InlineData(ErrorCode.RateLimited, "rate_limited", 429, 429)]
    [InlineData(ErrorCode.DnsFailed, "dns_failed", 502, 422)]
    [InlineData(ErrorCode.ConnectionFailed, "connection_failed", 502, 422)]
    [InlineData(ErrorCode.TlsFailed, "tls_failed", 502, 422)]
    [InlineData(ErrorCode.LlmUnavailable, "llm_unavailable", 503, 503)]
    [InlineData(ErrorCode.SearchUnavailable, "search_unavailable", 503, 503)]
    [InlineData(ErrorCode.Unavailable, "unavailable", 503, 503)]
    [InlineData(ErrorCode.Internal, "internal", 500, 500)]
    public void Given_A_Code_It_Has_Its_Name_And_Statuses(ErrorCode code, string wire, int native, int compat)
    {
        // Act
        var mapping = ErrorCatalog.Of(code);

        // Assert
        mapping.Code.Should().Be(wire);
        mapping.NativeStatus.Should().Be(native);
        mapping.CompatStatus.Should().Be(compat);
    }

    [Theory]
    [InlineData(ErrorCode.NotCached, "SCRAPE_NO_CACHED_DATA")]
    [InlineData(ErrorCode.LockdownMiss, "SCRAPE_LOCKDOWN_CACHE_MISS")]
    [InlineData(ErrorCode.Timeout, "SCRAPE_TIMEOUT")]
    [InlineData(ErrorCode.DnsFailed, "SCRAPE_DNS_RESOLUTION_ERROR")]
    [InlineData(ErrorCode.TlsFailed, "SCRAPE_SSL_ERROR")]
    public void Given_A_Code_The_Sdk_Knows_Compat_Sends_It(ErrorCode code, string compat)
    {
        // Act
        var mapping = ErrorCatalog.Of(code);

        // Assert
        mapping.CompatCode.Should().Be(compat);
    }

    [Theory]
    [InlineData(false, 503)]
    [InlineData(true, 400)]
    public void Given_No_Provider_Compat_Answers_400_Instead_Of_503(bool notConfigured, int status)
    {
        // Arrange
        var error = new CrawlstoneError(ErrorCode.SearchUnavailable, "No search") { NotConfigured = notConfigured };

        // Act
        var compat = ErrorCatalog.CompatStatusOf(error);

        // Assert
        compat.Should().Be(status);
    }

    [Fact]
    public void Every_Code_Has_A_Row()
    {
        // Act
        var names = Enum.GetValues<ErrorCode>()
            .Select(code => ErrorCatalog.Of(code).Code)
            .ToList();

        // Assert
        names.Should().OnlyHaveUniqueItems();
    }
}
