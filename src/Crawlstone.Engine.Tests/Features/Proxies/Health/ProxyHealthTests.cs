using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Proxies.Health;

namespace Crawlstone.Engine.Tests.Features.Proxies.Health;

public class ProxyHealthTests : UnitTestBase
{
    private static readonly DateTimeOffset Now = new(2026, 11, 2, 8, 30, 0, TimeSpan.Zero);

    private static readonly Guid Id = Guid.CreateVersion7(Now);

    private readonly ProxiesOptions _options = new();

    [Theory]
    [InlineData(2, null)]
    [InlineData(3, 10)]
    public void Given_Failures_In_A_Row_The_Proxy_Rests_After_The_Third(int failures, int? minutes)
    {
        // Act
        var health = AfterFailures(new ProxyHealth(Id), failures, Now);

        // Assert
        health.Failures.Should().Be(failures);
        health.RestUntil.Should().Be(minutes is { } rest ? Now.AddMinutes(rest) : null);
    }

    [Fact]
    public void Given_Failures_With_A_Success_Between_The_Count_Starts_Again()
    {
        // Arrange
        var change = Failed(Now)
            .Then(Failed(Now))
            .Then(ProxyHealthChange.Success(Id, Now))
            .Then(Failed(Now));

        // Act
        var health = AfterFailures(new ProxyHealth(Id), 2, Now).Plus(change, _options, Now);

        // Assert
        health.Failures.Should().Be(5);
        health.IsResting.Should().BeFalse();
        health.FailuresInARow.Should().Be(1);
    }

    [Fact]
    public void Given_Failed_Tests_Each_Rest_Is_Twice_As_Long_Up_To_Two_Hours()
    {
        // Arrange
        var health = AfterFailures(new ProxyHealth(Id), 3, Now);
        var rests = new List<double>();
        var failed = Failed(Now) with
        {
            IsCertain = true,
            Check = FailedCheck(),
            TestedSince = Now
        };

        // Act
        for (var test = 0; test < 5; test++)
        {
            health = health.Plus(failed, _options, Now);
            rests.Add((health.RestUntil!.Value - Now).TotalMinutes);
        }

        // Assert
        rests.Should().Equal(20, 40, 80, 120, 120);
    }

    [Fact]
    public void Given_A_Resting_Proxy_Requests_Still_On_Their_Way_Do_Not_Prolong_The_Rest()
    {
        // Arrange
        var resting = AfterFailures(new ProxyHealth(Id), 3, Now);

        // Act
        var health = AfterFailures(resting, 5, Now.AddMinutes(1));

        // Assert
        health.Rests.Should().Be(1);
        health.RestUntil.Should().Be(resting.RestUntil);
    }

