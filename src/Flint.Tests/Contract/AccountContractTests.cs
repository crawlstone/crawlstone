using Flint.Tests.Contract.Support;

namespace Flint.Tests.Contract;

public class AccountContractTests(ContractFixture fixture) : ContractTestBase(fixture)
{
    [Fact]
    public async Task Credits_Are_Always_Left()
    {
        // Arrange
        var client = await ClientAsync();

        // Act
        var usage = await client.GetCreditUsageAsync(Ct);

        // Assert
        usage.TotalCreditsUsed.Should().Be(0);
        usage.RemainingCredits.Should().Be(1_000_000_000);
    }

    [Fact]
    public async Task Concurrency_Is_That_Of_Flint()
    {
        // Arrange
        var client = await ClientAsync();

        // Act
        var concurrency = await client.GetConcurrencyAsync(Ct);

        // Assert
        concurrency.Current.Should().Be(0);
        concurrency.MaxConcurrency.Should().Be(16);
    }
}
