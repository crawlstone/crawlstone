using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Compat.Support;

namespace Crawlstone.Engine.Tests.Features.Compat.Requests;

public class CompatJsonTests : UnitTestBase
{
    private readonly OptionsMapping _mapping = new();

    // The reader writes a name with signs as `['X.Caller']`, and a quote within it as `\'`
    [Theory]
    [InlineData("X-Caller", "headers.X-Caller")]
    [InlineData("X.Caller", "headers.X.Caller")]
    [InlineData("Authorization: Bearer geheim", "headers.Authorization…")]
    [InlineData("Authorization:geheim", "headers.Authorization…")]
    [InlineData("Authorization=geheim", "headers.Authorization…")]
    [InlineData("X.Caller: geheim", "headers.X.Caller…")]
    [InlineData("X'] geheim", "headers.X…")]
    [InlineData("X'].geheim", "headers.X…")]
    [InlineData("X'].geheim['a", "headers.X…")]
    [InlineData("X\"geheim", "headers.X…")]
    [InlineData("X[0]geheim", "headers.X…")]
    [InlineData("X[0].geheim", "headers.X…")]
    [InlineData("X].geheim", "headers.X…")]
    [InlineData("X\\geheim", "headers.X…")]
    [InlineData("X\n.geheim", "headers.X…")]
    [InlineData("X\u2028geheim", "headers.X…")]
    [InlineData("X\0geheim", "headers.X…")]
    [InlineData(": geheim", "headers.…")]
    [InlineData("", "headers")]
    public async Task Given_A_Header_Whose_Value_Is_No_Text_Its_Name_Is_Told_As_Far_As_It_Is_One(
        string name, string told)
    {
        // Act
        var refusal = await RefusalOfAsync(name);

        // Assert
        refusal.Details!.Keys.Should().Equal(told);
        refusal.Message.Should().Be($"`{told}` has a value Crawlstone cannot read.");
    }

    [Fact]
    public async Task Given_A_Name_Without_An_End_It_Is_Cut()
    {
        // Act
        var refusal = await RefusalOfAsync(new string('a', 5_000));

        // Assert
        refusal.Message.Should().StartWith($"`headers.{new string('a', 50)}…` ");
    }

    private async Task<CrawlstoneError> RefusalOfAsync(string name)
    {
        var headers = new Dictionary<string, int>
        {
            [name] = 5
        };

        var refusal = await _mapping.RefusalOfAsync(JsonSerializer.Serialize(new { headers }), Ct);
        return refusal!;
    }
}
