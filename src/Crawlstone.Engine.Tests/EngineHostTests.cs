using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape.Endpoints;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests;

// What any host gets from AddCrawlstoneEngine and MapCrawlstoneEngine, without the dashboard
public class EngineHostTests(AppFixture fixture) : TestBase(fixture), IClassFixture<AppFixture>
{
    private const string ProblemJson = "application/problem+json";

    private ApiKeyTestData Key => Data.Of<ApiKeyTestData>();

    private ScrapingTestData Scraping => Data.Of<ScrapingTestData>();

    [Fact]
    public async Task Given_No_Setting_Of_A_Sign_In_The_Key_Is_The_Only_Scheme()
    {
        // Act
        var configuration = Host.Services.GetRequiredService<IConfiguration>();
        var schemes = await Host.Services.GetRequiredService<IAuthenticationSchemeProvider>().GetAllSchemesAsync();

        // Assert
        schemes.Select(scheme => scheme.Name).Should().Equal(AuthenticationSchemes.ApiKey);
        configuration.GetSection("Oidc").Exists().Should().BeFalse();
    }

    [Fact]
    public void Given_A_Validator_Of_The_Engine_The_Host_Resolves_It_Once()
    {
        // Arrange
        var validators =
            from type in typeof(EngineConfiguration).Assembly.GetTypes()
            where !type.IsAbstract
            from service in type.GetInterfaces()
            where service.IsGenericType && service.GetGenericTypeDefinition() == typeof(IValidator<>)
            select (Service: service, Type: type);

        // Act & Assert
        validators.Should().NotBeEmpty();
        foreach (var (service, type) in validators)
        {
            var resolved = Host.Services.GetServices(service).Select(validator => validator!.GetType());
            resolved.Should().Equal(type);
        }
    }

    [Fact]
    public async Task Given_A_Key_A_Scrape_Answers_The_Page()
    {
        // Arrange
        var issued = await IssueAsync();
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(Scraping.Page));

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Json(new { url = site.Url("/") }).ToUrl(PostScrapeEndpoint.Route);
            scenario.WithBearer(issued.Secret);
        });

        // Assert
        var page = await result.ReadAsTextAsync();
        page.Should().Contain(Scraping.Text);
    }

    [Fact]
    public async Task Given_No_Key_A_Scrape_Answers_401()
    {
        // Arrange
        var site = Fixture.Site.NewHost();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Post.Json(new { url = site.Url("/") }).ToUrl(PostScrapeEndpoint.Route);
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        site.Requests.Should().BeEmpty();
        result.Context.Response.ContentType.Should().StartWith(ProblemJson);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/jobs")]
    [InlineData("/_blazor")]
    [InlineData("/no-such-page")]
    [InlineData("/api/v1/no-such-route")]
    public async Task Given_No_Key_Any_Other_Path_Answers_401_As_Problem_Json(string url)
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.StatusCodeShouldBe(401);
        });

        // Assert
        result.Context.Response.Headers.Location.Should().BeEmpty();
        result.Context.Response.ContentType.Should().StartWith(ProblemJson);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/jobs")]
    [InlineData("/_blazor")]
    [InlineData("/no-such-page")]
    [InlineData("/api/v1/no-such-route")]
    public async Task Given_A_Key_Any_Other_Path_Is_Not_Found_As_Problem_Json(string url)
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.WithBearer(issued.Secret);
            scenario.StatusCodeShouldBe(404);
        });

        // Assert
        result.Context.Response.Headers.Location.Should().BeEmpty();
        result.Context.Response.ContentType.Should().StartWith(ProblemJson);
    }

    [Theory]
    [InlineData("/test/problem/NotCached", 404, "not_cached")]
    [InlineData("/test/problem/LockdownMiss", 404, "lockdown_miss")]
    [InlineData("/test/failure", 500, "internal")]
    public async Task Given_A_Path_Outside_The_Api_That_Throws_The_Answer_Is_Problem_Json(
        string url, int statusCode, string code)
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(url);
            scenario.WithBearer(issued.Secret);
            scenario.StatusCodeShouldBe(statusCode);
        });

        // Assert
        var problem = await result.ReadAsTextAsync();
        problem.Should().Contain($"\"code\":\"{code}\"");
        result.Context.Response.ContentType.Should().StartWith(ProblemJson);
    }

    private Task<IssuedApiKey> IssueAsync()
    {
        var member = new Caller(CallerKind.User, null, Key.Member);

        return Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey(Key.Name), member, Ct);
    }
}
