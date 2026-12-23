using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

// The structure rules of csharp-code-structure over the production code, without exemptions
public class SourceConventionTests : UnitTestBase
{
    private const string Sample = "src/Crawlstone/Features/Sample.cs";

    [Fact]
    public void Production_Code_Keeps_The_Structure()
    {
        // Act
        var violations = SourceFiles.Production
            .SelectMany(file => SourceRules.Violations(file, SourceFiles.Lines(file)))
            .ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Sources_Exist_To_Check()
    {
        // Act
        var files = SourceFiles.Production;

        // Assert
        files.Should().Contain("src/Crawlstone/Program.cs");
        files.Should().NotContain(file => file.StartsWith("src/Crawlstone.Tests/"));
    }

    [Theory]
    [InlineData("#region Members")]
    [InlineData("    #endregion")]
    [InlineData("if (value == null) return;")]
    [InlineData("if (null != value) return;")]
    [InlineData("    // One line\n    // and a second one")]
    [InlineData("public sealed class Other;")]
    [InlineData("public enum SampleKind;")]
    [InlineData("internal readonly record struct Other(int Value);")]
    [InlineData("namespace Crawlstone.Features.Other;")]
    [InlineData("    private static Task SaveAsync(IDocumentSession session) => session.SaveChangesAsync();")]
    [InlineData("    public static void Log(string text, ILogger<Sample> logger) => logger.Log(text);")]
    [InlineData("    public void Add(int a, int b, int c, int d, int e)")]
    [InlineData("    public void Add(\n        int a, int b,\n        int c, int d, int e)")]
    public void Given_A_Broken_Rule_It_Is_Reported(string source)
    {
        // Act
        var violations = SourceRules.Violations(Sample, source.Split('\n'));

        // Assert
        violations.Should().ContainSingle();
    }

    [Theory]
    [InlineData("if (value is null) return;")]
    [InlineData("var text = \"value == null\";")]
    [InlineData("return value; // value == null never happens")]
    [InlineData("/// <summary>One line")]
    [InlineData("/// <summary>One line\n/// and a second one.</summary>")]
    [InlineData("// One comment\n\n// Another one")]
    [InlineData("public sealed partial class Sample;")]
    [InlineData("    private sealed record Nested(int A, int B, int C, int D, int E);")]
    [InlineData("    public Sample(int a, int b, int c, int d, int e)")]
    [InlineData("namespace Crawlstone.Features;")]
    [InlineData("    private Task SaveAsync(IDocumentSession session) => session.SaveChangesAsync();")]
    [InlineData("    private static partial void LogFailed(ILogger logger, string sql);")]
    [InlineData("    public Task AddAsync(int a, int b, int c, int d, CancellationToken cancellationToken)")]
    [InlineData("    public void Add(Dictionary<int, string> a, (int X, int Y) b, int c, int d)")]
    public void Given_The_Structure_Kept_Nothing_Is_Reported(string source)
    {
        // Act
        var violations = SourceRules.Violations(Sample, source.Split('\n'));

        // Assert
        violations.Should().BeEmpty();
    }

    [Theory]
    [InlineData(120, 0)]
    [InlineData(121, 1)]
    public void Given_A_Line_Only_Past_120_Columns_It_Is_Reported(int columns, int count)
    {
        // Act
        var violations = SourceRules.Violations(Sample, [new string('x', columns)]);

        // Assert
        violations.Should().HaveCount(count);
    }

    [Theory]
    [InlineData(15, 0)]
    [InlineData(16, 1)]
    public void Given_A_Composition_Root_Only_Past_15_Lines_It_Is_Reported(int lines, int count)
    {
        // Act
        var violations = SourceRules.Violations(
            "src/Crawlstone/Program.cs", [.. Enumerable.Repeat("app.Run();", lines)]);

        // Assert
        violations.Should().HaveCount(count);
    }

    [Theory]
    [InlineData("src/Crawlstone/Features/SampleEndpoint.cs")]
    [InlineData("src/Crawlstone/Features/SampleHandler.cs")]
    public void Given_A_Handlers_Static_Method_It_May_Take_A_Service(string file)
    {
        // Arrange
        const string method = "    public static Task Handle(Sample cmd, IDocumentSession session) => Task.CompletedTask;";

        // Act
        var violations = SourceRules.Violations(file, [method]);

        // Assert
        violations.Should().BeEmpty();
    }
}
