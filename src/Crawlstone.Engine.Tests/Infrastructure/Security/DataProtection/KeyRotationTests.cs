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

    private const string Old = "the-old-random-text-with-32-characters";

    private const string New = "the-new-random-text-with-32-characters";

    [Fact]
    public async Task Given_A_Restart_Secrets_Are_Kept_And_The_Database_Names_No_Version()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyKept");
        var ciphertext = await ProtectWithOldAsync(database);

        // Act
        var secret = await UnprotectAsync(await KeyedHosts.StartAsync(database, Old), ciphertext);

        // Assert
        await using var store = DocumentStore.For(database);
        await using var session = store.QuerySession();
        var keys = await session.Query<DataProtectionKey>().ToListAsync(Ct);

        secret.Should().Be(Secret);
        keys.Should().NotBeEmpty();
        keys.Should().OnlyContain(key => key.Xml.Contains($"\"{DataProtectionKey.DecryptorName}\""));
    }

    [Fact]
    public async Task Given_One_Start_With_Both_Keys_The_Old_One_Is_Needed_No_More()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyRotation");
        var ciphertext = await ProtectWithOldAsync(database);

        // Act
        var during = await UnprotectAsync(await KeyedHosts.StartAsync(database, New, previous: Old), ciphertext);
        var after = await UnprotectAsync(await KeyedHosts.StartAsync(database, New), ciphertext);

        // Assert
        during.Should().Be(Secret);
        after.Should().Be(Secret);
    }

    [Fact]
    public async Task Given_A_New_Key_Without_The_Old_One_Crawlstone_Does_Not_Start_And_Says_What_To_Set()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyForgotten");
        var ciphertext = await ProtectWithOldAsync(database);

        // Act
        var start = () => KeyedHosts.StartAsync(database, New);

        // Assert
        var failure = await start.Should().ThrowAsync<InvalidOperationException>();
        failure.WithMessage($"*{IdOf(Old)}*PreviousKeys:0*LostKeys:0*");

        var restored = await KeyedHosts.StartAsync(database, Old);
        (await UnprotectAsync(restored, ciphertext)).Should().Be(Secret);
    }

    [Fact]
    public async Task Given_A_Key_Given_Up_As_Lost_Crawlstone_Starts_Without_Its_Secrets()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyLost");
        var ciphertext = await ProtectWithOldAsync(database);
        var lost = IdOf(Old).ToUpperInvariant();

        // Act
        var first = await UnprotectAsync(await KeyedHosts.StartAsync(database, New, lost: lost), ciphertext);
        var second = await UnprotectAsync(await KeyedHosts.StartAsync(database, New, lost: lost), ciphertext);

        // Assert
        first.Should().BeNull();
        second.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Lost_Key_That_Has_Not_Expired_New_Secrets_Are_Kept_All_The_Same()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyLostInUse");
        var lost = IdOf(Old);
        await using (await KeyedHosts.StartAsync(database, Old))
        {
        }

        // Act
        var host = await KeyedHosts.StartAsync(database, New, lost: lost);
        var ciphertext = host.Services.GetRequiredService<SettingSecrets>().Protect(Secret);
        await host.DisposeAsync();
        var secret = await UnprotectAsync(await KeyedHosts.StartAsync(database, New, lost: lost), ciphertext);

        // Assert
        secret.Should().Be(Secret);
    }

    [Fact]
    public async Task Given_One_Of_Two_Old_Keys_Lost_The_Other_Ones_Secrets_Are_Taken_Over()
    {
        // Arrange
        var database = await server.CreateDatabaseAsync("KeyPartlyLost");
        var older = "an-older-random-text-with-32-characters";
        var lost = IdOf(older);
        await ProtectAsync(database, older);
        var ciphertext = await ProtectAsync(database, Old, lost);

        // Act
        await using (await KeyedHosts.StartAsync(database, New, previous: Old, lost: lost))
        {
        }

        var secret = await UnprotectAsync(await KeyedHosts.StartAsync(database, New, lost: lost), ciphertext);

        // Assert
        secret.Should().Be(Secret);
    }

    private static string IdOf(string text) => new EncryptionKey(text).Id;

    private static Task<string> ProtectWithOldAsync(string database) => ProtectAsync(database, Old);

    // With a key that expired since, as each does after 90 days
    private static async Task<string> ProtectAsync(string database, string encryptionKey, string? lost = null)
    {
        await using var host = await KeyedHosts.StartAsync(database, encryptionKey, lost: lost);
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
