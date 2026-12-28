using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Queries;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Tests.Activity.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Activity.Queries;

public class RequestLogReaderTests(ActivityFixture fixture) : ActivityTestBase(fixture)
{
    // A host of the test's own, so records of other tests stay out of its pages
    private string _host = "";

    private Guid NewId() => Host.Services.GetRequiredService<Ids>().New();

    private IRequestLogReader Reader => Host.Services.GetRequiredService<IRequestLogReader>();

    [Fact]
    public async Task Given_Two_Of_Three_Keys_Only_Their_Requests_Show_Over_Pages()
    {
        // Arrange
        var first = NewId();
        var second = NewId();
        var filter = FilterOfOwnHost() with
        {
            KeyIds = [first, second]
        };
        await StoreOfKeysAsync(first, second, NewId(), null, first);

        // Act
        var newest = await Reader.ListAsync(filter, null, 2, Ct);
        var older = await Reader.ListAsync(filter, newest.NextCursor, 2, Ct);
        var unshown = await Reader.CountUnshownAsync(filter, new ShownRows(null, []), 10, Ct);

        // Assert
        List<Guid?> read = [.. newest.Records.Concat(older.Records).Select(record => record.KeyId)];
        read.Should().Equal(first, second, first);
        older.NextCursor.Should().BeNull();
        unshown.Should().Be(3);
    }

