using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

public class FeatureLayerTests : UnitTestBase
{
    [Fact]
    public void A_Feature_Names_Lower_Ones_Only()
    {
        // Act
        var violations = SourceFiles.ProductionAndMarkup
            .SelectMany(file => FeatureLayers.Violations(file, SourceFiles.Lines(file)))
            .ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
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
    [InlineData("src/Crawlstone.Engine/Features/Fetching/Sample.cs", "using Crawlstone.Engine.Features.Scraping;")]
    [InlineData(
        "src/Crawlstone.Engine/Features/Fetching/Sample.cs", "using static Crawlstone.Engine.Features.Jobs.PageKey;")]
    [InlineData(
        "src/Crawlstone.Engine/Features/Content/Sample.cs",
        "    private Crawlstone.Engine.Features.Extraction.Sample _sample;")]
    [InlineData("src/Crawlstone/Components/Jobs/Sample.razor", "@using Crawlstone.Engine.Features.Compat.Requests")]
    [InlineData("src/Crawlstone.Engine/Features/Extraction/Sample.cs", "using Crawlstone.Engine.Features.Scraping;")]
    [InlineData("src/Crawlstone.Engine/Features/Fetching/Sample.cs", "var key = Jobs.PageKey.Of(url);")]
    [InlineData("src/Crawlstone.Engine/Features/Fetching/Sample.cs", "var key = Features.Jobs.PageKey.Of(url);")]
    [InlineData(
        "src/Crawlstone/Components/Jobs/Sample.razor", "<Part Text=\"@Crawlstone.Components.Playground.Sample.Text\" />")]
    [InlineData("src/Crawlstone/Components/Jobs/Sample.razor.cs", "var text = Components.Playground.Sample.Text;")]
    [InlineData("src/Crawlstone/Jobs/Formats/Sample.cs", "using Crawlstone.Playground.Runs;")]
    [InlineData("src/Crawlstone/ApiKeys/Formats/Sample.cs", "var text = Jobs.Formats.JobWords.Of(job);")]
    [InlineData("src/Crawlstone/Components/ApiKeys/_Imports.razor", "@using Crawlstone.Jobs.Formats")]
    [InlineData("src/Crawlstone/Components/_Imports.razor", "@using Crawlstone.Engine.Features.Jobs")]
    [InlineData("src/Crawlstone/Components/_Imports.razor", "@using Crawlstone.Jobs.Formats")]
    [InlineData("src/Crawlstone/Components/_Imports.razor", "@using Crawlstone.Components.Jobs")]
    [InlineData("src/Crawlstone.Engine/Infrastructure/Blobs/Sample.cs", "using Crawlstone.Engine.Features.Settings;")]
    [InlineData("src/Crawlstone/Security/SignIn/Sample.cs", "using Crawlstone.Engine.Features.Settings;")]
    [InlineData("src/Crawlstone/Common/Dashboard/Sample.cs", "var key = Features.Jobs.PageKey.Of(url);")]
    [InlineData("src/Crawlstone/Security/SignIn/Sample.cs", "using Crawlstone.Components.Jobs;")]
    [InlineData("src/Crawlstone/Security/SignIn/Sample.cs", "var text = Jobs.Formats.JobWords.Of(job);")]
    [InlineData("src/Crawlstone/Common/Dashboard/Sample.cs", "var text = Crawlstone.Jobs.Formats.JobWords.Of(job);")]
    [InlineData(
        "src/Crawlstone/Components/Jobs/Sample.razor",
        "@code {\n    private const string All = \"*/*\";\n    private string _text = Components.Playground.Sample.Text;\n}")]
    public void Given_A_Higher_Feature_Named_It_Is_Reported(string file, string line)
    {
        // Act
        var violations = FeatureLayers.Violations(file, line.Split('\n'));

        // Assert
        violations.Should().ContainSingle();
    }

    [Theory]
    [InlineData("src/Crawlstone.Engine/Features/Scraping/Sample.cs", "using Crawlstone.Engine.Features.Fetching;")]
    [InlineData(
        "src/Crawlstone.Engine/Features/Scraping/Sample.cs", "using Crawlstone.Engine.Features.Scraping.Requests;")]
    [InlineData("src/Crawlstone.Engine/Features/Extraction/Sample.cs", "using Crawlstone.Engine.Features.Content;")]
    [InlineData(
        "src/Crawlstone.Engine/Infrastructure/Errors/Sample.cs", "var failure = context.Features.Get<Failure>();")]
    [InlineData("src/Crawlstone.Engine/Features/Fetching/Sample.cs", "var span = Activity.Current;")]
    [InlineData(
        "src/Crawlstone.Engine/Infrastructure/Blobs/Sample.cs", "using Crawlstone.Engine.Infrastructure.Settings;")]
    [InlineData("src/Crawlstone.Engine/Features/Fetching/Sample.cs", "// As Crawlstone.Engine.Features.Scraping does")]
    [InlineData("src/Crawlstone.Engine/Features/FeatureRegistration.cs", "using Crawlstone.Engine.Features.Compat;")]
    [InlineData("src/Crawlstone/Common/Formats/Sample.cs", "using Crawlstone.Engine.Features.Jobs;")]
    [InlineData("src/Crawlstone/Components/Playground/Sample.razor", "@using Crawlstone.Jobs.Formats")]
    [InlineData("src/Crawlstone/Components/Jobs/Sample.razor", "@using Crawlstone.Jobs.Formats")]
    [InlineData("src/Crawlstone/Components/Layout/Sample.razor", "@using Crawlstone.Components.Jobs")]
    [InlineData("src/Crawlstone/Components/Pages/Sample.razor", "@using Crawlstone.Components.Jobs")]
    [InlineData("src/Crawlstone/Components/Shared/Sample.razor", "@using Crawlstone.Jobs.Formats")]
    [InlineData("src/Crawlstone/Components/Gallery/Sample.razor", "@using Crawlstone.Playground.Runs")]
    [InlineData("src/Crawlstone/Program.cs", "using Crawlstone.Playground;")]
    public void Given_A_Lower_Feature_Named_Nothing_Is_Reported(string file, string line)
    {
        // Act
        var violations = FeatureLayers.Violations(file, [line]);

        // Assert
        violations.Should().BeEmpty();
    }
}
