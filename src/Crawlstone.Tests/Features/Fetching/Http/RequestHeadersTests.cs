using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Http;
using Crawlstone.Tests.Testing.Conventions;
using Crawlstone.Tests.Testing.Options;

namespace Crawlstone.Tests.Features.Fetching.Http;

public class RequestHeadersTests : UnitTestBase
{
    private static readonly Uri Secure = new("https://headers.example/");

    private readonly FixedOptions<FetchingOptions> _options = new(new FetchingOptions());

    [Fact]
    public void Given_A_Secure_Page_The_Headers_Come_In_The_Order_Of_Chrome()
    {
        // Act
        var headers = HeadersFor(VisitTo(Secure));

        // Assert
        headers.Select(header => header.Key).Should().Equal(
            "sec-ch-ua",
            "sec-ch-ua-mobile",
            "sec-ch-ua-platform",
            "Upgrade-Insecure-Requests",
            "User-Agent",
            "Accept",
            "Sec-Fetch-Site",
            "Sec-Fetch-Mode",
            "Sec-Fetch-User",
            "Sec-Fetch-Dest",
            "Accept-Encoding",
            "Accept-Language");
    }

    [Fact]
    public void Given_An_Insecure_Page_The_Hints_Stay_Out_As_In_Chrome()
    {
        // Act
        var headers = HeadersFor(VisitTo(new Uri("http://headers.example/")));

        // Assert
        headers.Select(header => header.Key).Should().NotContain(name => name.StartsWith("sec-", true, null));
    }

    [Fact]
    public void Given_Headers_Of_The_Caller_They_Replace_Crawlstones_And_Others_Follow()
    {
        // Arrange
        var visit = VisitTo(Secure) with
        {
            Headers = new Dictionary<string, string>
            {
                ["accept"] = "application/json",
                ["X-Extra"] = "1"
            }
        };

        // Act
        var headers = HeadersFor(visit);

        // Assert
        headers["Accept"].Should().Be("application/json");
        headers.Keys.Last().Should().Be("X-Extra");
    }

    [Theory]
    [InlineData("Host")]
    [InlineData("connection")]
    [InlineData("Content-Length")]
    [InlineData("Transfer-Encoding")]
    [InlineData("Proxy-Authorization")]
    public void Given_A_Header_Of_The_Connection_It_Is_Left_Out(string name)
    {
        // Arrange
        var visit = VisitTo(Secure) with
        {
            Headers = new Dictionary<string, string>
            {
                [name] = "1"
            }
        };

        // Act
        var headers = HeadersFor(visit);

        // Assert
        headers.Should().NotContainKey(name);
    }

    [Theory]
    [InlineData("Setting/1.0", null, "Setting/1.0")]
    [InlineData("Setting/1.0", "Caller/1.0", "Caller/1.0")]
    [InlineData("", "Caller/1.0", "Caller/1.0")]
    public void Given_Another_User_Agent_No_Hint_Contradicts_It(string setting, string? caller, string expected)
    {
        // Arrange
        _options.Value.UserAgent = setting;
        var chosen = caller is null
            ? new Dictionary<string, string>()
            : new Dictionary<string, string>
            {
                ["User-Agent"] = caller
            };

        // Act
        var headers = HeadersFor(VisitTo(Secure) with { Headers = chosen });

        // Assert
        headers["User-Agent"].Should().Be(expected);
        headers.Keys.Should().NotContain("sec-ch-ua");
    }

    [Fact]
    public void Given_Languages_They_Are_Asked_For_In_Their_Order()
    {
        // Act
        var headers = HeadersFor(VisitTo(Secure) with { Languages = ["de-AT", "de", "en"] });

        // Assert
        headers["Accept-Language"].Should().Be("de-AT,de;q=0.9,en;q=0.8");
    }

    [Fact]
    public void Given_The_Chrome_Of_The_Image_The_User_Agent_Names_Its_Version()
    {
        // Arrange
        var dockerfile = File.ReadAllText(Path.Combine(TestSources.RepositoryDirectory, "Dockerfile"));

        // Act
        var headers = HeadersFor(VisitTo(Secure));

        // Assert
        dockerfile.Should().Contain($"CHROME_VERSION={ChromeIdentity.MajorVersion}.");
        headers["User-Agent"].Should().Contain($"Chrome/{ChromeIdentity.MajorVersion}.0.0.0");
    }

    private static HttpVisit VisitTo(Uri url) => new(url, Egress.Direct, new BodyLimit(1));

    private Dictionary<string, string> HeadersFor(HttpVisit visit)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, visit.Url);
        new RequestHeaders(_options).Apply(message, visit);

        return message.Headers.NonValidated.ToDictionary(header => header.Key, header => header.Value.ToString());
    }
}
