using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Features.Searching.Pipeline;
using Crawlstone.Engine.Features.Searching.Providers;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Extraction.Support;
using Crawlstone.Engine.Tests.Features.Searching.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Searching;

public sealed class ProviderTrialTests : UnitTestBase, IDisposable
{
    private readonly FakeProvider _provider = new(SearchProviderKind.Brave);

    private readonly ProviderCooldowns _cooldowns = new(
        new OptionsMonitorStub<SearchOptions>(new SearchOptions()), new FakeTimeProvider(ProviderSite.Now));

    private ProviderTrial NewTrial(TimeProvider? time = null) =>
        new(
            provider: _provider,
            settingPath: "Search:Brave:ApiKey",
            cooldowns: _cooldowns,
            clock: new NetworkClock(time ?? new FakeTimeProvider(ProviderSite.Now)),
            logger: NullLogger<ProviderTrial>.Instance
        );

    [Fact]
    public async Task Given_An_Answer_It_Works_And_Asked_Once()
    {
        // Arrange
        _provider.Finds("https://a.example/");

        // Act
        var result = await NewTrial().RunAsync(Ct);

        // Assert
        result.Works.Should().BeTrue();
        result.Message.Should().StartWith("Brave answered in ");
        _provider.Queries.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Refusal_It_Says_Why()
    {
        // Arrange
        _provider.Fails(SearchFailureReason.Unauthorized);

        // Act
        var result = await NewTrial().RunAsync(Ct);

        // Assert
        result.Works.Should().BeFalse();
        result.Message.Should().Be("Brave failed with Unauthorized.");
    }

    [Fact]
    public async Task Given_Nothing_Found_Because_Engines_Failed_It_Does_Not_Work()
    {
        // Arrange
        _provider.Answer = (_, _) => Task.FromResult(new ProviderResult([]) { HasFailedEngines = true });

        // Act
        var result = await NewTrial().RunAsync(Ct);

        // Assert
        result.Works.Should().BeFalse();
        result.Message.Should().Contain("engines it asked did not answer");
    }

    [Fact]
    public async Task Given_No_Settings_Nobody_Is_Asked()
    {
        // Arrange
        _provider.IsConfigured = false;

        // Act
        var result = await NewTrial().RunAsync(Ct);

        // Assert
        result.Message.Should().Be("Brave is not set up.");
        _provider.Queries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Provider_That_Hangs_It_Ends_After_A_While()
    {
        // Arrange
        _provider.Answer = async (_, ct) =>
        {
            await new TaskCompletionSource().Task.WaitAsync(ct);
            return new ProviderResult([]);
        };

        // Act
        var result = await NewTrial(new EagerClock()).RunAsync(Ct);

        // Assert
        result.Message.Should().Be("Brave did not answer in time.");
    }

    [Fact]
    public async Task Given_An_Unexpected_Failure_Its_Words_Stay_Inside()
    {
        // Arrange
        _provider.Answer = (_, _) => throw new InvalidOperationException("secret");

        // Act
        var result = await NewTrial().RunAsync(Ct);

        // Assert
        result.Works.Should().BeFalse();
        result.Message.Should().NotContain("secret");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Resting_Provider_Only_An_Answer_Ends_Its_Rest(bool answers)
    {
        // Arrange
        var failure = new SearchProviderException(SearchFailureReason.Unauthorized, "refused the key");
        _cooldowns.Note(SearchProviderKind.Brave, failure, _cooldowns.Settings);
        if (answers) _provider.Finds("https://a.example/");
        else _provider.Fails(SearchFailureReason.Unauthorized);

        // Act
        await NewTrial().RunAsync(Ct);

        // Assert
        (_cooldowns.FindRest(SearchProviderKind.Brave) is null).Should().Be(answers);
    }

    [Fact]
    public async Task Given_A_Rest_That_Began_While_It_Ran_An_Answer_Does_Not_End_It()
    {
        // Arrange
        var failure = new SearchProviderException(SearchFailureReason.RateLimited, "has no quota left");
        _provider.Answer = (_, _) =>
        {
            _cooldowns.Note(SearchProviderKind.Brave, failure, _cooldowns.Settings);
            return Task.FromResult(FakeProvider.ResultOf("https://a.example/"));
        };

        // Act
        await NewTrial().RunAsync(Ct);

        // Assert
        _cooldowns.FindRest(SearchProviderKind.Brave).Should().Be("has no quota left");
    }

    public void Dispose() => _cooldowns.Dispose();
}
