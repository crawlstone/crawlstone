using System.Text.Json;
using Flint.Features.Activity;
using Flint.Infrastructure.Callers;

namespace Flint.Tests.Features.Activity;

public class RequestEntryTests : UnitTestBase
{
    private const int MaxOptionsLength = 16 * 1_024;

    private static readonly string Token = new('t', 43);

    private static readonly string FileUrl = $"https://flint.example/files/{Token}";

    private readonly RequestEntry _entry = new(Guid.CreateVersion7(Start), Start);

    private static DateTimeOffset Start => new(2026, 11, 2, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Given_Options_With_The_Link_Of_A_File_The_Token_Alone_Is_Left_Out()
    {
        // Arrange
        var options = JsonSerializer.Serialize(new { prompt = FileUrl, mode = "auto" });

        // Act
        var logged = OptionsOf(options);

        // Assert
        logged.Should().Be(options.Replace(Token, "redacted"));
    }

    [Fact]
    public void Given_Options_Over_The_Limit_Only_Through_A_Token_They_Are_Kept()
    {
        // Arrange
        var padding = new string('p', MaxOptionsLength - 80);
        var options = JsonSerializer.Serialize(new { file = FileUrl, padding });

        // Act
        var logged = OptionsOf(options);

        // Assert
        options.Length.Should().BeGreaterThan(MaxOptionsLength);
        logged.Should().EndWith("p\"}");
    }

    private string? OptionsOf(string options)
    {
        _entry.Describe(new Uri("https://shop.example/a"), options);

        return _entry
            .ToRecord(RequestKind.Scrape, new Caller(CallerKind.User, null, "Anna Gruber"), TimeSpan.Zero)
            .Options;
    }
}
