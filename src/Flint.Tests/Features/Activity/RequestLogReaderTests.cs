using Flint.Features.Activity;
using Flint.Infrastructure.Persistence;
using Flint.Tests.Features.Activity.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Activity;

public class RequestLogReaderTests(ActivityFixture fixture) : ActivityTestBase(fixture)
{
    // A host of the test's own, so records of other tests stay out of its pages
    private string _host = "";

    private Guid NewId() => Host.Services.GetRequiredService<Ids>().New();

    private IRequestLogReader Reader => Host.Services.GetRequiredService<IRequestLogReader>();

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

    [Fact]
    public async Task Counts_The_Requests_Since_A_Moment_Up_To_The_Most_Asked_For()
    {
        // Arrange
        var records = await StoreAsync(minutesAgo: [1, 2, 3, 4]);
        var filter = new RequestFilter
        {
            Host = _host
        };

        // Act
        var newer = await Reader.CountSinceAsync(filter, records[3].At, 2, Ct);

        // Assert
        newer.Should().Be(2);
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

    private RequestFilter SearchFor(string search) =>
        new()
        {
            Host = _host,
            Search = search
        };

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
