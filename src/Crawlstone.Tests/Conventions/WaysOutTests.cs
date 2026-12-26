using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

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
    public void Components_Are_Read_Too()
    {
        // Act
        var files = SourceFiles.ProductionAndMarkup;

        // Assert
        files.Should().Contain("src/Crawlstone/Components/_Imports.razor");
        files.Should().Contain("src/Crawlstone/Program.cs");
    }

    [Theory]
    [InlineData("<Button OnClick=\"() => Process.Start(command)\" />")]
    [InlineData("<a href=\"https://example.com\">@Http</a> @inject HttpClient Http")]
    public void Given_A_Way_Out_In_A_Component_It_Is_Reported(string line)
    {
        // Act
        var violations = WaysOut.Violations("src/Crawlstone/Components/Sample.razor", [line]);

        // Assert
        violations.Should().ContainSingle();
    }

    [Theory]
    [InlineData("@code {\n    private const string Accept = \"image/*\";\n    private HttpClient _client = new();\n}")]
    [InlineData("<a href=\"/\">Home</a>\n@code {\n    private HttpClient _client = new();\n}")]
    public void Given_A_Way_Out_In_A_Components_Code_It_Is_Reported(string source)
    {
        // Act
        var violations = WaysOut.Violations("src/Crawlstone/Components/Sample.razor", source.Split('\n'));

        // Assert
        violations.Should().ContainSingle();
    }

    [Fact]
    public void Every_Known_File_Still_Does()
    {
        // Act
        var idle = WaysOut.Files
            .Where(file => !SourceFiles.Production.Contains(file)
                || SourceRules.Code(file, SourceFiles.Lines(file)).All(line => !WaysOut.IsOne(line.Code)))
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
    [InlineData("var process = new Process();")]
    [InlineData("using System.Diagnostics.Process process = new();")]
    [InlineData("var ping = new System.Net.NetworkInformation.Ping();")]
    [InlineData("// wrap it in \"\"\"\nvar client = new HttpClient();")]
    [InlineData("var text = @\"a \"\"b\"\"\";\nvar client = new HttpClient();")]
    [InlineData("var text = \"\"\"\n    some\n    \"\"\", client = new HttpClient();")]
    [InlineData("var quote = '\"'; var client = new HttpClient(); var other = '\"';")]
    [InlineData("Process.Start(\"curl\", url);")]
    public void Given_A_Way_Out_It_Is_Reported(string line)
    {
        // Act
        var violations = WaysOut.Violations("src/Crawlstone/Sample.cs", line.Split('\n'));

        // Assert
        violations.Should().ContainSingle();
    }

    [Theory]
    [InlineData("var page = await fetcher.FetchAsync(request, cancellationToken);")]
    [InlineData("catch (SocketException exception)")]
    [InlineData("WebhookEvent.Ping => \"Ping\",")]
    [InlineData("var code = \"\"\"\n    new HttpClient();\n    \"\"\";")]
    [InlineData("/* An\n   HttpClient */")]
    [InlineData("// As an HttpClient would")]
    [InlineData("throw new CrawlstoneException(new CrawlstoneError(ErrorCode.DnsFailed, message));")]
    public void Given_None_Nothing_Is_Reported(string line)
    {
        // Act
        var violations = WaysOut.Violations("src/Crawlstone/Sample.cs", line.Split('\n'));

        // Assert
        violations.Should().BeEmpty();
    }
}
