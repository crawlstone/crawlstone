using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

public class ProjectBoundaryTests : UnitTestBase
{
    private const string Engine = "Crawlstone.Engine";

    private const string EngineTests = "Crawlstone.Engine.Tests";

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
    public void What_Hosts_Share_References_No_Host()
    {
        // Act
        var references = ProjectFiles.ReferencesOf("Crawlstone.Dashboard");

        // Assert
        references.Should().Equal("Crawlstone.Engine", "Crawlstone.Ui");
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
    public void No_Project_Links_The_Sources_Of_Another()
    {
        // Act
        var links = ProjectFiles.Names
            .SelectMany(project => ProjectFiles.SourcesLinkedBy(project).Select(source => $"{project} links {source}"))
            .ToList();

        // Assert
        links.Should().BeEmpty(Listings.Of(links));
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
        projects.Should().Contain([EngineTests, "Crawlstone.Tests", "Crawlstone.Ui.Tests"]);
    }
}
