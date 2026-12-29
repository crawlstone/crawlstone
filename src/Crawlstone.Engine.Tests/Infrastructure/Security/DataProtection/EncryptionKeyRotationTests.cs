using Crawlstone.Engine.Infrastructure.Security.DataProtection;
using Crawlstone.Engine.Settings.Storage;
using Crawlstone.Engine.Tests.Infrastructure.Security.DataProtection.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.DataProtection;

public class EncryptionKeyRotationTests(PostgresServer server) : UnitTestBase
{
    private const string Secret = "a-secret-entered-in-the-dashboard";

    private const string Old = "the-old-random-text-with-32-characters";

    private const string New = "the-new-random-text-with-32-characters";

    [Fact]
    public async Task Given_A_Key_Secrets_Outlive_A_Restart_And_The_Database_Names_No_Version()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("EncryptionKey");
        var ciphertext = await ProtectAsync(database, KeyIs(Old));

        // Act
        var (secret, keys) = await ReadAsync(database, ciphertext, KeyIs(Old));

        // Assert
        secret.Should().Be(Secret);
        keys.Should().OnlyContain(key => key.Contains("encryptedKey"));
        keys.Should().OnlyContain(key => key.Contains($"\"{DataProtectionKey.DecryptorName}\""));
    }

    [Fact]
    public async Task Given_A_Certificate_One_Start_With_Both_Moves_Its_Secrets_To_The_Key()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("CertificateToKey");
        var pkcs12 = TestCertificates.CreatePkcs12();
        (string, string)[] certificate =
            [("Certificate", pkcs12), ("CertificatePassword", TestCertificates.Password)];

        var ciphertext = await ProtectAsync(database, certificate);

        // Act
        var (during, _) = await ReadAsync(database, ciphertext, [.. certificate, .. KeyIs(New)]);
        var (after, keys) = await ReadAsync(database, ciphertext, KeyIs(New));

        // Assert
        during.Should().Be(Secret);
        after.Should().Be(Secret);
        keys.Should().NotContain(key => key.Contains("X509Certificate"));
    }

    [Fact]
    public async Task Given_One_Start_With_Both_Keys_The_Old_One_Is_Needed_No_More()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("EncryptionKeyRotation");
        var ciphertext = await ProtectAsync(database, KeyIs(Old));

        // Act
        var (during, _) = await ReadAsync(database, ciphertext, [.. KeyIs(New), ("PreviousKeys:0", Old)]);
        var (after, _) = await ReadAsync(database, ciphertext, KeyIs(New));

        // Assert
        during.Should().Be(Secret);
        after.Should().Be(Secret);
    }

    [Fact]
    public async Task Given_Another_Key_Crawlstone_Does_Not_Start_And_Says_What_To_Set()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("EncryptionKeyForgotten");
        var ciphertext = await ProtectAsync(database, KeyIs(Old));

        // Act
        var start = () => CertifiedHosts.StartAsync(database, KeyIs(New));

        // Assert
        var failure = await start.Should().ThrowAsync<InvalidOperationException>();
        failure.WithMessage($"*{IdOf(Old)}*PreviousKeys:0*LostKeys:0*");

        var (secret, _) = await ReadAsync(database, ciphertext, KeyIs(Old));
        secret.Should().Be(Secret);
    }

    [Fact]
    public async Task Given_A_Key_Given_Up_As_Lost_Crawlstone_Starts_Without_Its_Secrets()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("EncryptionKeyLost");
        var ciphertext = await ProtectAsync(database, KeyIs(Old));

        // Act
        var (secret, _) = await ReadAsync(database, ciphertext, [.. KeyIs(New), ("LostKeys:0", IdOf(Old))]);

        // Assert
        secret.Should().BeNull();
    }

    private static (string, string)[] KeyIs(string text) => [("Key", text)];

    private static string IdOf(string text) => new EncryptionKey(text).Id;

    private static async Task<string> ProtectAsync(string database, (string, string)[] settings)
    {
        await using var host = await CertifiedHosts.StartAsync(database, settings);
        return host.Services.GetRequiredService<SettingSecrets>().Protect(Secret);
    }

    private static async Task<(string? Secret, IReadOnlyList<string> Keys)> ReadAsync(
        string database, string ciphertext, (string, string)[] settings)
    {
        await using var host = await CertifiedHosts.StartAsync(database, settings);
        var secret = host.Services.GetRequiredService<SettingSecrets>().Unprotect(ciphertext);

        await using var session = host.Services.GetRequiredService<IDocumentStore>().QuerySession();
        var keys = await session.Query<DataProtectionKey>().ToListAsync(Ct);

        return (secret, [.. keys.Select(key => key.Xml)]);
    }
}
