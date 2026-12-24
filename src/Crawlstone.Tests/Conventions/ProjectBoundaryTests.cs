using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

public class ProjectBoundaryTests : UnitTestBase
{
    private const string Engine = "Crawlstone.Engine";

    private const string EngineTests = "Crawlstone.Engine.Tests";

    // The contract tests built a second time against the oldest SDK, the one project that links sources
    private const string SdkFloor = "Crawlstone.Engine.Tests.SdkFloor";

    [Fact]
    public void The_Engine_References_Neither_The_Host_Nor_The_Design_System()
    {
        // Act
        var references = ProjectFiles.ReferencesOf(Engine);

        // Assert
        references.Should().NotContain("Crawlstone");
        references.Should().NotContain("Crawlstone.Ui");
    }

    [Fact]
    public void No_Test_Project_References_Another()
    {
        // Act
        var references = ProjectFiles.TestProjects
            .SelectMany(project => ProjectFiles.ReferencesOf(project)
                .Where(ProjectFiles.IsTestProject)
                .Select(reference => $"{project} references {reference}"))
            .ToList();

        // Assert
        references.Should().BeEmpty(Listings.Of(references));
    }

    [Fact]
    public void Only_The_Sdk_Floor_Links_The_Sources_Of_Another_Project()
    {
        // Act
        var links = ProjectFiles.Names
            .SelectMany(project => ProjectFiles.SourcesLinkedBy(project).Select(source => $"{project} links {source}"))
            .ToList();

        // Assert
        links.Should().Equal($"{SdkFloor} links {EngineTests}");
    }

    [Fact]
    public void The_Engine_Shows_Its_Internals_To_Its_Tests_Alone()
    {
        // Act
        var friends = ProjectFiles.InternalsShownBy(Engine);

        // Assert
        friends.Should().Equal(EngineTests);
    }

    [Fact]
    public void Every_Test_Project_Is_Among_Those_Read()
    {
        // Act
        var projects = ProjectFiles.TestProjects;

        // Assert
        projects.Should().Contain([EngineTests, SdkFloor, "Crawlstone.Tests", "Crawlstone.Ui.Tests"]);
    }
}
