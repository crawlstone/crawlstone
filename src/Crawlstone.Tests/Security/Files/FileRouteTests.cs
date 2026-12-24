using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Tests.Infrastructure.Authentication.Support;
using Crawlstone.Tests.Infrastructure.Blobs.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Security.Files;

// The token is all that keeps a file, so nothing but exactly it may open one
[Collection(nameof(ProductionTestCollection))]
public class FileRouteTests(ProductionFixture fixture) : TestBase(fixture)
{
    private static readonly TimeSpan Life = TimeSpan.FromDays(1);

    private BlobTestData Blobs => Data.Of<BlobTestData>();

    [Fact]
    public async Task Given_Its_Token_Alone_A_File_Opens()
    {
        // Arrange
        var token = await SaveAsync(Life);

        // Act & Assert
        await ShouldAnswerAsync(token, 200);
    }

    [Fact]
    public async Task Given_An_Expired_Token_It_Is_Not_Found()
    {
        // Arrange
        var token = await SaveAsync(TimeSpan.Zero);

        // Act & Assert
        await ShouldAnswerAsync(token, 404);
    }

    [Theory]
    [InlineData("{0}x")]
    [InlineData("x{0}")]
    [InlineData("{0}%20")]
    [InlineData("{0}%2F")]
    [InlineData("%25")]
    [InlineData("_")]
    [InlineData("*")]
    [InlineData("'%20or%20'1'='1")]
    [InlineData("..%2F..%2Fappsettings.json")]
    [InlineData("..%5C..%5Cappsettings.json")]
    [InlineData("%2E%2E%2F%2E%2E%2Fetc%2Fpasswd")]
    [InlineData("%2Fetc%2Fpasswd")]
    [InlineData("x%2F..%2F{0}")]
    public async Task Given_Anything_Else_It_Is_Not_Found(string format)
    {
        // Arrange
        var token = await SaveAsync(Life);

        // Act & Assert
        await ShouldAnswerAsync(format.Replace("{0}", token), 404);
    }

    [Fact]
    public async Task Given_A_Token_In_Another_Case_Or_Cut_Short_It_Is_Not_Found()
    {
        // Arrange
        var token = await SaveAsync(Life);

        // Act & Assert
        await ShouldAnswerAsync(SwapCase(token), 404);
        await ShouldAnswerAsync(token[..^1], 404);
    }

    private Task ShouldAnswerAsync(string path, int statusCode) =>
        Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetFileEndpoint.PathOf(path));
            scenario.StatusCodeShouldBe(statusCode);
        });

    private static string SwapCase(string text) =>
        string.Concat(text.Select(letter => char.IsUpper(letter) ? char.ToLower(letter) : char.ToUpper(letter)));

    private async Task<string> SaveAsync(TimeSpan life)
    {
        await using var session = NewSession();
        using var content = new MemoryStream(Blobs.Page);
        var expiresAt = Fixture.Clock.GetUtcNow() + life;

        var token = await Host.Services
            .GetRequiredService<IBlobStore>()
            .SaveAsync(session, content, "text/plain", expiresAt, Ct);

        await session.SaveChangesAsync(Ct);

        return token;
    }
}
