using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Http.Support;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Fetch.Http;

// Whose a 407 is, on a clock that moves only while a proxy leaves a question unanswered
public class ProxyLoginsTests : NetworkTestBase
{
    private const string User = "crawlstone";

    private readonly FakeTimeProvider _time = new();

    private RedirectFollower Follower => field ??= FollowerBehind(systemProxy: null, new NetworkClock(_time));

    public static TheoryData<int> OpenQuestions => [TestProxy.Silence, TestProxy.HangUp, 429, 503];

    // With a test page, which settles a suspicion
    public override ValueTask InitializeAsync()
    {
        ProxyOptions.Value.TestUrl = "http://test.example/";

        return base.InitializeAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_407_What_Is_Asked_To_Judge_It_Counts_As_Traffic(bool isOfSite)
    {
        // Arrange
        await using var proxy = isOfSite ? new TestProxy() : NewProxy();
        var host = isOfSite ? Site.NewHost().Answer("/", SiteLogins.Asking()) : NewHost();
        var visit = VisitTo(host.Url("/"), Egress.Through(EgressProxies.At(proxy.Address, User, Pages.Secret)));

        // Act
        await Follower.FollowAsync(visit, EnterFreely, Ct);

        // Assert
        visit.Traffic.Bytes.Should().Be(proxy.Bytes);
    }

    [Theory]
    [MemberData(nameof(OpenQuestions))]
    public async Task Given_A_Question_Left_Open_The_407_Is_No_Page_But_A_Suspicion(int way)
    {
        // Arrange
        await using var proxy = NewProxy();
        proxy.LeavesQuestionsWith = way;

        // Act
        var fault = await FaultOfAsync(proxy, NewHost().Url("/"));

        // Assert
        fault.Should().Be(ProxyFault.Suspect);
    }

    [Theory]
    [MemberData(nameof(OpenQuestions))]
    public async Task Given_A_Question_Left_Open_A_Proxy_That_Asked_Before_Gets_Its_Password(int way)
    {
        // Arrange
        await using var proxy = NewProxy();
        await FetchAsync(proxy, NewHost().Url("/"));
        _time.Advance(TimeSpan.FromMinutes(10));
        proxy.LeavesQuestionsWith = way;

        // Act
        var answer = await FetchAsync(proxy, NewHost().Url("/"));

        // Assert
        answer.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Proxy_Slower_Than_The_Patience_Of_A_Page_The_Next_One_Has_Its_Answer()
    {
        // Arrange
        await using var proxy = NewProxy();
        proxy.AnswersLate = true;
        proxy.AnswersTunnels = true;
        await Record.ExceptionAsync(() => FetchAsync(proxy, NewHost().Url("/")));

        // Act
        var answer = await FetchAsync(proxy, NewHost().Url("/"));

        // Assert
        answer.StatusCode.Should().Be(200);
        proxy.Requests.Count(request => request.Contains(".invalid")).Should().Be(1);
    }

    // Nothing else would ever find out that it is dead
    [Fact]
    public async Task Given_No_Test_Page_A_Proxy_That_Closes_On_A_Question_Failed()
    {
        // Arrange
        ProxyOptions.Value.TestUrl = "";
        await using var proxy = NewProxy();
        proxy.LeavesQuestionsWith = TestProxy.HangUp;

        // Act
        var fault = await FaultOfAsync(proxy, NewHost().Url("/"));

        // Assert
        fault.Should().Be(ProxyFault.Unreachable);
    }

    [Fact]
    public async Task Given_Questions_Left_Open_For_An_Hour_A_Proxy_That_Asked_Before_Is_Suspected()
    {
        // Arrange
        await using var proxy = NewProxy();
        await FetchAsync(proxy, NewHost().Url("/"));
        _time.Advance(TimeSpan.FromHours(1));
        proxy.LeavesQuestionsWith = 503;

        // Act
        var fault = await FaultOfAsync(proxy, NewHost().Url("/"));

        // Assert
        fault.Should().Be(ProxyFault.Suspect);
    }

    [Theory]
    [MemberData(nameof(OpenQuestions))]
    public async Task Given_A_Question_Left_Open_A_Refused_Password_Is_No_Page_But_A_Suspicion(int way)
    {
        // Arrange
        await using var proxy = NewProxy();
        await FetchAsync(proxy, NewHost().Url("/"));
        proxy.RefuseWith = 407;
        proxy.LeavesQuestionsWith = way;

        // Act
        var fault = await FaultOfAsync(proxy, NewHost().Url("/"));

        // Assert
        fault.Should().Be(ProxyFault.Suspect);
    }

    [Theory]
    [MemberData(nameof(OpenQuestions))]
    public async Task Given_A_Page_Nobody_Has_Left_Open_A_Tunnel_That_Asks_Is_No_Word_On_Pages(int way)
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            AnswersTunnels = true,
            ForbidTunnelsWith = 407,
            LeavesQuestionsWith = way,
            PassesOnEveryHeader = true
        };

        var host = Site.NewHost().Answer("/", SiteLogins.Asking());

        // Act
        var fault = await FaultOfAsync(proxy, host.Url("/"));

        // Assert
        fault.Should().Be(ProxyFault.Suspect);
        host.PasswordsSeen.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(OpenQuestions))]
    public async Task Given_A_Page_Nobody_Has_Left_Open_The_Tunnel_Shows_That_The_Site_Asks(int way)
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            AnswersTunnels = true,
            LeavesQuestionsWith = way,
            PassesOnEveryHeader = true
        };

        var host = Site.NewHost().Answer("/", SiteLogins.Asking());

        // Act
        var answer = await FetchAsync(proxy, host.Url("/"));

        // Assert
        answer.StatusCode.Should().Be(407);
        host.PasswordsSeen.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(OpenQuestions))]
    public async Task Given_A_Proxy_That_Never_Asked_And_A_Question_Left_Open_A_Site_That_Asks_Gets_No_Password(int way)
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            LeavesQuestionsWith = way,
            PassesOnEveryHeader = true
        };

        var host = Site.NewHost().Answer("/", SiteLogins.Asking());

        // Act
        var fault = await FaultOfAsync(proxy, host.Url("/"));

        // Assert
        fault.Should().Be(ProxyFault.Suspect);
        host.PasswordsSeen.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Proxy_That_Stopped_Asking_A_Site_That_Asks_Gets_No_Password_After_Ten_Minutes()
    {
        // Arrange
        await using var proxy = NewProxy();
        await FetchAsync(proxy, NewHost().Url("/"));
        _time.Advance(TimeSpan.FromMinutes(10));
        proxy.Asks = false;
        proxy.PassesOnEveryHeader = true;
        var host = Site.NewHost().Answer("/", SiteLogins.Asking());

        // Act
        var answer = await FetchAsync(proxy, host.Url("/"));

        // Assert
        answer.StatusCode.Should().Be(407);
        host.PasswordsSeen.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Many_Pages_When_What_A_Proxy_Asked_Is_Forgotten_It_Is_Asked_Once_And_All_Come()
    {
        // Arrange
        await using var proxy = NewProxy();
        await FetchAsync(proxy, NewHost().Url("/"));
        _time.Advance(TimeSpan.FromMinutes(10));
        var hosts = Enumerable.Range(0, 20).Select(_ => NewHost()).ToList();

        // Act
        var answers = await Task.WhenAll(hosts.Select(host => FetchAsync(proxy, host.Url("/"))));

        // Assert
        answers.Should().AllSatisfy(answer => answer.StatusCode.Should().Be(200));
        proxy.Requests.Count(request => request.Contains(".invalid")).Should().Be(2);
    }

    // On a real clock, on which a question that has to wait runs out
    [Fact]
    public async Task Given_A_Proxy_With_Room_For_One_Connection_It_Is_Asked_Once_The_First_Is_Closed()
    {
        // Arrange
        await using var proxy = new TestProxy(User, Pages.Secret)
        {
            MostConnections = 1,
            KeepsConnections = true
        };

        // Act
        var answer = await FetchAsync(proxy, NewHost().Url("/"), FollowerBehind(systemProxy: null));

        // Assert
        answer.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Proxy_That_Refuses_A_Second_Connection_It_Is_Only_Suspected()
    {
        // Arrange
        await using var proxy = NewProxy();
        proxy.TakesOneConnection = true;

        // Act
        var fault = await FaultOfAsync(proxy, NewHost().Url("/"));

        // Assert
        fault.Should().Be(ProxyFault.Suspect);
    }

    [Fact]
    public async Task Given_A_Proxy_That_Asks_And_Names_No_Scheme_The_Page_Comes()
    {
        // Arrange
        await using var proxy = NewProxy();
        proxy.NamesNoScheme = true;

        // Act
        var answer = await FetchAsync(proxy, NewHost().Url("/"));

        // Assert
        answer.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Yes_While_The_Tunnel_Is_Tried_The_Password_Is_Sent_And_The_Page_Comes()
    {
        // Arrange
        await using var proxy = new LateAskingProxy(() => _time.Advance(ProxyLogins.QuestionLimit));
        var visit = VisitTo(NewHost().Url("/"), Egress.Through(EgressProxies.At(proxy.Address, User, Pages.Secret)));

        // Act
        var answer = await Follower
            .FollowAsync(visit, EnterFreely, Ct)
            .WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

        // Assert
        answer.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Caller_That_Gives_Up_On_A_Question_It_Ends_Without_Blaming_The_Proxy()
    {
        // Arrange
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        await using var proxy = NewProxy();
        proxy.LeavesQuestionsWith = TestProxy.Silence;
        proxy.LetsPatienceRunOut = caller.Cancel;
        var visit = VisitTo(NewHost().Url("/"), Egress.Through(EgressProxies.At(proxy.Address, User, Pages.Secret)));

        // Act
        var failure = await Record.ExceptionAsync(() => Follower.FollowAsync(visit, EnterFreely, caller.Token));

        // Assert
        failure.Should().BeAssignableTo<OperationCanceledException>();
    }

    private TestProxy NewProxy() => new(User, Pages.Secret);

    private SiteHost NewHost() => Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));

    private async Task<ProxyFault?> FaultOfAsync(TestProxy proxy, Uri url)
    {
        var failure = await Record.ExceptionAsync(() => FetchAsync(proxy, url));

        return NetworkFailures.FaultOf((CrawlstoneException)failure!);
    }

    private Task<HttpAnswer> FetchAsync(TestProxy proxy, Uri url, RedirectFollower? follower = null)
    {
        proxy.LetsPatienceRunOut = () => _time.Advance(TimeSpan.FromSeconds(2));
        var visit = VisitTo(url, Egress.Through(EgressProxies.At(proxy.Address, User, Pages.Secret)));

        return (follower ?? Follower).FollowAsync(visit, EnterFreely, Ct);
    }
}
