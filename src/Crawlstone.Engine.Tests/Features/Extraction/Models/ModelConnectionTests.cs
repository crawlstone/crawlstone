using Crawlstone.Engine.Features.Extraction.Models;
using Crawlstone.Engine.Tests.Features.Extraction.Support;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Extraction.Models;

public class ModelConnectionTests : UnitTestBase
{
    private readonly FakeTimeProvider _clock = new();

    [Fact]
    public void Given_A_Refusal_Schemas_Are_Left_Out_For_An_Hour()
    {
        // Arrange
        var connection = NewConnection();

        // Act
        connection.SchemaRefused();
        var isRefusedAtOnce = connection.RefusesSchemas;
        _clock.Advance(TimeSpan.FromHours(1));

        // Assert
        isRefusedAtOnce.Should().BeTrue();
        connection.RefusesSchemas.Should().BeFalse();
    }

    [Fact]
    public void Given_A_Schema_Taken_After_A_Refusal_The_Refusal_Is_Forgotten()
    {
        // Arrange
        var connection = NewConnection();

        // Act
        connection.SchemaRefused();
        connection.SchemaTaken();

        // Assert
        connection.RefusesSchemas.Should().BeFalse();
    }

    private ModelConnection NewConnection()
    {
        var address = new ModelAddress(new Uri("http://model.test/v1"), "", Data.Of<ExtractionTestData>().Model);

        return new ModelConnection(address, new ScriptedChatClient(), _clock);
    }
}
