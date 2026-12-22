using Flint.Tests.Conventions.Support;
using Flint.Tests.Testing.Conventions;

namespace Flint.Tests.Conventions;

public class WaysOutTests : UnitTestBase
{
    [Fact]
    public void No_Other_File_Opens_A_Connection_Or_Starts_A_Program()
    {
        // Act
        var violations = SourceFiles.ProductionAndMarkup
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
                || SourceRules.Code(SourceFiles.Lines(file)).All(line => !WaysOut.IsOne(line.Code)))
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
    [InlineData("@inject HttpClient Http")]
    [InlineData("var addresses = await System.Net.Dns.GetHostAddressesAsync(host);")]
    [InlineData("var browser = await playwright.Chromium.LaunchAsync(options);")]
    [InlineData("var browser = await playwright.Chromium.ConnectOverCDPAsync(address);")]
    [InlineData("var sitemap = XDocument.Load(address);")]
    [InlineData("var requester = new DefaultHttpRequester();")]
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
    [InlineData("WebhookEvent.Ping => \"Ping\",")]
    [InlineData("var code = \"\"\"\n    new HttpClient();\n    \"\"\";")]
    [InlineData("// As an HttpClient would")]
    [InlineData("throw new FlintException(new FlintError(ErrorCode.DnsFailed, message));")]
    public void Given_None_Nothing_Is_Reported(string line)
    {
        // Act
        var violations = WaysOut.Violations("src/Flint/Features/Sample.cs", line.Split('\n'));

        // Assert
        violations.Should().BeEmpty();
    }
}
