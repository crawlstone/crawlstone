using System.Text.Json;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.ApiKeys.Requests;

public class IssueApiKeyTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    [Fact]
    public async Task Stores_The_Hash_And_The_Last_Four_Characters_Alone()
    {
        // Act
        var issued = await IssueAsync();
        var stored = await LoadAsync<ApiKey>(issued.Id);
        var stream = await FetchStreamAsync(issued.Id);

        // Assert
        stored!.Hash.Should().Be(issued.Secret.Hash);
        stored.LastFour.Should().Be(issued.Secret.LastFour);
        stored.CreatedBy.Should().Be(Member.Name);
        JsonSerializer.Serialize(stored).Should().NotContain(issued.Secret.Reveal());
        JsonSerializer.Serialize(stream[0].Data).Should().NotContain(issued.Secret.Reveal());
    }

    [Fact]
    public async Task Given_A_Limit_And_An_End_The_Key_Keeps_Them()
    {
        // Arrange
        var request = IssueApiKey() with
        {
            RequestsPerMinute = Key.Limit,
            ExpiresAt = Now.AddDays(30)
        };

        // Act
        var issued = await IssueAsync(request);
        var stored = await LoadAsync<ApiKey>(issued.Id);

        // Assert
        stored!.RequestsPerMinute.Should().Be(Key.Limit.Default);
        stored.ExpiresAt.Should().Be(Now.AddDays(30));
    }

    [Fact]
    public async Task Given_Spaces_Around_The_Name_They_Are_Dropped()
    {
        // Act
        var issued = await IssueAsync(new IssueApiKey($"  {Key.Name.Default} "));

        // Assert
        issued.Name.Should().Be(Key.Name.Default);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Given_No_Name_It_Is_Refused(string name)
    {
        // Act
        var exception = await Record.ExceptionAsync(() => IssueAsync(new IssueApiKey(name)));

        // Assert
        exception.Assert.RefusedField("name");
    }

    [Fact]
    public async Task Given_Several_Wrong_Fields_Each_Is_Named()
    {
        // Arrange
        var request = new IssueApiKey(Key.Name.Invalid, Key.Limit.Invalid, Now);

        // Act
        var exception = await Record.ExceptionAsync(() => IssueAsync(request));

        // Assert
        var error = exception.Assert.Refused(ErrorCode.InvalidRequest);
        error.Details!.Keys.Should().Equal("name", "requestsPerMinute", "expiresAt");
    }

    [Fact]
    public async Task Given_The_Name_Of_Another_Key_In_Another_Case_It_Is_Refused()
    {
        // Arrange
        await IssueAsync();

        // Act
        var exception = await Record.ExceptionAsync(
            () => IssueAsync(new IssueApiKey(Key.Name.Default.ToUpperInvariant())));

        // Assert
        exception.Assert.RefusedField("name");
    }

    [Fact]
    public async Task Given_The_Name_Of_A_Revoked_Key_It_Is_Free_Again()
    {
        // Arrange
        var revoked = await IssueAsync();
        await Keys.RevokeAsync(revoked.Id, Member, Ct);

        // Act
        var issued = await IssueAsync();

        // Assert
        issued.Name.Should().Be(revoked.Name);
    }

    [Fact]
    public async Task Given_Two_Members_With_One_Name_At_Once_One_Key_Is_Made()
    {
        // Act
        var exceptions = await Task.WhenAll(
            Record.ExceptionAsync(() => Keys.IssueAsync(IssueApiKey(), Member, Ct)).AsTask(),
            Record.ExceptionAsync(() => OtherKeys.IssueAsync(IssueApiKey(), Member, Ct)).AsTask());

        // Assert
        exceptions.Should().ContainSingle(exception => exception == null);
        exceptions
            .Single(exception => exception is not null)
            .Assert.RefusedField("name");
    }

    [Fact]
    public async Task Given_A_New_Key_It_Says_When_It_Was_Made()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var key = await LoadAsync<ApiKey>(issued.Id);
        var stream = await FetchStreamAsync(issued.Id);

        // Assert
        key!.CreatedAt.Should().BeCloseTo(stream[0].Timestamp, TimeSpan.FromSeconds(1));
    }
}
