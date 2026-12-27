using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Endpoints;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.ApiKeys.Secrets;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Status;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Testing.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.ApiKeys.Limits;

public class RequestLimitTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    [Fact]
    public async Task Given_The_Limit_Used_Up_It_Answers_429_With_A_Time_That_Is_Enough()
    {
        // Arrange
        var issued = await IssueUsedUpAsync();

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(GetMeEndpoint.Route);
            scenario.WithBearer(issued.Secret);
            scenario.StatusCodeShouldBe(429);
        });

        var wait = int.Parse(result.Context.Response.Headers.RetryAfter.ToString());
        Fixture.Clock.Advance(TimeSpan.FromSeconds(wait));
        var after = await StatusOfAsync(issued.Secret);

        // Assert
        var problem = await JsonOfAsync(result);
        problem.GetProperty("code").GetString().Should().Be("rate_limited");
        wait.Should().Be(60 / Key.Limit.Default);
        after.Should().Be(200);
    }

    [Fact]
    public async Task Given_One_Key_Over_Its_Limit_Another_Is_Not_Touched()
    {
        // Arrange
        await IssueUsedUpAsync();
        var other = await IssueAsync(new IssueApiKey(Key.Name.Updated, Key.Limit));

        // Act
        var status = await StatusOfAsync(other.Secret);

        // Assert
        status.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Changed_Limit_It_Applies_To_The_Next_Request()
    {
        // Arrange
        var issued = await IssueUsedUpAsync();

        // Act
        await OtherKeys.ChangeLimitAsync(issued.Id, Key.Limit.Updated, Member, Ct);
        var status = await StatusOfAsync(issued.Secret);

        // Assert
        status.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Rotation_The_New_Secret_Shares_The_Limit()
    {
        // Arrange
        var issued = await IssueUsedUpAsync();
        var rotated = await Keys.RotateAsync(issued.Id, ApiKeyAdministration.DefaultGrace, Member, Ct);

        // Act
        var status = await StatusOfAsync(rotated.Secret);

        // Assert
        status.Should().Be(429);
    }

    [Fact]
    public async Task Given_The_Limit_Used_Up_Asking_For_A_Job_Has_Its_Own()
    {
        // Arrange
        var issued = await IssueUsedUpAsync();

        // Act
        var status = await StatusOfAsync(Host, issued.Secret, CallerEndpoints.Status);

        // Assert
        status.Should().Be(200);
    }

    [Fact]
    public async Task Given_The_Limit_Used_Up_What_Needs_No_Key_Still_Answers()
    {
        // Arrange
        var issued = await IssueUsedUpAsync();

        // Act
        var status = await StatusOfAsync(Host, issued.Secret, GetStatusEndpoint.Route);

        // Assert
        status.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Changed_Setting_A_Key_Without_A_Limit_Follows_It()
    {
        // Arrange
        var issued = await IssueAsync();
        SetDefaultLimit(1);

        // Act
        var first = await StatusOfAsync(issued.Secret);
        var second = await StatusOfAsync(issued.Secret);
        SetDefaultLimit(300);
        var third = await StatusOfAsync(issued.Secret);

        // Assert
        first.Should().Be(200);
        second.Should().Be(429);
        third.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Default_Limit_Saved_In_The_Settings_The_Next_Request_Has_It()
    {
        // Arrange
        var issued = await IssueAsync(new IssueApiKey(Key.Name));

        // Act
        await SaveDefaultLimitAsync("1");
        var first = await StatusOfAsync(issued.Secret);
        var second = await StatusOfAsync(issued.Secret);
        await SaveDefaultLimitAsync(null);
        var third = await StatusOfAsync(issued.Secret);

        // Assert
        first.Should().Be(200);
        second.Should().Be(429);
        third.Should().Be(200);
    }

    [Fact]
    public async Task Given_Requests_With_No_Valid_Key_No_Bucket_Is_Kept()
    {
        // Arrange
        var limiter = Host.Services.GetRequiredService<RequestLimiter>();
        var before = limiter.BucketCount;

        // Act
        await StatusOfAsync(ApiKeySecret.Create());
        await StatusOfAsync(ApiKeySecret.Create());

        // Assert
        limiter.BucketCount.Should().Be(before);
    }

    [Fact]
    public async Task Given_Keys_Unused_For_A_Minute_Their_Buckets_Go()
    {
        // Arrange
        var limiter = Host.Services.GetRequiredService<RequestLimiter>();
        await IssueUsedUpAsync();
        Fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var next = await IssueAsync(new IssueApiKey(Key.Name.Updated));

        // Act
        await StatusOfAsync(Host, next.Secret, CallerEndpoints.Api);

        // Assert
        limiter.BucketCount.Should().Be(1);
    }

    private async Task<IssuedApiKey> IssueUsedUpAsync()
    {
        var issued = await IssueAsync(IssueApiKey() with { RequestsPerMinute = Key.Limit });
        for (var sent = 0; sent < Key.Limit.Default; sent++)
        {
            await StatusOfAsync(Host, issued.Secret, CallerEndpoints.Api);
        }

        return issued;
    }

    private async Task SaveDefaultLimitAsync(string? limit)
    {
        var editor = Host.Services.GetRequiredService<ISettingsEditor>();
        var state = await editor.ReadAsync(LimitsSection.Editable, Ct);
        var values = new Dictionary<string, string?>
        {
            [nameof(LimitsOptions.RequestsPerMinute)] = limit
        };

        await editor.SaveAsync(LimitsSection.Editable, values, state.Revision, Member, Ct);
    }

    private void SetDefaultLimit(int limit) => Host.Reconfigure("Limits:RequestsPerMinute", limit);
}
