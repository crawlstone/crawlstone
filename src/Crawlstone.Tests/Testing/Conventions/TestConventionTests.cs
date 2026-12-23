namespace Crawlstone.Tests.Testing.Conventions;

public class TestConventionTests
{
    public static TheoryData<string> BannedCalls { get; } = [.. ConventionViolations.BannedCalls.Keys];

    [Fact]
    public void Every_Test_Is_Named_Given_State_And_Outcome_Or_The_Outcome_Alone()
    {
        // Act
        var violations = ConventionViolations.Names().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_Test_Declaration_Fits_120_Columns()
    {
        // Act
        var violations = ConventionViolations.LongDeclarations().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_Test_Class_Lives_In_A_File_Named_After_It_In_Its_Namespace_Folder()
    {
        // Act
        var violations = ConventionViolations.Misplaced().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Testing_And_Support_Folders_Hold_No_Test_Class()
    {
        // Act
        var violations = ConventionViolations.TestsInSharedFolders().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Test_Bodies_Carry_No_Comments_But_Arrange_Act_And_Assert()
    {
        // Act
        var violations = ConventionViolations.Comments().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_Helper_Lives_In_Testing_Or_In_Its_Slices_Support_Folder()
    {
        // Act
        var violations = ConventionViolations.SupportOutsideSupport().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Theory]
    [InlineData("await AlbaHost.For<Program>()", true)]
    [InlineData("new AlbaHost(builder)", true)]
    [InlineData("new WebApplicationFactory<Program>()", true)]
    [InlineData("class OwnFactory : WebApplicationFactory<Program>", true)]
    [InlineData("class OwnTests(WebApplicationFactory<Program> factory)", true)]
    [InlineData("public sealed class FailingStartFactory : WebApplicationFactory<Program>", false)]
    [InlineData("await TestHost.StartAsync(Configure)", false)]
    public void Given_A_Way_To_Start_A_Host_Only_Those_That_End_It_Are_Free(string line, bool isBanned)
    {
        // Act
        var isFound = ConventionViolations.BannedCalls["raw host"].Pattern.IsMatch(line);

        // Assert
        isFound.Should().Be(isBanned);
    }

    [Theory]
    [MemberData(nameof(BannedCalls))]
    public void A_Banned_Call_Stays_Out_Of_The_Tests(string call)
    {
        // Act
        var violations = ConventionViolations.Banned(call).ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_Test_Project_Has_Tests_The_Conventions_Read()
    {
        // Act
        var read = TestSources.TestMethods.Select(method => TestSources.ProjectOf(method.File)).Distinct();

        // Assert
        read.Should().BeEquivalentTo(TestSources.Projects);
    }

    [Fact]
    public void Every_Test_Project_Is_In_The_Solution()
    {
        // Act
        var missing = TestSources.Projects.Except(TestSources.SolutionProjects).ToList();

        // Assert
        missing.Should().BeEmpty(Listings.Of(missing));
    }
}
