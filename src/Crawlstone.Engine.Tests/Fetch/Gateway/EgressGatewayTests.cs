using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Fetch.Gateway;

public class EgressGatewayTests : GatewayTestBase
{
    public static TheoryData<string> Refused => RefusedHosts.All;

    [Fact]
    public async Task Given_An_Https_Site_A_Tunnel_Reaches_It()
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));

        // Act
        var page = await ClientOf(session).GetStringAsync(host.SecureUrl("/"), Ct);

        // Assert
        page.Should().Be(Pages.Page);
    }

    [Fact]
    public async Task Given_An_Http_Site_It_Gets_The_Request_Without_What_Was_Meant_For_The_Gateway()
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        var host = Site.NewHost().Answer("/a", SiteAnswers.Html(Pages.Page));

        // Act
        var page = await ClientOf(session).GetStringAsync(host.Url("/a?b=c"), Ct);
        var request = host.Requests[^1];

        // Assert
        page.Should().Be(Pages.Page);
        request.Path.Should().Be("/a?b=c");
        request.Header("Connection").Should().Be("close");
        request.Header("Host").Should().Be(host.Url("/").Authority);
        request.Headers.Should().NotContain(header => header.Key.StartsWith("Proxy-"));
    }

    [Theory]
    [InlineData("HTTP/1.1 200 OK\nX-A: 1\nContent-Length: 2\n\nhi")]
    [InlineData("HTTP/1.1 200 OK\r\nX-A: 1\nContent-Length: 2\n\r\nhi")]
    public async Task Given_A_Site_That_Ends_Its_Lines_Without_A_Carriage_Return_Its_Answer_Arrives(string sent)
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        using var site = new RawSite(sent);
        var url = new Uri($"http://{Site.NewHost().Name}:{site.Port}/");

        // Act
        var answer = await ClientOf(session).GetAsync(url, Ct);
        var body = await answer.Content.ReadAsStringAsync(Ct);

        // Assert
        body.Should().Be("hi");
        answer.Headers.GetValues("X-A").Should().Equal("1");
    }

    [Fact]
    public async Task Given_A_Request_With_A_Body_The_Site_Gets_All_Of_It()
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        var body = string.Concat(Enumerable.Repeat(Pages.Article, 100));
        var host = Site.NewHost().Answer("/", SiteAnswers.Echo());

        // Act
        var answer = await ClientOf(session).PostAsync(host.Url("/"), new StringContent(body), Ct);
        var echo = await answer.Content.ReadAsStringAsync(Ct);

        // Assert
        echo.Should().Be(body);
    }

    [Fact]
    public async Task Given_A_Large_Body_Before_The_Password_The_Client_Still_Hears_That_One_Is_Needed()
    {
        // Arrange
        var body = new byte[10_000_000];
        var host = Site.NewHost();

        // Act
        var stream = await SendRawAsync($"POST {host.Url("/")} HTTP/1.1\r\nContent-Length: {body.Length}\r\n\r\n");
        await stream.WriteAsync(body, Ct);
        var answer = await ReadToEndAsync(stream);

        // Assert
        answer.Should().StartWith("HTTP/1.1 407");
    }

    [Fact]
    public async Task Given_A_Large_Chunked_Body_Before_The_Password_The_Client_Hears_It_Too()
    {
        // Arrange
        var body = new byte[10_000_000];
        var host = Site.NewHost();

        // Act
        var stream = await SendRawAsync($"POST {host.Url("/")} HTTP/1.1\r\nTransfer-Encoding: chunked\r\n\r\n");
        await stream.WriteAsync(Encoding.ASCII.GetBytes($"{body.Length:x}\r\n"), Ct);
        await stream.WriteAsync(body, Ct);
        await stream.WriteAsync("\r\n0\r\n\r\n"u8.ToArray(), Ct);
        stream.Socket.Shutdown(SocketShutdown.Send);
        var answer = await ReadToEndAsync(stream);

        // Assert
        answer.Should().StartWith("HTTP/1.1 407");
    }

    [Fact]
    public async Task Given_A_Web_Socket_It_Runs_Through_A_Tunnel()
    {
        // Arrange
        using var socket = new ClientWebSocket();
        using var session = Gateway.Open(Egress.Direct);
        var host = Site.NewHost().Answer("/live", SiteAnswers.EchoSocket());
        var address = new Uri(host.Url("/live").AbsoluteUri.Replace("http://", "ws://"));
        var answer = new byte[64];

        socket.Options.Proxy = ProxyOf(Gateway, session.Password);

        // Act
        await socket.ConnectAsync(address, Ct);
        await socket.SendAsync("ping"u8.ToArray(), WebSocketMessageType.Text, true, Ct);
        var received = await socket.ReceiveAsync(answer, Ct);

        // Assert
        Encoding.UTF8.GetString(answer, 0, received.Count).Should().Be("ping");
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task Given_A_Refused_Host_The_Gateway_Answers_403_And_Dials_Nothing(string refused)
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        var url = new Uri($"http://{refused}:{Site.Port}/inside");

        // Act
        var plain = await ClientOf(session).GetAsync(url, Ct);
        var tunnel = await ReadToEndAsync(await SendRawAsync(
            $"CONNECT {url.Authority} HTTP/1.1\r\nProxy-Authorization: {session.Authorization}\r\n\r\n"));

        // Assert
        Site.Requests.Should().BeEmpty();
        tunnel.Should().MatchRegex("^HTTP/1.1 40[03] ");
        plain.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        session.FailureAt(url)!.Error.Code.Should().Be(ErrorCode.BlockedAddress);
    }

    [Fact]
    public async Task Given_Its_Own_Port_The_Gateway_Refuses_Even_An_Allowed_Host()
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        var url = new Uri($"http://{Site.NewHost().Name}:{Gateway.Port}/");

        // Act
        var answer = await ClientOf(session).GetAsync(url, Ct);

        // Assert
        answer.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Given_A_Host_That_Is_Down_The_Session_Knows_Why_Until_It_Answers()
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        var url = new Uri($"http://{Site.NewHost().Name}:{DeadPorts.Next()}/");
        var working = Site.NewHost().Url("/");
        session.Record(working, session.FailureAt(working));

        // Act
        var answer = await ClientOf(session).GetAsync(url, Ct);
        await ClientOf(session).GetAsync(working, Ct);

        // Assert
        session.FailureAt(working).Should().BeNull();
        answer.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        session.FailureAt(url)!.Error.Code.Should().Be(ErrorCode.ConnectionFailed);
    }

    [Theory]
    [InlineData("GET / HTTP/1.1")]
    [InlineData("GET https://shop.test/ HTTP/1.1")]
    [InlineData("GET ftp://shop.test/ HTTP/1.1")]
    [InlineData("CONNECT http://shop.test/ HTTP/1.1")]
    [InlineData("GET http://shop.test/ HTTP/2")]
    [InlineData("GET http://shop.test/  HTTP/1.1")]
    [InlineData("GET http://shop.test/ HTTP/1.1\r\n Folded: line")]
    [InlineData("GET http://shop.test/ HTTP/1.1\r\nNo colon")]
    [InlineData("nonsense")]
    public async Task Given_Something_That_Is_No_Request_To_A_Proxy_It_Is_Turned_Away(string head)
    {
        // Act
        var answer = await ReadToEndAsync(await SendRawAsync($"{head}\r\n\r\n"));

        // Assert
        answer.Should().StartWith("HTTP/1.1 400 ");
    }

    [Fact]
    public async Task Given_A_Head_Without_An_End_The_Gateway_Hangs_Up()
    {
        // Arrange
        var endless = "GET http://shop.test/ HTTP/1.1\r\nX: " + new string('x', 33 * 1024);

        // Act
        var hangUp = async () => await ReadToEndAsync(await SendRawAsync(endless));

        // Assert
        await hangUp.Should().NotThrowAsync<OperationCanceledException>();
    }

    // Whether a server resets the connection or closes it, and what of it arrives first, is a matter of luck
    [Theory]
    [InlineData("GET", true, false)]
    [InlineData("GET", false, false)]
    [InlineData("POST", true, true)]
    [InlineData("POST", false, true)]
    public async Task Given_A_Site_That_Breaks_Off_Only_A_Form_Gets_An_Answer(
        string method, bool resets, bool isAnswered)
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        using var site = new BreakingSite(resets);
        var request = $"{method} http://{Site.NewHost().Name}:{site.Port}/ HTTP/1.1\r\n"
            + $"Proxy-Authorization: {session.Authorization}\r\nContent-Length: 1\r\n\r\nx";

        // Act
        var answer = await ReadToEndAsync(await SendRawAsync(request));

        // Assert
        site.Requests.Should().Be(1);
        answer.StartsWith("HTTP/1.1 502 ", StringComparison.Ordinal).Should().Be(isAnswered);
        answer.Contains("Crawlstone-Gateway", StringComparison.Ordinal).Should().Be(isAnswered);
    }

    [Fact]
    public async Task Given_An_Answer_Its_Connection_Is_Never_Used_Again()
    {
        // Arrange
        using var session = Gateway.Open(Egress.Direct);
        var other = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var host = Site.NewHost().Answer("/", SiteAnswers
            .Text(Pages.Notice)
            .With("Connection", "keep-alive")
            .With("Crawlstone-Gateway", "1"));

        // Act
        var answer = await ReadToEndAsync(await SendRawAsync(GetOf(host) + GetOf(other)));

        // Assert
        host.Paths.Should().Equal("/");
        other.Requests.Should().BeEmpty();
        answer.Should().EndWith(Pages.Notice);
        answer.Should().Contain("Connection: close\r\n");
        answer.Should().NotContain("keep-alive");
        answer.Should().NotContain("Crawlstone-Gateway");

        string GetOf(SiteHost site) =>
            $"GET {site.Url("/")} HTTP/1.1\r\nProxy-Authorization: {session.Authorization}\r\n\r\n";
    }

    [Theory]
    [InlineData("Transfer-Encoding: chunked")]
    [InlineData("Content-Length: 1\r\nContent-Length: 2")]
    [InlineData("Content-Length: -1")]
    public async Task Given_A_Body_Of_Unclear_Length_The_Site_Never_Sees_The_Request(string framing)
    {
        // Arrange
        var host = Site.NewHost();
        using var session = Gateway.Open(Egress.Direct);
        var head = $"POST {host.Url("/")} HTTP/1.1\r\nProxy-Authorization: {session.Authorization}\r\n{framing}\r\n\r\n";

        // Act
        var answer = await ReadToEndAsync(await SendRawAsync(head));

        // Assert
        host.Requests.Should().BeEmpty();
        answer.Should().StartWith("HTTP/1.1 411 ");
    }
}