    [Theory]
    [InlineData(2, false, null)]
    [InlineData(3, false, 10)]
    [InlineData(2, true, null)]
    [InlineData(3, true, 60)]
    public void Given_Suspicions_Whose_Tests_Fail_The_Proxy_Rests_After_The_Third(
        int failures, bool isWrongPassword, int? minutes)
    {
        // Arrange
        var failed = ProxyHealthChange.Failure(Id, Now, "Can't be reached", isWrongPassword) with
        {
            IsCertain = false,
            Check = FailedCheck(),
            TestedSince = Now
        };

        // Act
        var health = Enumerable
            .Range(0, failures)
            .Aggregate(new ProxyHealth(Id), (known, _) => known.Plus(failed, _options, Now));

        // Assert
        health.RestUntil.Should().Be(minutes is { } rest ? Now.AddMinutes(rest) : null);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Given_Failures_Of_One_Write_A_Certain_One_Counts_Unless_The_Proxy_Worked_Since(
        bool hasWorked, bool isResting)
    {
        // Arrange
        var certain = Failed(Now) with
        {
            IsCertain = true
        };

        var change = hasWorked
            ? certain.Then(ProxyHealthChange.Success(Id, Now)).Then(Failed(Now))
            : certain.Then(Failed(Now));

        // Act
        var health = new ProxyHealth(Id).Plus(change, _options, Now);

        // Assert
        health.IsResting.Should().Be(isResting);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(1, 2)]
    public void Given_A_Failed_Test_Only_One_Begun_After_The_Rest_Makes_It_Longer(int minutes, int rests)
    {
        // Arrange
        var resting = AfterFailures(new ProxyHealth(Id), 3, Now);
        var failed = Failed(Now.AddMinutes(2)) with
        {
            IsCertain = true,
            Check = FailedCheck(),
            TestedSince = Now.AddMinutes(minutes)
        };

        // Act
        var health = resting.Plus(failed, _options, Now.AddMinutes(2));

        // Assert
        health.Failures.Should().Be(4);
        health.Rests.Should().Be(rests);
    }

    [Fact]
    public void Given_A_Refused_Password_The_Proxy_Rests_For_An_Hour_At_Once()
    {
        // Arrange
        var refused = ProxyHealthChange.Failure(Id, Now, ProxyHealth.WrongPassword, isWrongPassword: true);

        // Act
        var health = new ProxyHealth(Id).Plus(refused, _options, Now);

        // Assert
        health.RestUntil.Should().Be(Now.AddHours(1));
        health.LastError.Should().Be("Rejected the credentials");
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(1, false)]
    public void Given_A_Success_Only_One_After_The_Rest_Began_Ends_It(int minutes, bool isResting)
    {
        // Arrange
        var resting = AfterFailures(new ProxyHealth(Id), 3, Now);
        var success = ProxyHealthChange.Success(Id, Now.AddMinutes(minutes));

        // Act
        var health = resting.Plus(success, _options, Now.AddMinutes(1));

        // Assert
        health.IsResting.Should().Be(isResting);
    }

    [Theory]
    [InlineData(-1, 2)]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    public void Given_A_Success_Written_Late_It_Forgives_Only_What_Failed_Before_It(int minutes, int failuresInARow)
    {
        // Arrange
        var failing = AfterFailures(new ProxyHealth(Id), 2, Now);
        var success = ProxyHealthChange.Success(Id, Now.AddMinutes(minutes));

        // Act
        var health = failing.Plus(success, _options, Now.AddMinutes(2));

        // Assert
        health.Successes.Should().Be(1);
        health.FailuresInARow.Should().Be(failuresInARow);
        health.LastError.Should().Be(failuresInARow == 0 ? null : "Can't be reached");
    }

    [Fact]
    public void Given_A_Passed_Test_Older_Than_The_Last_Failure_The_Rest_Goes_On()
    {
        // Arrange
        var resting = AfterFailures(new ProxyHealth(Id), 3, Now);
        var passed = ProxyHealthChange.Success(Id, Now.AddMinutes(-1)) with
        {
            Check = new ProxyCheck(Now.AddMinutes(-1), true, "The test page answered", TimeSpan.Zero)
        };

        // Act
        var health = resting.Plus(passed, _options, Now);

        // Assert
        health.IsResting.Should().BeTrue();
        health.LastCheck!.Passed.Should().BeTrue();
    }

    [Fact]
    public void Given_Uses_Over_Two_Days_The_Hours_Of_The_Last_One_Are_Kept()
    {
        // Arrange
        var health = new ProxyHealth(Id)
            .Plus(ProxyHealthChange.Success(Id, Now.AddHours(-30)), _options, Now.AddHours(-30))
            .Plus(Failed(Now.AddHours(-2)), _options, Now.AddHours(-2));

        // Act
        var today = health.Plus(ProxyHealthChange.Success(Id, Now).Then(Failed(Now)), _options, Now);

        // Assert
        today.Successes.Should().Be(2);
        today.Hours.Should().Equal(
            new ProxyHour(Now.AddMinutes(-150), 0, 1),
            new ProxyHour(Now.AddMinutes(-30), 1, 1));
    }

    private ProxyHealth AfterFailures(ProxyHealth health, int count, DateTimeOffset at) =>
        Enumerable
            .Range(0, count)
            .Aggregate(health, (known, _) => known.Plus(Failed(at), _options, at));

    private static ProxyHealthChange Failed(DateTimeOffset at) =>
        ProxyHealthChange.Failure(Id, at, "Can't be reached", isWrongPassword: false);

    private static ProxyCheck FailedCheck() => new(Now, false, "Can't be reached", TimeSpan.Zero);
}
