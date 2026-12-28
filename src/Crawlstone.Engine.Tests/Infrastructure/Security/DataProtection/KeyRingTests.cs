using Crawlstone.Engine.Infrastructure.Security.DataProtection;
using Crawlstone.Engine.Tests.Testing.Messaging;
using Marten;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.DataProtection;

[Collection(nameof(ProductionTestCollection))]
public class KeyRingTests(ProductionFixture fixture) : TestBase(fixture)
{
    [Fact]
    public async Task Given_A_Certificate_The_Keys_In_Postgres_Are_Encrypted()
    {
        // Arrange
        var protector = Host.Services
            .GetRequiredService<IDataProtectionProvider>()
            .CreateProtector(nameof(KeyRingTests));

        // Act
        protector.Protect(Data.Of<NoteTestData>().Text);

        // Assert
        await using var session = NewSession();
        var keys = await session.Query<DataProtectionKey>().ToListAsync(Ct);
        keys.Should().NotBeEmpty();
        keys.Should().OnlyContain(key => key.Xml.Contains("X509Certificate"));
    }
}
