using Crawlstone.Engine.Firecrawl.Parse;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Tests.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Parse;

public class UploadRoomTests : UnitTestBase
{
    private readonly UploadRoom _room = new();

    [Fact]
    public void Given_A_Key_With_All_Its_Room_It_Is_Refused_And_Others_Are_Not()
    {
        // Arrange
        var key = Key(1);
        _room.Take(key, UploadRoom.MaxBytesOfKey);

        // Act
        var own = Record.Exception(() => _room.Take(key, 1));
        var other = Record.Exception(() => _room.Take(Key(2), 1));

        // Assert
        own.Assert.Refused(ErrorCode.RateLimited);
        other.Should().BeNull();
    }

    [Fact]
    public void Given_All_Room_Taken_Every_Key_Is_Refused()
    {
        // Arrange
        _room.Take(Key(1), UploadRoom.MaxBytesOfKey);
        _room.Take(Key(2), UploadRoom.MaxBytesOfKey);

        // Act
        var refused = Record.Exception(() => _room.Take(Key(3), 1));

        // Assert
        refused.Assert.Refused(ErrorCode.RateLimited);
    }

    [Fact]
    public void Given_A_File_That_Is_Gone_Its_Room_Is_Free_Once()
    {
        // Arrange
        var key = Key(1);
        var first = _room.Take(key, UploadRoom.MaxBytesOfKey);

        // Act
        first.Dispose();
        first.Dispose();
        _room.Take(key, UploadRoom.MaxBytesOfKey);
        var refused = Record.Exception(() => _room.Take(key, 1));

        // Assert
        refused.Assert.Refused(ErrorCode.RateLimited);
    }

    private static Caller Key(int number) => new(CallerKind.ApiKey, new Guid(number, 0, 0, new byte[8]), "Key");
}
