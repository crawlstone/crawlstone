using System.Xml.Linq;
using Flint.Features.Settings;
using Flint.Infrastructure.DataProtection;
using Flint.Tests.Infrastructure.DataProtection.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Infrastructure.DataProtection;

public class KeyRotationTests(PostgresServer server) : UnitTestBase
{
    private const string Secret = "a-secret-entered-in-the-dashboard";

    private readonly string _old = TestCertificates.CreatePkcs12();

    // Its end date makes no difference, as the guide says
    private readonly string _new = TestCertificates.CreateExpiredPkcs12();

    [Fact]
    public async Task Given_One_Start_With_Both_Certificates_The_Old_One_Is_Needed_No_More()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyRotation");
        var ciphertext = await ProtectWithOldAsync(database);

        // Act
        var during = await UnprotectAsync(await CertifiedHosts.StartAsync(database, _new, previous: _old), ciphertext);
        var after = await UnprotectAsync(await CertifiedHosts.StartAsync(database, _new), ciphertext);

        // Assert
        during.Should().Be(Secret);
        after.Should().Be(Secret);
    }

    [Fact]
    public async Task Given_A_New_Certificate_Without_The_Old_One_Flint_Does_Not_Start_And_Says_What_To_Set()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyForgotten");
        var ciphertext = await ProtectWithOldAsync(database);

        // Act
        var start = () => CertifiedHosts.StartAsync(database, _new);

        // Assert
        var failure = await start.Should().ThrowAsync<InvalidOperationException>();
        failure.WithMessage($"*{TestCertificates.ThumbprintOf(_old)}*PreviousCertificates:0*LostCertificates:0*");

        var restored = await CertifiedHosts.StartAsync(database, _old);
        (await UnprotectAsync(restored, ciphertext)).Should().Be(Secret);
    }

    [Fact]
    public async Task Given_A_Certificate_Given_Up_As_Lost_Flint_Starts_Without_Its_Secrets()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyLost");
        var ciphertext = await ProtectWithOldAsync(database);
        var lost = TestCertificates.ThumbprintOf(_old).ToLowerInvariant();

        // Act
        var host = await CertifiedHosts.StartAsync(database, _new, lost: lost);
        var secret = await UnprotectAsync(host, ciphertext);

        // Assert
        secret.Should().BeNull();
    }

    // With a key that expired since, as each does after 90 days
    private async Task<string> ProtectWithOldAsync(string database)
    {
        await using var host = await CertifiedHosts.StartAsync(database, _old);
        var ciphertext = host.Services.GetRequiredService<SettingSecrets>().Protect(Secret);

        await using var session = host.Services.GetRequiredService<IDocumentStore>().LightweightSession();
        var keys = await session.Query<DataProtectionKey>().ToListAsync(Ct);

        foreach (var key in keys)
        {
            var xml = XElement.Parse(key.Xml);
            xml.Element("creationDate")!.Value = "2020-01-01T00:00:00Z";
            xml.Element("activationDate")!.Value = "2020-01-01T00:00:00Z";
            xml.Element("expirationDate")!.Value = "2020-04-01T00:00:00Z";
            key.Xml = xml.ToString(SaveOptions.DisableFormatting);
            session.Store(key);
        }

        await session.SaveChangesAsync(Ct);

        return ciphertext;
    }

    private static async Task<string?> UnprotectAsync(IAlbaHost host, string ciphertext)
    {
        await using (host)
        {
            return host.Services.GetRequiredService<SettingSecrets>().Unprotect(ciphertext);
        }
    }
}
