using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.ApiKeys;

// Renaming a key and changing its limit
public class ChangeApiKeyTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    [Fact]
    public async Task Given_A_New_Name_The_Key_Has_It()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        await Keys.RenameAsync(issued.Id, Key.Name.Updated, Member, Ct);
        var stored = await LoadAsync<ApiKey>(issued.Id);

        // Assert
        stored!.Name.Should().Be(Key.Name.Updated);
        stored.Hash.Should().Be(issued.Secret.Hash);
    }

    [Fact]
    public async Task Given_Its_Own_Name_In_Another_Case_The_Key_Has_It()
    {
        // Arrange
        var issued = await IssueAsync();
        var name = Key.Name.Default.ToUpperInvariant();

        // Act
        await Keys.RenameAsync(issued.Id, name, Member, Ct);
        var stored = await LoadAsync<ApiKey>(issued.Id);

        // Assert
        stored!.Name.Should().Be(name);
    }

    [Fact]
    public async Task Given_The_Name_Of_Another_Key_It_Is_Refused()
    {
        // Arrange
        var issued = await IssueAsync();
        await IssueAsync(new IssueApiKey(Key.Name.Updated));

        // Act
        var exception = await Record.ExceptionAsync(
            () => Keys.RenameAsync(issued.Id, Key.Name.Updated, Member, Ct));

        // Assert
        exception.Assert.RefusedField("name");
    }

    [Fact]
    public async Task Given_The_Same_Name_And_Limit_Nothing_Is_Stored()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        await Keys.RenameAsync(issued.Id, issued.Name, Member, Ct);
        await Keys.ChangeLimitAsync(issued.Id, null, Member, Ct);
        var stream = await FetchStreamAsync(issued.Id);

        // Assert
        stream.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_New_Limit_The_Key_Has_It()
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        await Keys.ChangeLimitAsync(issued.Id, Key.Limit.Updated, Member, Ct);
        var stored = await LoadAsync<ApiKey>(issued.Id);

        // Assert
        stored!.RequestsPerMinute.Should().Be(Key.Limit.Updated);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100_001)]
    public async Task Given_A_Limit_Out_Of_Range_It_Is_Refused(int limit)
    {
        // Arrange
        var issued = await IssueAsync();

        // Act
        var exception = await Record.ExceptionAsync(() => Keys.ChangeLimitAsync(issued.Id, limit, Member, Ct));

        // Assert
        exception.Assert.RefusedField("requestsPerMinute");
    }

    [Fact]
    public async Task Given_No_Such_Key_It_Is_Not_Found()
    {
        // Act
        var exception = await Record.ExceptionAsync(() => Keys.RenameAsync(AggregateId, Key.Name, Member, Ct));

        // Assert
        exception.Assert.Refused(ErrorCode.NotFound);
    }

    [Fact]
    public async Task Given_A_Revoked_Key_It_Cannot_Be_Changed()
    {
        // Arrange
        var issued = await IssueAsync();
        await Keys.RevokeAsync(issued.Id, Member, Ct);

        // Act
        var exception = await Record.ExceptionAsync(
            () => Keys.RenameAsync(issued.Id, Key.Name.Updated, Member, Ct));

        // Assert
        exception.Assert.Refused(ErrorCode.InvalidRequest);
    }
}
