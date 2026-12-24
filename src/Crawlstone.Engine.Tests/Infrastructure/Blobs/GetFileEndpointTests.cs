using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Tests.Infrastructure.Blobs.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Infrastructure.Blobs;

[Collection(nameof(AppTestCollection))]
public class GetFileEndpointTests(AppFixture fixture) : TestBase(fixture)
{
    private BlobTestData Blobs => Data.Of<BlobTestData>();

    [Theory]
    [InlineData("image/png", "inline")]
    [InlineData("image/jpeg", "inline")]
    [InlineData("image/svg+xml", "attachment")]
    [InlineData("text/html", "attachment")]
    [InlineData("application/pdf", "attachment")]
    public async Task Given_A_Content_Type_Only_A_Raster_Image_Is_Shown_In_Place(string contentType, string shown)
    {
        // Arrange
        var token = await SaveAsync(contentType);

        // Act
        var result = await Host.Scenario(scenario => scenario.Get.Url(GetFileEndpoint.PathOf(token)));

        // Assert
        result.Context.Response.Headers.ContentDisposition.ToString().Should().Be(shown);
    }

    [Fact]
    public async Task Answers_The_Content_With_Headers_That_Keep_It_Harmless()
    {
        // Arrange
        var token = await SaveAsync("text/html; charset=utf-8");

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetFileEndpoint.PathOf(token));
            scenario.StatusCodeShouldBeOk();
        });

        // Assert
        var response = result.Context.Response;
        var content = await result.ReadAsTextAsync();

        response.ContentType.Should().Be("text/html; charset=utf-8");
        response.ContentLength.Should().Be(Blobs.Page.Length);
        response.Headers.CacheControl.ToString().Should().Be("private");
        response.Headers.XContentTypeOptions.ToString().Should().Be("nosniff");
        response.Headers.ContentSecurityPolicy.ToString().Should().Be("default-src 'none'; sandbox");
        content.Length.Should().Be(Blobs.Page.Length);
    }

    [Theory]
    [InlineData("not a type")]
    [InlineData("text/plain; name=\"é\"")]
    [InlineData("text/plain\r\nSet-Cookie: a=b")]
    public async Task Given_A_Content_Type_That_Cannot_Be_Sent_It_Is_Served_As_Bytes(string contentType)
    {
        // Arrange
        var token = await SaveAsync(contentType);

        // Act
        var result = await Host.Scenario(scenario => scenario.Get.Url(GetFileEndpoint.PathOf(token)));

        // Assert
        result.Context.Response.ContentType.Should().Be("application/octet-stream");
    }

    [Fact]
    public async Task Given_A_Slow_Client_The_Database_Is_Done_Before_It_Has_Read_Anything()
    {
        // Arrange
        var body = new HeldBody();
        var token = await SaveAsync("image/png");
        var context = new DefaultHttpContext { RequestServices = Host.Services };
        context.Response.Body = body;
        var blobs = new WatchedBlobStore(Host.Services.GetRequiredService<IBlobStore>());
        var answer = await GetFileEndpoint.Get(token, blobs, context, Fixture.Clock, Ct);

        // Act
        var sending = answer.ExecuteAsync(context);
        await body.Asked.WaitAsync(Ct);
        var isClosed = blobs.IsClosed;
        body.Open();
        await sending;

        // Assert
        isClosed.Should().BeTrue();
        body.Length.Should().Be(Blobs.Page.Length);
    }

    [Fact]
    public async Task Given_A_Client_That_Takes_Forever_Its_Connection_Is_Broken_Off()
    {
        // Arrange
        var body = new HeldBody();
        var clock = new FakeTimeProvider();
        var token = await SaveAsync("image/png");
        var aborting = new AbortRecorder();
        var context = new DefaultHttpContext { RequestServices = Host.Services };
        context.Features.Set<IHttpRequestLifetimeFeature>(aborting);
        context.Response.Body = body;
        var blobs = Host.Services.GetRequiredService<IBlobStore>();
        var answer = await GetFileEndpoint.Get(token, blobs, context, clock, Ct);

        // Act
        var sending = answer.ExecuteAsync(context);
        await body.Asked.WaitAsync(Ct);
        clock.Advance(GetFileEndpoint.LongestDownload);
        await sending;

        // Assert
        aborting.IsAborted.Should().BeTrue();
    }

    [Fact]
    public async Task Given_An_Unknown_Token_Problem_Json_Says_Not_Found()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetFileEndpoint.PathOf("nothing"));
            scenario.StatusCodeShouldBe(404);
        });

        // Assert
        var problem = await result.ReadAsTextAsync();
        result.Context.Response.ContentType.Should().StartWith("application/problem+json");
        problem.Should().Contain("\"code\":\"not_found\"");
    }

    private async Task<string> SaveAsync(string contentType)
    {
        await using var session = NewSession();
        using var content = new MemoryStream(Blobs.Page);
        var expiresAt = Fixture.Clock.GetUtcNow().AddDays(1);

        var token = await Host.Services
            .GetRequiredService<IBlobStore>()
            .SaveAsync(session, content, contentType, expiresAt, Ct);

        await session.SaveChangesAsync(Ct);

        return token;
    }
}
