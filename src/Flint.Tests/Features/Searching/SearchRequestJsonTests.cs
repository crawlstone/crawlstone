using System.Text.Json;
using Flint.Features.Searching;
using Flint.Infrastructure.Json;

namespace Flint.Tests.Features.Searching;

public class SearchRequestJsonTests : UnitTestBase
{
    [Fact]
    public void Given_A_Query_Alone_The_Rest_Is_The_Plans_Default()
    {
        // Act
        var request = JsonSerializer.Deserialize<SearchRequest>("{\"query\":\"flint\"}", FlintJson.Options)!;

        // Assert
        request.Limit.Should().Be(10);
        request.Sources.Should().Equal(SearchSource.Web);
        request.TimeoutMs.Should().Be(60_000);
        request.SafeSearch.Should().BeFalse();
        request.Scrape.Should().BeNull();
    }

    [Fact]
    public void Given_A_Location_The_Native_Request_Refuses_It()
    {
        // Act
        var read = () => JsonSerializer.Deserialize<SearchRequest>(
            """{ "query": "flint", "location": "Vienna" }""", FlintJson.Options);

        // Assert
        read.Should().Throw<JsonException>();
    }

    [Fact]
    public void Given_A_Location_Of_The_Facade_The_Native_Contract_Does_Not_Show_It()
    {
        // Arrange
        var request = new SearchRequest
        {
            Query = "flint",
            Location = "Vienna"
        };

        // Act
        var json = JsonSerializer.Serialize(request, FlintJson.Options);

        // Assert
        json.Should().NotContain("Vienna");
    }

    [Theory]
    [InlineData("\"week\"")]
    [InlineData("{\"from\":\"2026-01-01\",\"to\":\"2026-02-01\"}")]
    public void Given_A_Time_Range_Reading_And_Writing_It_Keeps_It(string json)
    {
        // Act
        var range = JsonSerializer.Deserialize<TimeRange>(json, FlintJson.Options);
        var written = JsonSerializer.Serialize(range, FlintJson.Options);

        // Assert
        written.Should().Be(json);
    }

    [Theory]
    [InlineData("\"hour\"")]
    [InlineData("{\"since\":\"2026-01-01\"}")]
    public void Given_A_Time_Range_Nothing_Means_It_Is_Refused(string json)
    {
        // Act
        var read = () => JsonSerializer.Deserialize<TimeRange>(json, FlintJson.Options);

        // Assert
        read.Should().Throw<JsonException>();
    }
}
