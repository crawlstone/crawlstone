using Crawlstone.Engine.Extraction.Models;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Extraction.Models;

public class FormRecordTests : UnitTestBase
{
    private readonly FakeTimeProvider _clock = new();

    [Fact]
    public void Given_A_Refusal_The_Form_Is_Left_Out_For_An_Hour()
    {
        // Arrange
        var record = new FormRecord(_clock);

        // Act
        record.Refused();
        var isRefusedAtOnce = record.IsRefused;
        _clock.Advance(TimeSpan.FromHours(1));

        // Assert
        isRefusedAtOnce.Should().BeTrue();
        record.IsRefused.Should().BeFalse();
    }

    [Fact]
    public void Given_A_Form_Taken_After_A_Refusal_The_Refusal_Is_Forgotten()
    {
        // Arrange
        var record = new FormRecord(_clock);

        // Act
        record.Refused();
        record.Taken();

        // Assert
        record.IsRefused.Should().BeFalse();
    }
}
