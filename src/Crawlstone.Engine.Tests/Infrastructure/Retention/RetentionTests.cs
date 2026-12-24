using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Features.Audit;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Ladder;
using Crawlstone.Engine.Features.Fetching.Robots;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Scraping.Caching;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Retention;
using Crawlstone.Engine.Tests.Infrastructure.Blobs.Support;
using Crawlstone.Engine.Tests.Infrastructure.Retention.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Crawlstone.Engine.Tests.Infrastructure.Retention;

[Collection(nameof(RetentionTestCollection))]
public class RetentionTests(RetentionFixture fixture) : TestBase(fixture)
{
    // Swept by their own feature, or not disposable at all
    private static readonly Type[] SweptElsewhere = [typeof(Job), typeof(JobStartFingerprint), typeof(ApiKey)];

    // None that a setting's change is told in
    private const string Area = "Test";

    private string Id => AggregateId.ToString();

    private DateTimeOffset Now => Fixture.Clock.GetUtcNow();

    private BlobTestData Blobs => Data.Of<BlobTestData>();

    private RetentionSweep Sweep => Host.Services.GetRequiredService<RetentionSweep>();

    private RetentionOptions Options =>
        Host.Services.GetRequiredService<IOptionsMonitor<RetentionOptions>>().CurrentValue;

    [Fact]
    public async Task Given_A_Robots_Txt_It_Goes_When_It_Has_Expired()
    {
        // Arrange
        await StoreAsync(
            new RobotsEntry { Id = $"{Id}/old", ExpiresAt = Now },
            new RobotsEntry { Id = $"{Id}/new", ExpiresAt = Now.AddSeconds(1) });

        // Act
        await Sweep.SweepAsync(Ct);

        // Assert
        await AssertOnlyNewAsync<RobotsEntry>(entry => entry.Id);
    }

    [Fact]
    public async Task Given_What_A_Host_Needs_It_Goes_When_It_Has_Expired()
    {
        // Arrange
        await StoreAsync(
            new HostProfile { Id = $"{Id}/old", Rung = FetchRung.Browser, Until = Now },
            new HostProfile { Id = $"{Id}/new", Rung = FetchRung.Browser, Until = Now.AddSeconds(1) });

        // Act
        await Sweep.SweepAsync(Ct);

        // Assert
        await AssertOnlyNewAsync<HostProfile>(profile => profile.Id);
    }

    [Fact]
    public async Task Given_A_Cached_Page_It_Goes_When_It_Has_Expired()
    {
        // Arrange
        await StoreAsync(PageUntil($"{Id}/old", Now), PageUntil($"{Id}/new", Now.AddSeconds(1)));

        // Act
        await Sweep.SweepAsync(Ct);

        // Assert
        await AssertOnlyNewAsync<CachedPage>(page => page.Id);
    }

    [Fact]
    public async Task Given_A_Request_In_The_Log_It_Goes_After_The_Days_Of_The_Settings()
    {
        // Arrange
        var limit = Now.AddDays(-Options.RequestLogDays);
        await StoreAsync(RequestAt($"{Id}/old", limit), RequestAt($"{Id}/new", limit.AddSeconds(1)));

        // Act
        await Sweep.SweepAsync(Ct);

        // Assert
        await AssertOnlyNewAsync<RequestRecord>(record => record.CallerName);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(30, 1)]
    public async Task Given_An_Audit_Entry_It_Goes_Only_When_The_Settings_Say_So(int days, int left)
    {
        // Arrange
        await StoreAsync(AuditedAt(Now.AddDays(-31)), AuditedAt(Now));
        await ChangeAsync("Retention:AuditDays", $"{days}");

        // Act
        await Sweep.SweepAsync(Ct);
        await using var session = NewSession();
        var entries = await session
            .Query<AuditEntry>()
            .CountAsync(entry => entry.Actor == Id && entry.Area == Area, Ct);

        // Assert
        entries.Should().Be(left);
    }

    [Fact]
    public async Task Given_A_Blob_It_Goes_When_It_Has_Expired()
    {
        // Arrange
        var expired = await SaveBlobAsync(Now);
        var current = await SaveBlobAsync(Now.AddSeconds(1));

        // Act
        await Sweep.SweepAsync(Ct);

        // Assert
        await AssertStoredAsync(expired, isStored: false);
        await AssertStoredAsync(current, isStored: true);
    }

