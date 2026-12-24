using Crawlstone.Engine.Features.ApiKeys;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.ApiKeys;

public class ApiKeyUsageLogTests : UnitTestBase
{
    private static readonly Guid KeyId = new("0193a5c0-0000-7000-8000-000000000001");

    private readonly FakeTimeProvider _time = new();

    [Fact]
    public void Given_Two_Uses_They_Are_One_Entry_With_The_Later_Time()
    {
        // Arrange
        var log = new ApiKeyUsageLog(_time);

        // Act
        log.Record(KeyId);
        _time.Advance(TimeSpan.FromSeconds(3));
        log.Record(KeyId);

        // Assert
        log.Take().Should().Equal(new ApiKeyUsage(KeyId, _time.GetUtcNow(), 2));
    }

    [Fact]
    public void Given_Uses_Taken_The_Log_Starts_Again()
    {
        // Arrange
        var log = new ApiKeyUsageLog(_time);
        log.Record(KeyId);

        // Act
        log.Take();

        // Assert
        log.Take().Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Write_That_Failed_Its_Uses_Join_The_Ones_Since()
    {
        // Arrange
        var log = new ApiKeyUsageLog(_time);
        log.Record(KeyId);
        var failed = log.Take();
        _time.Advance(TimeSpan.FromSeconds(3));
        log.Record(KeyId);

        // Act
        log.Add(failed);

        // Assert
        log.Take().Should().Equal(new ApiKeyUsage(KeyId, _time.GetUtcNow(), 2));
    }
}
