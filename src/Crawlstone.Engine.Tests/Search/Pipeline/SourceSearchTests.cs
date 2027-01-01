using System.Net.Http.Headers;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Pipeline;
using Crawlstone.Engine.Search.Providers;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Engine.Tests.Search.Support;

namespace Crawlstone.Engine.Tests.Search.Pipeline;

public sealed class SourceSearchTests : UnitTestBase, IDisposable
{
    private readonly SourceSearches _searches = new();

    private SearchingTestData Searching => Data.Of<SearchingTestData>();

    private SearchRequest Request => new() { Query = Searching.Query };

    private SearchRequest RequestAt(string? location) =>
        Request with
        {
            Country = "AT",
            Location = location
        };

    public void Dispose() => _searches.Dispose();

    [Fact]
    public async Task Given_A_First_Provider_That_Answers_No_Other_Is_Asked()
    {
        // Arrange
        _searches.SearXng.Finds("https://a.test/");

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Provider.Should().Be(SearchProviderKind.SearXng);
        _searches.Brave.Queries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Hit_On_A_Host_That_No_Name_Can_Be_Only_It_Is_Left_Out()
    {
        // Arrange
        _searches.SearXng.Finds("https://\u0378.example/", "https://a.test/");

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Hits.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_Failing_Providers_The_Next_In_The_Order_Answers()
    {
        // Arrange
        _searches.Options.Change(new() { Order = ["Brave", "SearXng", "Serper"] });
        _searches.Brave.Fails(SearchFailureReason.Unavailable);
        _searches.SearXng.Fails(SearchFailureReason.BadResponse);
        _searches.Serper.Finds("https://a.test/");

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Provider.Should().Be(SearchProviderKind.Serper);
        outcome.Failures.Should().Equal(
            "Brave: failed with Unavailable.", "SearXNG: failed with BadResponse.");
    }

    [Fact]
    public async Task Given_A_Provider_Without_Settings_Or_The_Source_It_Is_Skipped()
    {
        // Arrange
        _searches.SearXng.IsConfigured = false;
        _searches.Brave.Sources = new HashSet<SearchSource> { SearchSource.Web };
        _searches.Serper.Finds("https://a.test/");

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct, SearchSource.News);

        // Assert
        outcome.Provider.Should().Be(SearchProviderKind.Serper);
        _searches.Brave.Queries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_No_Hit_While_Most_Engines_Answer_Nothing_Was_Found_And_A_Warning_Says_Why()
    {
        // Arrange
        FindsNothingWhileMostEnginesAnswer();
        _searches.Brave.Fails(SearchFailureReason.Unavailable);
        _searches.Serper.Fails(SearchFailureReason.Unavailable);

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Provider.Should().Be(SearchProviderKind.SearXng);
        outcome.Hits.Should().BeEmpty();
        outcome.Failures.Should().BeEmpty();
        outcome.Warnings[0].Should().Contain("some engines it asked did not answer");
    }

    [Fact]
    public async Task Given_No_Hit_While_Most_Engines_Answer_The_Next_Provider_Is_Asked_Too()
    {
        // Arrange
        FindsNothingWhileMostEnginesAnswer();
        _searches.Brave.Finds("https://a.test/");

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Provider.Should().Be(SearchProviderKind.Brave);
    }

    [Fact]
    public async Task Given_No_Hit_And_Failed_Engines_The_Next_Provider_Is_Asked()
    {
        // Arrange
        _searches.SearXng.Answer = (_, _) => Task.FromResult(new ProviderResult([]) { HasFailedEngines = true });
        _searches.Brave.Finds("https://a.test/");

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Provider.Should().Be(SearchProviderKind.Brave);
    }

    [Fact]
    public async Task Given_A_Location_Only_The_Provider_That_Answered_Warns_Of_It()
    {
        // Arrange
        _searches.SearXng.Fails(SearchFailureReason.RateLimited);
        _searches.Brave.Finds("https://a.test/");

        // Act
        var outcome = await _searches.SearchAsync(RequestAt("Vienna,Austria"), Ct);

        // Assert
        outcome.Warnings.Should().Equal(
            "Brave searched by country alone, so of `location` and `country` just `AT` counted.");
    }

    [Fact]
    public async Task Given_A_Location_And_Resting_Providers_The_Next_One_Still_Gets_It()
    {
        // Arrange
        _searches.SearXng.Fails(SearchFailureReason.RateLimited);
        _searches.Brave.Fails(SearchFailureReason.RateLimited);
        _searches.Serper.FindsAtLocation("https://a.test/");
        await _searches.SearchAsync(RequestAt("Vienna,Austria"), Ct);

        // Act
        var outcome = await _searches.SearchAsync(RequestAt("Linz,Austria"), Ct);

        // Assert
        outcome.Warnings.Should().BeEmpty();
        _searches.Serper.Queries[^1].Location.Should().Be("Linz,Austria");
    }

    [Fact]
    public async Task Given_A_Location_Every_Further_Page_Is_Asked_With_It()
    {
        // Arrange
        _searches.Options.Change(new() { Order = ["Serper"] });
        _searches.Serper.Answer = (query, _) =>
        {
            var found = FakeProvider.ResultOf($"https://a.test/{query.Page}");
            return Task.FromResult(found with { SearchedAtLocation = true });
        };

        // Act
        await _searches.SearchAsync(RequestAt("Vienna,Austria") with { Limit = 3 }, Ct);

        // Assert
        _searches.Serper.Queries.Should().HaveCount(3);
        _searches.Serper.Queries.Should().OnlyContain(query => query.Location == "Vienna,Austria");
    }

    [Theory]
    [InlineData(null, "Brave knows no `AT`, so `country` had no effect.")]
    [InlineData("Vienna,Austria", "Brave knows no `AT`, so neither `location` nor `country` had an effect.")]
    public async Task Given_A_Country_That_Did_Not_Count_One_Sentence_Tells(string? location, string warning)
    {
        // Arrange
        _searches.Options.Change(new() { Order = ["Brave"] });
        _searches.Brave.Answer = (query, _) =>
        {
            var found = FakeProvider.ResultOf($"https://a.test/{query.Page}");
            var problem = query.Page == 1 ? "Brave knows no `AT`" : null;
            return Task.FromResult(found with { CountryProblem = problem });
        };

        // Act
        var outcome = await _searches.SearchAsync(RequestAt(location) with { Limit = 3 }, Ct);

        // Assert
        outcome.Warnings.Should().Equal(warning);
    }

    [Fact]
    public async Task Given_A_Location_That_Did_Not_Count_Further_Pages_Are_Asked_Without_It()
    {
        // Arrange
        _searches.Options.Change(new() { Order = ["Serper"] });
        _searches.Serper.Answer = (query, _) =>
            Task.FromResult(FakeProvider.ResultOf($"https://a.test/{query.Page}"));

        // Act
        var outcome = await _searches.SearchAsync(RequestAt("Atlantis") with { Limit = 3 }, Ct);

        // Assert
        _searches.Serper.Queries.Select(query => query.Location).Should().Equal("Atlantis", null, null);
        outcome.Warnings.Should().Equal(
            "Serper searched by country alone, so of `location` and `country` just `AT` counted.");
    }

    [Fact]
    public async Task Given_No_Hit_And_No_Failure_It_Is_The_Answer()
    {
        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Provider.Should().Be(SearchProviderKind.SearXng);
        outcome.Hits.Should().BeEmpty();
        _searches.Brave.Queries.Should().BeEmpty();
    }

    [Theory]
    [InlineData("RateLimited", 1)]
    [InlineData("Unauthorized", 1)]
    [InlineData("Unavailable", 2)]
    public async Task Given_A_Failure_Only_Limits_And_Refused_Keys_Rest_The_Provider(string reason, int asked)
    {
        // Arrange
        _searches.SearXng.Fails(Enum.Parse<SearchFailureReason>(reason));
        await _searches.SearchAsync(Request, Ct);

        // Act
        await _searches.SearchAsync(Request, Ct);

        // Assert
        _searches.SearXng.Queries.Should().HaveCount(asked);
    }

    [Fact]
    public async Task Given_A_Rest_That_Is_Over_The_Provider_Is_Asked_Again()
    {
        // Arrange
        _searches.SearXng.Fails(SearchFailureReason.RateLimited);
        await _searches.SearchAsync(Request, Ct);
        _searches.Clock.Advance(TimeSpan.FromSeconds(300));

        // Act
        await _searches.SearchAsync(Request, Ct);

        // Assert
        _searches.SearXng.Queries.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_Changed_Settings_No_Provider_Rests()
    {
        // Arrange
        _searches.SearXng.Fails(SearchFailureReason.Unauthorized);
        await _searches.SearchAsync(Request, Ct);
        _searches.Options.Change(new());

        // Act
        await _searches.SearchAsync(Request, Ct);

        // Assert
        _searches.SearXng.Queries.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_Settings_Changed_During_A_Call_Its_Failure_Rests_Nothing()
    {
        // Arrange
        _searches.SearXng.Answer = (_, _) =>
        {
            _searches.Options.Change(new());
            throw new SearchProviderException(SearchFailureReason.Unauthorized, "refused the API key");
        };
        await _searches.SearchAsync(Request, Ct);

        // Act
        await _searches.SearchAsync(Request, Ct);

        // Assert
        _searches.SearXng.Queries.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(null, 4, 1)]
    [InlineData(null, 5, 2)]
    [InlineData(60, 59, 1)]
    [InlineData(60, 60, 2)]
    public async Task Given_A_429_The_Provider_Rests_As_Long_As_It_Asks(int? retryAfter, int later, int asked)
    {
        // Arrange
        var header = retryAfter is { } seconds ? new RetryConditionHeaderValue(TimeSpan.FromSeconds(seconds)) : null;
        _searches.SearXng.Answer = (_, _) => throw new SearchProviderException(SearchFailureReason.RateLimited, "429")
        {
            IsThrottled = true,
            RetryAfter = header
        };
        await _searches.SearchAsync(Request, Ct);
        _searches.Clock.Advance(TimeSpan.FromSeconds(later));

        // Act
        await _searches.SearchAsync(Request, Ct);

        // Assert
        _searches.SearXng.Queries.Should().HaveCount(asked);
    }

    [Fact]
    public async Task Given_Too_Few_Hits_Further_Pages_Are_Read_Until_Nothing_Is_New()
    {
        // Arrange
        _searches.SearXng.Answer = (query, _) => Task.FromResult(FakeProvider.ResultOf(
            query.Page < 3 ? $"https://a.test/{query.Page}" : "https://a.test/1?utm_source=x"));

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Hits.Should().HaveCount(2);
        _searches.SearXng.Queries.Should().HaveCount(3);
    }

    [Fact]
    public async Task Given_Pages_Without_End_Five_Are_Read()
    {
        // Arrange
        _searches.SearXng.Answer = (query, _) =>
            Task.FromResult(FakeProvider.ResultOf($"https://a.test/{query.Page}"));

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Hits.Should().HaveCount(5);
    }

    [Fact]
    public async Task Given_More_Hits_Than_The_Limit_They_Are_Cut()
    {
        // Arrange
        _searches.SearXng.Finds("https://a.test/1", "https://a.test/2", "https://a.test/3");

        // Act
        var outcome = await _searches.SearchAsync(Request with { Limit = 2 }, Ct);

        // Assert
        outcome.Hits.Should().HaveCount(2);
        _searches.SearXng.Queries.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Later_Page_That_Fails_The_Hits_So_Far_Stay()
    {
        // Arrange
        _searches.SearXng.Answer = (query, _) => query.Page == 1
            ? Task.FromResult(FakeProvider.ResultOf("https://a.test/"))
            : throw new SearchProviderException(SearchFailureReason.Unavailable, "could not be reached");

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Hits.Should().ContainSingle();
        outcome.Warnings.Should().Equal("SearXNG gave no further page: it could not be reached.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://a.test/")]
    public async Task Given_A_Later_Page_Whose_Engines_Failed_A_Warning_Tells(string? repeated)
    {
        // Arrange
        string[] later = repeated is null ? [] : [repeated];
        _searches.SearXng.Answer = (query, _) => Task.FromResult(query.Page == 1
            ? FakeProvider.ResultOf("https://a.test/")
            : FakeProvider.ResultOf(later) with { HasFailedEngines = true });

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Hits.Should().ContainSingle();
        outcome.Warnings.Should().Equal(
            "SearXNG gave no further page: it found nothing new, and some engines it asked did not answer.");
    }

    [Fact]
    public async Task Given_A_Later_Page_Past_The_Time_A_Warning_Tells()
    {
        // Arrange
        _searches.SearXng.Answer = async (query, token) =>
        {
            if (query.Page > 1) await new TaskCompletionSource().Task.WaitAsync(token);
            return FakeProvider.ResultOf("https://a.test/");
        };

        // Act
        var outcome = await _searches.SearchAsync(Request with { TimeoutMs = 200 }, Ct);

        // Assert
        outcome.Hits.Should().ContainSingle();
        outcome.Warnings.Should().Equal("SearXNG gave no further page: the search ran out of time.");
    }

    [Fact]
    public async Task Given_Hits_That_Just_End_There_Is_No_Warning()
    {
        // Arrange
        _searches.SearXng.Answer = (query, _) => Task.FromResult(query.Page == 1
            ? FakeProvider.ResultOf("https://a.test/") with { HasFailedEngines = true }
            : FakeProvider.ResultOf());

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Hits.Should().ContainSingle();
        outcome.Warnings.Should().BeEmpty();
    }

    [Theory]
    [InlineData("https://xn--mller-kva.example/a?b=%C3%BC", "https://müller.example/a?b=%C3%BC")]
    [InlineData("http://shop.xn--bcher-kva.example:8080/", "http://shop.bücher.example:8080/")]
    [InlineData("https://münchen.example/", "https://münchen.example/")]
    [InlineData("https://xn--a.example/", "https://xn--a.example/")]
    [InlineData("https://[::1]/", "https://[::1]/")]
    public async Task Given_An_Umlaut_Domain_The_Hit_Shows_It_As_People_Write_It(string found, string shown)
    {
        // Arrange
        _searches.SearXng.Finds(found);

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Hits.Should().ContainSingle();
        outcome.Hits[0].Url.Should().Be(shown);
    }

    [Fact]
    public async Task Given_An_Umlaut_Domain_In_Both_Spellings_It_Is_One_Hit()
    {
        // Arrange
        _searches.SearXng.Finds("https://xn--mller-kva.example/", "https://müller.example/");

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Hits.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Host_No_Domain_Can_Have_The_Other_Hits_Stay()
    {
        // Arrange
        var host = string.Concat(Enumerable.Repeat("ü.", 60)) + "example";
        _searches.SearXng.Finds($"https://{host}/", "https://b.example/");

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Hits.Should().ContainSingle();
        outcome.Hits[0].Url.Should().Be("https://b.example/");
    }

    [Fact]
    public async Task Given_One_Page_In_Several_Spellings_It_Is_One_Hit()
    {
        // Arrange
        _searches.SearXng.Finds(
            "https://www.a.test/x/", "http://a.test/x", "https://a.test/x?fbclid=1", "javascript:alert(1)",
            "https://user:pass@a.test/y", "not a url");

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct);

        // Assert
        outcome.Hits.Should().ContainSingle();
        outcome.Hits[0].Url.Should().Be("https://www.a.test/x/");
    }

    [Fact]
    public async Task Given_More_Domains_To_Leave_Out_Than_An_Engine_Takes_The_Hits_Are_Filtered_By_All()
    {
        // Arrange
        var request = Request with
        {
            ExcludeDomains = [.. Enumerable.Range(1, 30).Select(number => $"n{number}.test")]
        };

        _searches.SearXng.Finds("https://n1.test/", "https://n30.test/", "https://a.test/");

        // Act
        var outcome = await _searches.SearchAsync(request, Ct);

        // Assert
        outcome.Hits.Select(hit => hit.Url).Should().Equal("https://a.test/");
        _searches.SearXng.Queries[0].Text.Should().EndWith(" -site:n20.test");
    }

    [Fact]
    public async Task Given_Domains_They_Go_Into_The_Query_And_Filter_The_Hits()
    {
        // Arrange
        var request = Request with
        {
            IncludeDomains = ["a.test", "b.test"],
            ExcludeDomains = ["ads.a.test"]
        };

        _searches.SearXng.Finds(
            "https://a.test/", "https://docs.b.test/", "https://ads.a.test/", "https://other.test/",
            "https://nota.test/");

        // Act
        var outcome = await _searches.SearchAsync(request, Ct);

        // Assert
        outcome.Hits.Should().HaveCount(2);
        _searches.SearXng.Queries[0].Text.Should().Be(
            $"{Searching.Query} (site:a.test OR site:b.test) -site:ads.a.test");
    }

    [Fact]
    public async Task Given_A_Provider_That_Hangs_Past_The_Time_The_Source_Fails()
    {
        // Arrange
        _searches.SearXng.Answer = async (_, token) =>
        {
            await new TaskCompletionSource().Task.WaitAsync(token);
            return new ProviderResult([]);
        };

        // Act
        var outcome = await _searches.SearchAsync(Request with { TimeoutMs = 50 }, Ct);

        // Assert
        outcome.Provider.Should().BeNull();
        outcome.Failures.Should().Equal("SearXNG: did not answer in time.");
        _searches.Brave.Queries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Caller_That_Leaves_The_Search_Is_Cancelled()
    {
        // Arrange
        using var caller = new CancellationTokenSource();
        _searches.SearXng.Answer = async (_, token) =>
        {
            await caller.CancelAsync();
            token.ThrowIfCancellationRequested();
            return new ProviderResult([]);
        };

        // Act
        var search = () => _searches.SearchAsync(Request, caller.Token);

        // Assert
        await search.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Given_No_Paid_Call_Left_Further_Pages_Are_Not_Asked_And_A_Warning_Tells()
    {
        // Arrange
        _searches.Options.Change(new() { Order = ["Serper", "SearXng"], MaxPaidCalls = 2 });
        FindsPagesWithoutEnd(_searches.Serper);

        // Act
        var outcome = await _searches.SearchAsync(Request with { Limit = 100 }, Ct);

        // Assert
        _searches.Serper.Queries.Should().HaveCount(2);
        outcome.Hits.Should().HaveCount(2);
        outcome.Warnings.Should().Equal(
            "Serper was asked for no further page: this search may make no more paid calls.");
    }

    [Fact]
    public async Task Given_Two_Sources_They_Share_The_Paid_Calls_And_SearXNG_Answers_The_Rest()
    {
        // Arrange
        var paidCalls = new PaidCalls(1);
        _searches.Options.Change(new() { Order = ["Serper", "SearXng"] });
        _searches.Serper.Finds("https://a.test/");
        _searches.SearXng.Finds("https://b.test/");

        // Act
        var web = await _searches.SearchAsync(Request with { Limit = 1 }, Ct, SearchSource.Web, paidCalls);
        var news = await _searches.SearchAsync(Request with { Limit = 1 }, Ct, SearchSource.News, paidCalls);

        // Assert
        web.Provider.Should().Be(SearchProviderKind.Serper);
        news.Provider.Should().Be(SearchProviderKind.SearXng);
        news.Failures.Should().Equal("Serper: not asked, since this search may make no more paid calls.");
    }

    [Fact]
    public async Task Given_No_Paid_Call_Left_SearXNG_Is_Still_Asked_For_Every_Page()
    {
        // Arrange
        _searches.Options.Change(new() { MaxPaidCalls = 1 });
        FindsPagesWithoutEnd(_searches.SearXng);

        // Act
        var outcome = await _searches.SearchAsync(Request with { Limit = 100 }, Ct);

        // Assert
        _searches.SearXng.Queries.Should().HaveCount(5);
        outcome.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Provider_Without_A_Further_Page_It_Takes_No_Paid_Call()
    {
        // Arrange
        var paidCalls = new PaidCalls(2);
        _searches.Options.Change(new() { Order = ["Serper"] });
        _searches.Serper.LastPage = 1;
        FindsPagesWithoutEnd(_searches.Serper);

        // Act
        var outcome = await _searches.SearchAsync(Request, Ct, SearchSource.Images, paidCalls);

        // Assert
        outcome.Warnings.Should().BeEmpty();
        paidCalls.TryTake(_searches.Serper).Should().BeTrue();
    }

    private static void FindsPagesWithoutEnd(FakeProvider provider) =>
        provider.Answer = (query, _) =>
            Task.FromResult(FakeProvider.ResultOf($"https://a.test/{query.Page}"));

    private void FindsNothingWhileMostEnginesAnswer()
    {
        var nothing = new ProviderResult([])
        {
            HasFailedEngines = true,
            DoMostEnginesAnswer = true
        };

        _searches.SearXng.Answer = (_, _) => Task.FromResult(nothing);
    }
}
