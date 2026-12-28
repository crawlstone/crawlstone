using System.Xml.Linq;
using Crawlstone.Engine.Infrastructure.Security.DataProtection;
using Crawlstone.Engine.Settings.Storage;
using Crawlstone.Engine.Tests.Infrastructure.Security.DataProtection.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.DataProtection;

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
    public async Task Given_A_New_Certificate_Without_The_Old_One_Crawlstone_Does_Not_Start_And_Says_What_To_Set()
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
    public async Task Given_A_Certificate_Given_Up_As_Lost_Crawlstone_Starts_Without_Its_Secrets()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyLost");
        var ciphertext = await ProtectWithOldAsync(database);
        var lost = TestCertificates.ThumbprintOf(_old).ToLowerInvariant();

        // Act
        var first = await UnprotectAsync(await CertifiedHosts.StartAsync(database, _new, lost: lost), ciphertext);
        var second = await UnprotectAsync(await CertifiedHosts.StartAsync(database, _new, lost: lost), ciphertext);

        // Assert
        first.Should().BeNull();
        second.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Lost_Key_That_Has_Not_Expired_New_Secrets_Are_Kept_All_The_Same()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyLostInUse");
        var lost = TestCertificates.ThumbprintOf(_old);
        await using (await CertifiedHosts.StartAsync(database, _old))
        {
        }

        // Act
        var host = await CertifiedHosts.StartAsync(database, _new, lost: lost);
        var ciphertext = host.Services.GetRequiredService<SettingSecrets>().Protect(Secret);
        await host.DisposeAsync();
        var secret = await UnprotectAsync(await CertifiedHosts.StartAsync(database, _new, lost: lost), ciphertext);

        // Assert
        secret.Should().Be(Secret);
    }

    [Fact]
    public async Task Given_One_Of_Two_Old_Certificates_Lost_The_Other_Ones_Secrets_Are_Taken_Over()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyPartlyLost");
        var older = TestCertificates.CreatePkcs12();
        var lost = TestCertificates.ThumbprintOf(older);
        await ProtectAsync(database, older);
        var ciphertext = await ProtectAsync(database, _old, lost);

        // Act
        await using (await CertifiedHosts.StartAsync(database, _new, previous: _old, lost: lost))
        {
        }

        var secret = await UnprotectAsync(await CertifiedHosts.StartAsync(database, _new, lost: lost), ciphertext);

        // Assert
        secret.Should().Be(Secret);
    }

    private Task<string> ProtectWithOldAsync(string database) => ProtectAsync(database, _old);

    // With a key that expired since, as each does after 90 days
    private static async Task<string> ProtectAsync(string database, string certificate, string? lost = null)
    {
        await using var host = await CertifiedHosts.StartAsync(database, certificate, lost: lost);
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