    [Fact]
    public async Task Given_Many_Rows_Two_Sweeps_At_Once_Delete_Them_All()
    {
        // Arrange
        await StoreAsync(
            [.. Enumerable.Range(0, 3_500).Select(n => new RobotsEntry { Id = $"{Id}/{n}", ExpiresAt = Now })]);

        // Act
        await Task.WhenAll(Sweep.SweepAsync(Ct), Sweep.SweepAsync(Ct));
        await using var session = NewSession();
        var left = await session.Query<RobotsEntry>().CountAsync(entry => entry.Id.StartsWith(Id), Ct);

        // Assert
        left.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Row_That_Is_Renewed_Meanwhile_It_Stays_And_Holds_Nobody_Up()
    {
        // Arrange
        await StoreAsync(PageUntil($"{Id}/renewed", Now), PageUntil($"{Id}/old", Now));
        await using var renewing = NewSession();
        await renewing.BeginTransactionAsync(Ct);
        await RenewAsync(renewing, $"{Id}/renewed", Now.AddDays(1));

        // Act
        await Sweep.SweepAsync(Ct).WaitAsync(Timeouts.LinearWork, TimeProvider.System, Ct);
        await CommitAsync(renewing);
        await using var session = NewSession();
        var left = await session.Query<CachedPage>().Where(page => page.Id.StartsWith(Id)).ToListAsync(Ct);

        // Assert
        left.Should().ContainSingle();
        left[0].Id.Should().EndWith("renewed");
    }

    [Fact]
    public void Every_Document_That_Expires_Is_Swept()
    {
        // Arrange
        var swept = Host.Services
            .GetServices<IRetention>()
            .Select(retention => retention.Name);

        // Act
        var expiring = Host
            .DocumentStore()
            .Options.AllKnownDocumentTypes()
            .Select(type => type.DocumentType)
            .Where(type => type.GetProperty("ExpiresAt") is not null)
            .Except(SweptElsewhere)
            .Select(type => type.Name);

        // Assert
        swept.Should().Contain(expiring);
    }

    private async Task StoreAsync<T>(params T[] documents) where T : notnull
    {
        await using var session = NewSession();
        session.Store(documents);
        await session.SaveChangesAsync(Ct);
    }

    private async Task AssertOnlyNewAsync<T>(Func<T, string> nameOf) where T : notnull
    {
        await using var session = NewSession();
        var all = await session.Query<T>().ToListAsync(Ct);
        var own = all
            .Select(nameOf)
            .Where(name => name.StartsWith(Id, StringComparison.Ordinal));

        own.Should().Equal($"{Id}/new");
    }

    private async Task<string> SaveBlobAsync(DateTimeOffset expiresAt)
    {
        await using var session = NewSession();
        using var content = new MemoryStream(Blobs.Image);
        var blobs = Host.Services.GetRequiredService<IBlobStore>();
        var token = await blobs.SaveAsync(session, content, "image/png", expiresAt, Ct);
        await session.SaveChangesAsync(Ct);

        return token;
    }

    // The row itself, since the store hides one that has expired
    private async Task AssertStoredAsync(string token, bool isStored)
    {
        await using var command = Host.Services
            .GetRequiredService<NpgsqlDataSource>()
            .CreateCommand("select exists (select 1 from crawlstone_blobs where token = $1)");
        command.Parameters.Add(new() { Value = token });
        var stored = await command.ExecuteScalarAsync(Ct);

        stored.Should().Be(isStored);
    }

    private static async Task RenewAsync(IDocumentSession session, string id, DateTimeOffset expiresAt)
    {
        const string renew =
            "update mt_doc_cachedpage set data = jsonb_set(data, '{ExpiresAt}', to_jsonb($2::text)) where id = $1";

        await using var command = new NpgsqlCommand(renew, session.Connection);
        command.Parameters.Add(new() { Value = id });
        command.Parameters.Add(new() { Value = expiresAt.ToString("O") });
        await command.ExecuteNonQueryAsync(Ct);
    }

    private static async Task CommitAsync(IDocumentSession session)
    {
        await using var command = new NpgsqlCommand("commit", session.Connection);
        await command.ExecuteNonQueryAsync(Ct);
    }

    private async Task ChangeAsync(string path, string value)
    {
        var settings = Host.Services.GetRequiredService<RuntimeSettings>();
        var version = settings.Get(path).Version;
        await settings.ChangeAsync(path, value, version, new Caller(CallerKind.User, null, Id), Ct);
    }

    private static CachedPage PageUntil(string id, DateTimeOffset expiresAt) =>
        new()
        {
            Id = id,
            Url = new Uri("https://example.com/"),
            FinalUrl = new Uri("https://example.com/"),
            StatusCode = 200,
            Rung = FetchRung.Http,
            IsRendered = false,
            FetchedAt = expiresAt.AddDays(-7),
            ExpiresAt = expiresAt,
            BodyBlob = id
        };

    private RequestRecord RequestAt(string name, DateTimeOffset at) =>
        new()
        {
            Id = Guid.CreateVersion7(at),
            Kind = RequestKind.Scrape,
            At = at,
            DurationMs = 1,
            Outcome = RequestOutcome.Succeeded,
            CallerKind = CallerKind.User,
            CallerName = name
        };

    private AuditEntry AuditedAt(DateTimeOffset at) =>
        new(
            Id: Guid.CreateVersion7(at),
            At: at,
            Actor: Id,
            Area: Area,
            Action: "Changed",
            Changes: []);
}
