using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Tests.Features.ApiKeys.Support;

namespace Crawlstone.Tests.Features.ApiKeys;

public class ApiKeyAuthenticationTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    // {0} is a valid key, and RFC 9110 reads the scheme's name in any casing
    [Theory]
    [InlineData("bearer {0}")]
    [InlineData("BEARER {0}")]
    public async Task Given_The_Scheme_In_Another_Casing_The_Key_Is_Read(string format)
    {
        // Arrange
        var issued = await IssueAsync();
        var header = string.Format(format, issued.Secret.Reveal());

        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url(CallerEndpoints.Api);
            scenario.WithAuthorization(header);
            scenario.StatusCodeShouldBe(200);
        });
    }

    // {0} is a valid key, and nothing around it is trimmed
    [Theory]
    [InlineData("Bearer  {0}")]
    [InlineData("Bearer {0} x")]
    [InlineData("Basic {0}")]
    [InlineData("{0}")]
    [InlineData("Bearer")]
    [InlineData("Bearer ")]
    [InlineData("Bearer fc-0123456789abcdef0123456789abcdef")]
    [InlineData("Bearer crawlstone_0000000000000000000000000000000000000000000000000")]
    public async Task Given_No_Valid_Bearer_Header_It_Answers_401_And_Names_No_Reason(string format)
    {
        // Arrange
        var issued = await IssueAsync();
        var header = string.Format(format, issued.Secret.Reveal());

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(CallerEndpoints.Api);
            scenario.WithAuthorization(header);
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        var problem = await JsonOfAsync(result);
        problem.GetProperty("code").GetString().Should().Be("unauthorized");
        problem.GetProperty("detail").GetString().Should().StartWith("The API key is missing or not valid.");
        result.Context.Response.Headers.WWWAuthenticate.ToString().Should().Be("Bearer");
    }

    [Fact]
    public async Task Given_No_Key_The_Fake_Admin_Of_Development_Does_Not_Help()
    {
        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url(CallerEndpoints.Api);
            scenario.StatusCodeShouldBe(401);
        });
    }

    [Fact]
    public async Task Given_A_Well_Formed_Key_Nobody_Issued_It_Answers_401()
    {
        // Act
        var status = await StatusOfAsync(ApiKeySecret.Create());

        // Assert
        status.Should().Be(401);
    }

    [Fact]
    public async Task Given_A_Key_At_Its_End_It_Answers_401()
    {
        // Arrange
        var issued = await IssueAsync(IssueApiKey() with { ExpiresAt = Now.AddHours(1) });
        var before = await StatusOfAsync(issued.Secret);

        // Act
        Fixture.Clock.Advance(TimeSpan.FromHours(1));
        var after = await StatusOfAsync(issued.Secret);

        // Assert
        before.Should().Be(200);
        after.Should().Be(401);
    }

    [Fact]
    public async Task Given_X_Api_Key_On_The_Compat_Facade_It_Counts_For_Nothing()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(CallerEndpoints.CompatWithoutPolicy);
            scenario.WithKeyHeader(issued.Secret);
        });

        // Assert
        var caller = await JsonOfAsync(result);
        caller.GetProperty("kind").GetString().Should().Be("user");
    }
}
