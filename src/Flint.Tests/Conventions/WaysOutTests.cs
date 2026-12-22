using Flint.Tests.Conventions.Support;
using Flint.Tests.Testing.Conventions;

namespace Flint.Tests.Conventions;

public class WaysOutTests : UnitTestBase
{
    [Fact]
    public void No_Other_File_Opens_A_Connection_Or_Starts_A_Program()
    {
        // Act
        var violations = SourceFiles.Production
            .SelectMany(file => WaysOut.Violations(file, SourceFiles.Lines(file)))
            .ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_Known_File_Still_Does()
    {
        // Act
        var idle = WaysOut.Files
            .Where(file => !SourceFiles.Production.Contains(file)
                || !SourceFiles.Lines(file).Select(SourceRules.CodeOf).Any(WaysOut.IsOne))
            .ToList();

        // Assert
        idle.Should().BeEmpty(Listings.Of(idle));
    }

    [Theory]
    [InlineData("    private readonly HttpClient _client = new();")]
    [InlineData("services.AddHttpClient(\"pages\");")]
    [InlineData("using var socket = new ClientWebSocket();")]
    [InlineData("var addresses = await Dns.GetHostAddressesAsync(host);")]
    [InlineData("var answer = await context.APIRequest.GetAsync(url);")]
    [InlineData("var context = BrowsingContext.New(Configuration.Default.WithDefaultLoader());")]
    [InlineData("Process.Start(\"curl\", url);")]
    public void Given_A_Way_Out_It_Is_Reported(string line)
    {
        // Act
        var violations = WaysOut.Violations("src/Flint/Features/Sample.cs", [line]);

        // Assert
        violations.Should().ContainSingle();
    }

    [Theory]
    [InlineData("var page = await fetcher.FetchAsync(request, cancellationToken);")]
    [InlineData("catch (SocketException exception)")]
    [InlineData("// As an HttpClient would")]
    [InlineData("throw new FlintException(new FlintError(ErrorCode.DnsFailed, message));")]
    public void Given_None_Nothing_Is_Reported(string line)
    {
        // Act
        var violations = WaysOut.Violations("src/Flint/Features/Sample.cs", [line]);

        // Assert
        violations.Should().BeEmpty();
    }
}
