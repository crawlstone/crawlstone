using System.IO.Pipelines;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Http;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Fetching.Http;

public class BodyReaderTests : UnitTestBase
{
    private readonly Pipe _pipe = new();

    private readonly FakeTimeProvider _time = new();

    private BodyReader Reader => new(new NetworkClock(_time));

    [Fact]
    public async Task Given_Fifteen_Seconds_Without_A_Byte_It_Gives_Up()
    {
        // Arrange
        var read = ReadAsync(new BodyLimit(100));
        var give = () => read as Task;

        // Act
        _time.Advance(BodyReader.IdleLimit);

        // Assert
        await give.Assert.FailsWithAsync(ErrorCode.Timeout);
    }

    [Fact]
    public async Task Given_A_Byte_Now_And_Then_The_Limit_Starts_Over()
    {
        // Arrange
        var almost = BodyReader.IdleLimit - TimeSpan.FromSeconds(1);
        var reader = new SignallingStream(_pipe.Reader.AsStream());
        var read = Reader.ReadAsync(reader, new BodyLimit(100), Ct);

        // Act
        for (var part = 0; part < 3; part++)
        {
            await reader.Reading.WaitAsync(Ct);
            _time.Advance(almost);
            await _pipe.Writer.WriteAsync(new byte[] { 1 }, Ct);
        }

        await _pipe.Writer.CompleteAsync();
        var body = await read;

        // Assert
        body.Should().HaveCount(3);
    }

    [Theory]
    [InlineData(99)]
    [InlineData(100)]
    public async Task Given_A_Body_Within_The_Limit_It_Is_Read_Whole(int length)
    {
        // Arrange
        await FillAsync(length);

        // Act
        var body = await ReadAsync(new BodyLimit(100));

        // Assert
        body.Should().HaveCount(length);
    }

    [Fact]
    public async Task Given_A_Byte_Over_The_Limit_It_Is_Too_Large()
    {
        // Arrange
        await FillAsync(101);
        var read = () => ReadAsync(new BodyLimit(100)) as Task;

        // Act & Assert
        await read.Assert.FailsWithAsync(ErrorCode.TooLarge);
    }

    [Fact]
    public async Task Given_A_Limit_That_Cuts_Off_The_Beginning_Is_Kept()
    {
        // Arrange
        await FillAsync(101);

        // Act
        var body = await ReadAsync(new BodyLimit(100, CutsOff: true));

        // Assert
        body.Should().HaveCount(100);
    }

    private Task<byte[]> ReadAsync(BodyLimit limit) => Reader.ReadAsync(_pipe.Reader.AsStream(), limit, Ct);

    private async Task FillAsync(int length)
    {
        await _pipe.Writer.WriteAsync(new byte[length], Ct);
        await _pipe.Writer.CompleteAsync();
    }
}