    [Fact]
    public async Task Given_An_Empty_Set_Of_Keys_No_Request_Shows()
    {
        // Arrange
        var filter = FilterOfOwnHost() with
        {
            KeyIds = []
        };
        await StoreOfKeysAsync(NewId(), null);

        // Act
        var slice = await Reader.ListAsync(filter, null, 10, Ct);
        var unshown = await Reader.CountUnshownAsync(filter, new ShownRows(null, []), 10, Ct);

        // Assert
        slice.Records.Should().BeEmpty();
        unshown.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Key_Outside_The_Set_Of_Keys_No_Request_Shows()
    {
        // Arrange
        var keyId = NewId();
        var filter = FilterOfOwnHost() with
        {
            KeyId = keyId,
            KeyIds = [NewId()]
        };
        await StoreOfKeysAsync(keyId);

        // Act
        var slice = await Reader.ListAsync(filter, null, 10, Ct);

        // Assert
        slice.Records.Should().BeEmpty();
    }

    [Fact]
    public void A_Set_Of_Keys_Does_Not_Narrow_The_Log()
    {
        // Act
        var filter = new RequestFilter
        {
            KeyIds = []
        };

        // Assert
        filter.IsNarrowed.Should().BeFalse();
    }

    [Fact]
    public async Task Pages_Through_The_Records_From_The_Newest_Without_A_Repeat()
    {
        // Arrange
        var records = await StoreAsync(minutesAgo: [5, 1, 3, 3, 9]);
        var filter = new RequestFilter
        {
            Host = _host
        };

        // Act
        var first = await Reader.ListAsync(filter, null, 3, Ct);
        var second = await Reader.ListAsync(filter, first.NextCursor, 3, Ct);

        // Assert
        List<Guid> read = [.. first.Records.Concat(second.Records).Select(record => record.Id)];
        read.Should().Equal(
            records.OrderByDescending(record => record.At).ThenByDescending(record => record.Id).Select(x => x.Id));
        second.NextCursor.Should().BeNull();
    }

    // .NET counts 100 ns, Postgres microseconds, and rounds up where .NET cuts off
    [Fact]
    public async Task Given_Requests_Within_One_Microsecond_None_Is_Skipped_Between_Two_Pages()
    {
        // Arrange
        var filter = FilterOfOwnHost();
        for (var ticks = 0; ticks < 10; ticks++) await StoreAtAsync(Moment.AddTicks(ticks));

        // Act
        var read = new List<RequestRecord>();
        string? next = null;
        do
        {
            var slice = await Reader.ListAsync(filter, next, 1, Ct);
            read.AddRange(slice.Records);
            next = slice.NextCursor;
        }
        while (next is not null);

        // Assert
        read.Should().HaveCount(10);
        read.Should().OnlyHaveUniqueItems(record => record.Id);
    }

    [Fact]
    public async Task Given_The_Start_Of_An_Address_Only_Those_Requests_Show()
    {
        // Arrange
        await StoreAsync(minutesAgo: [1, 2]);

        // Act
        var byAddress = await Reader.ListAsync(SearchFor($"https://{_host}/page-1"), null, 10, Ct);
        var byHost = await Reader.ListAsync(SearchFor(_host[..12]), null, 10, Ct);
        var byPath = await Reader.ListAsync(SearchFor($"{_host}/page-0"), null, 10, Ct);

        // Assert
        byAddress.Records.Should().ContainSingle();
        byHost.Records.Should().HaveCount(2);
        byPath.Records.Should().ContainSingle();
    }

    [Theory]
    [InlineData("100%25_off", "100%25_off-shoes", "100%25-off-shoes")]
    [InlineData("a\\b", "a\\b-c", "a-b-c")]
    public async Task Given_A_Start_With_Wildcards_They_Mean_Themselves(string search, string match, string other)
    {
        // Arrange
        var filter = FilterOfOwnHost();
        await StoreAtAsync(Moment, target: match);
        await StoreAtAsync(Moment, target: other);

        // Act
        var found = await Reader.ListAsync(filter with { Search = search }, null, 10, Ct);

        // Assert
        found.Records.Select(record => record.Target).Should().Equal(match);
    }

    [Fact]
    public async Task Given_A_Start_Longer_Than_The_Index_Holds_All_Of_It_Counts()
    {
        // Arrange
        var filter = FilterOfOwnHost();
        var start = $"https://{_host}/{new string('a', 150)}";
        await StoreAtAsync(Moment, target: $"{start}-first");
        await StoreAtAsync(Moment, target: $"{start}-second");

        // Act
        var found = await Reader.ListAsync(filter with { Search = $"{start}-f" }, null, 10, Ct);

        // Assert
        found.Records.Select(record => record.Target).Should().Equal($"{start}-first");
    }

    [Fact]
    public async Task Counts_The_Requests_Not_Shown_Up_To_The_Most_Asked_For()
    {
        // Arrange
        var filter = FilterOfOwnHost();
        await StoreAtAsync(Moment);
        var shown = await ShownAsync(filter, 10);
        await StoreAtAsync(Moment.AddSeconds(1));
        await StoreAtAsync(Moment.AddSeconds(2));
        await StoreAtAsync(Moment.AddSeconds(3));

        // Act
        var unshown = await Reader.CountUnshownAsync(filter, shown, 2, Ct);

        // Assert
        unshown.Should().Be(2);
    }

    [Fact]
    public async Task Given_Older_Rows_On_The_Next_Page_They_Are_Not_Counted()
    {
        // Arrange
        var filter = FilterOfOwnHost();
        await StoreAtAsync(Moment);
        await StoreAtAsync(Moment.AddSeconds(1));
        await StoreAtAsync(Moment.AddSeconds(2));
        var shown = await ShownAsync(filter, 2);

        // Act
        var unshown = await Reader.CountUnshownAsync(filter, shown, 10, Ct);

        // Assert
        unshown.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Slow_Request_That_Began_Before_The_Newest_Shown_It_Is_Counted()
    {
        // Arrange
        var filter = FilterOfOwnHost();
        await StoreAtAsync(Moment);
        await StoreAtAsync(Moment.AddSeconds(2));
        var shown = await ShownAsync(filter, 10);
        await StoreAtAsync(Moment.AddSeconds(1));

        // Act
        var unshown = await Reader.CountUnshownAsync(filter, shown, 10, Ct);

        // Assert
        unshown.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Newest_Time_Past_The_Microsecond_The_Row_Shown_Is_Not_Counted()
    {
        // Arrange
        var filter = FilterOfOwnHost();
        await StoreAtAsync(Moment.AddTicks(7));
        var shown = await ShownAsync(filter, 10);

        // Act
        var unshown = await Reader.CountUnshownAsync(filter, shown, 10, Ct);

        // Assert
        unshown.Should().Be(0);
    }

    [Fact]
    public async Task Given_Two_Entries_Of_One_Moment_Only_The_One_Not_Shown_Is_Counted()
    {
        // Arrange
        var filter = FilterOfOwnHost() with
        {
            Outcome = RequestOutcome.Succeeded
        };
        await StoreAtAsync(Moment.AddTicks(7));
        var shown = await ShownAsync(filter, 1);
        await StoreAtAsync(Moment.AddTicks(7));

        // Act
        var unshown = await Reader.CountUnshownAsync(filter, shown, 10, Ct);

        // Assert
        unshown.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Filter_Without_A_Host_Only_Those_Requests_Show()
    {
        // Arrange
        var keyId = NewId();
        var hosted = RequestRecords.WithId(NewId()) with
        {
            KeyId = keyId,
            Host = "shop.example"
        };
        var hostless = RequestRecords.WithId(NewId()) with
        {
            KeyId = keyId,
            Host = null
        };

        await using var session = Host.Services.GetRequiredService<IDocumentStore>().LightweightSession();
        session.Store(hosted, hostless);
        await session.SaveChangesAsync(Ct);
        var filter = new RequestFilter
        {
            KeyId = keyId,
            WithoutHost = true
        };

        // Act
        var found = await Reader.ListAsync(filter, null, 10, Ct);

        // Assert
        found.Records.Select(record => record.Id).Should().Equal(hostless.Id);
    }

    [Fact]
    public async Task Given_A_Time_Range_Only_Its_Requests_Show()
    {
        // Arrange
        var records = await StoreAsync(minutesAgo: [59, 61]);
        var filter = new RequestFilter
        {
            Host = _host,
            Window = TimeSpan.FromHours(1)
        };

        // Act
        var found = await Reader.ListAsync(filter, null, 10, Ct);

        // Assert
        found.Records.Select(record => record.Id).Should().Equal(records[0].Id);
    }

    [Fact]
    public async Task Given_A_Type_Only_Its_Requests_Show()
    {
        // Arrange
        var filter = FilterOfOwnHost();
        await StoreAtAsync(Moment);
        await StoreAtAsync(Moment, kind: RequestKind.Map);

        // Act
        var found = await Reader.ListAsync(filter with { Kind = RequestKind.Map }, null, 10, Ct);

        // Assert
        found.Records.Select(record => record.Kind).Should().Equal(RequestKind.Map);
    }

    [Fact]
    public async Task Given_A_Reason_Only_Its_Failures_Show()
    {
        // Arrange
        var filter = FilterOfOwnHost();
        await StoreAtAsync(Moment);
        await StoreAtAsync(Moment, errorCode: "timeout");
        await StoreAtAsync(Moment, errorCode: "dns_failed");

        // Act
        var found = await Reader.ListAsync(filter with { ErrorCode = "timeout" }, null, 10, Ct);

        // Assert
        found.Records.Select(record => record.ErrorCode).Should().Equal("timeout");
    }

    private async Task StoreOfKeysAsync(params Guid?[] keyIds)
    {
        var records = keyIds
            .Select((keyId, seconds) => RequestRecords.WithId(NewId()) with
            {
                At = Moment.AddSeconds(seconds),
                Host = _host,
                KeyId = keyId
            })
            .ToArray();

        await using var session = Host.Services.GetRequiredService<IDocumentStore>().LightweightSession();
        session.Store(records);
        await session.SaveChangesAsync(Ct);
    }

    private RequestFilter SearchFor(string search) =>
        new()
        {
            Host = _host,
            Search = search
        };

    private async Task<ShownRows> ShownAsync(RequestFilter filter, int count)
    {
        var slice = await Reader.ListAsync(filter, null, count, Ct);

        return ShownRows.Of(slice.Records, olderFollow: slice.NextCursor is not null);
    }

    private DateTimeOffset Moment
    {
        get
        {
            var now = Host.Services.GetRequiredService<TimeProvider>().GetUtcNow();
            return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond)).AddMinutes(-1);
        }
    }

    private RequestFilter FilterOfOwnHost()
    {
        _host = $"reader-{NewId():N}.example";
        return new RequestFilter
        {
            Host = _host
        };
    }

    private async Task StoreAtAsync(
        DateTimeOffset at, string? target = null, RequestKind kind = RequestKind.Scrape, string? errorCode = null)
    {
        var record = RequestRecords.WithId(NewId()) with
        {
            At = at,
            Kind = kind,
            Host = _host,
            Target = target,
            ErrorCode = errorCode
        };

        await using var session = Host.Services.GetRequiredService<IDocumentStore>().LightweightSession();
        session.Store(record);
        await session.SaveChangesAsync(Ct);
    }

    private async Task<IReadOnlyList<RequestRecord>> StoreAsync(params int[] minutesAgo)
    {
        _host = $"reader-{NewId():N}.example";
        var now = Host.Services.GetRequiredService<TimeProvider>().GetUtcNow();
        var records = minutesAgo
            .Select((minutes, index) => RequestRecords.WithId(NewId()) with
            {
                At = now.AddMinutes(-minutes),
                Host = _host,
                Target = $"https://{_host}/page-{index}"
            })
            .ToList();

        await using var session = Host.Services.GetRequiredService<IDocumentStore>().LightweightSession();
        session.Store(records.ToArray());
        await session.SaveChangesAsync(Ct);

        return records;
    }
}
