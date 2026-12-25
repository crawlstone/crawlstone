using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Tests.Features.Jobs.Support;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings;

public class SectionOptionsTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public void Every_Editable_Setting_Is_A_Text_Property_Of_Its_Options()
    {
        // Arrange
        var all = Service<IEnumerable<ISectionOptions>>().ToList();

        // Act
        var read = () => all
            .SelectMany(options => options.Section.Settings.Select(options.DefaultOf))
            .ToList();

        // Assert
        all.Should().Contain(options => options.Section.Key == LlmOptions.Section);
        read.Should().NotThrow();
    }
}
