using Flint.Tests.Conventions.Support;
using Flint.Tests.Testing.Conventions;

namespace Flint.Tests.Conventions;

public class FeatureLayerTests : UnitTestBase
{
    [Fact]
    public void A_Feature_Names_Lower_Ones_Only()
    {
        // Act
        var violations = SourceFiles.ProductionAndMarkup
            .Except(FeatureLayers.Owed)
            .SelectMany(file => FeatureLayers.Violations(file, SourceFiles.Lines(file)))
            .ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Only_What_The_Map_Owes_Is_Left_Out()
    {
        // Act
        var violations = FeatureLayers.Owed
            .Select(file => FeatureLayers.Violations(file, SourceFiles.Lines(file)).ToList())
            .ToList();

        // Assert
        violations.Should().OnlyContain(found => found.Count > 0);
        violations.SelectMany(found => found).Should().OnlyContain(violation => violation.Contains("may not name Jobs"));
    }

    [Fact]
    public void Every_Feature_Has_A_Layer()
    {
        // Act
        var features = FeatureLayers.Folders;

        // Assert
        FeatureLayers.Known.Should().Equal(features);
    }

    [Theory]
    [InlineData("src/Flint/Features/Fetching/Sample.cs", "using Flint.Features.Scraping;")]
    [InlineData("src/Flint/Features/Fetching/Sample.cs", "using static Flint.Features.Jobs.PageKey;")]
    [InlineData("src/Flint/Features/Content/Sample.cs", "    private Flint.Features.Extraction.Sample _sample;")]
    [InlineData("src/Flint/Features/Jobs/Pages/Sample.razor", "@using Flint.Features.Compat.Requests")]
    [InlineData("src/Flint/Features/Extraction/Sample.cs", "using Flint.Features.Scraping;")]
    [InlineData("src/Flint/Features/Fetching/Sample.cs", "var key = Jobs.PageKey.Of(url);")]
    [InlineData("src/Flint/Features/Fetching/Sample.cs", "var key = Features.Jobs.PageKey.Of(url);")]
    [InlineData("src/Flint/Features/Jobs/Sample.razor", "<Part Text=\"@Flint.Features.Compat.Sample.Text\" />")]
    [InlineData("src/Flint/Features/_Imports.razor", "@using Flint.Features.Jobs")]
    [InlineData("src/Flint/Infrastructure/Blobs/Sample.cs", "using Flint.Features.Settings;")]
    public void Given_A_Higher_Feature_Named_It_Is_Reported(string file, string line)
    {
        // Act
        var violations = FeatureLayers.Violations(file, [line]);

        // Assert
        violations.Should().ContainSingle();
    }

    [Theory]
    [InlineData("src/Flint/Features/Scraping/Sample.cs", "using Flint.Features.Fetching;")]
    [InlineData("src/Flint/Features/Scraping/Sample.cs", "using Flint.Features.Scraping.Requests;")]
    [InlineData("src/Flint/Features/Extraction/Sample.cs", "using Flint.Features.Content;")]
    [InlineData("src/Flint/Infrastructure/Errors/Sample.cs", "var failure = context.Features.Get<Failure>();")]
    [InlineData("src/Flint/Features/Fetching/Sample.cs", "var span = Activity.Current;")]
    [InlineData("src/Flint/Infrastructure/Blobs/Sample.cs", "using Flint.Infrastructure.Settings;")]
    [InlineData("src/Flint/Features/Fetching/Sample.cs", "// As Flint.Features.Scraping does")]
    [InlineData("src/Flint/Features/FeatureRegistration.cs", "using Flint.Features.Compat;")]
    [InlineData("src/Flint/Components/Words/Sample.cs", "using Flint.Features.Jobs;")]
    public void Given_A_Lower_Feature_Named_Nothing_Is_Reported(string file, string line)
    {
        // Act
        var violations = FeatureLayers.Violations(file, [line]);

        // Assert
        violations.Should().BeEmpty();
    }
}
