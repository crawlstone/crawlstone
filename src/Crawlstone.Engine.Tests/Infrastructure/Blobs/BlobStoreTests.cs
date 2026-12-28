using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Tests.Infrastructure.Blobs.Support;
using JasperFx;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Crawlstone.Engine.Tests.Infrastructure.Blobs;

[Collection(nameof(AppTestCollection))]
public class BlobStoreTests(AppFixture fixture) : TestBase(fixture)
{
    private BlobTestData Blobs => Data.Of<BlobTestData>();

    private IBlobStore Store => Host.Services.GetRequiredService<IBlobStore>();

    private DateTimeOffset Tomorrow => Fixture.Clock.GetUtcNow().AddDays(1);

    [Fact]
    public async Task Given_A_Text_It_Is_Stored_Compressed_And_Read_Back_As_It_Was()
    {
        // Act
        var token = await SaveAsync(Blobs.Page, "text/html; charset=utf-8", Tomorrow);
        var content = await ReadAsync(token);
        var stored = await StoredBytesAsync(token);

        // Assert
        content.Should().Equal(Blobs.Page);
        stored.Should().BeLessThan(Blobs.Page.Length / 2);
    }

    [Fact]
    public async Task Given_A_Binary_It_Is_Stored_As_It_Is()
    {
        // Act
        var token = await SaveAsync(Blobs.Image, "image/png", Tomorrow);
        var content = await ReadAsync(token);
        var stored = await StoredBytesAsync(token);

        // Assert
        content.Should().Equal(Blobs.Image);
        stored.Should().Be(Blobs.Image.Length);
    }

    [Fact]
    public async Task Given_Two_Blobs_In_One_Session_Both_Are_Saved_With_Tokens_Of_Their_Own()
    {
        // Arrange
        await using var session = NewSession();

        // Act
        var first = await SaveAsync(session, Blobs.Image, "image/png", Tomorrow);
        var second = await SaveAsync(session, Blobs.Page, "text/plain", Tomorrow);
        await session.SaveChangesAsync(Ct);

        // Assert
        first.Should().HaveLength(43);
        second.Should().NotBe(first);
        await AssertExistsAsync(first);
        await AssertExistsAsync(second);
    }

    [Fact]
    public async Task Given_A_Versioned_Document_In_The_Same_Session_Both_Are_Saved()
    {
        // Arrange
        var note = new VersionedNote { Id = AggregateId };
        await using var session = NewSession();

        // Act
        var token = await SaveAsync(session, Blobs.Image, "image/png", Tomorrow);
        session.Store(note);
        await session.SaveChangesAsync(Ct);
        var stored = await LoadAsync<VersionedNote>(AggregateId);

        // Assert
        stored!.Version.Should().Be(note.Version);
        await AssertExistsAsync(token);
    }

    [Fact]
    public async Task Given_A_Versioned_Document_Changed_Elsewhere_Saving_It_With_A_Blob_Is_A_Conflict()
    {
        // Arrange
        await StoreAsync(new VersionedNote { Id = AggregateId });
        await using var session = NewSession();
        var stale = await session.LoadAsync<VersionedNote>(AggregateId, Ct);
        await StoreAsync((await LoadAsync<VersionedNote>(AggregateId))!);

        // Act
        await SaveAsync(session, Blobs.Image, "image/png", Tomorrow);
        session.Store(stale!);
        var save = () => session.SaveChangesAsync(Ct);

        // Assert
        await save.Should().ThrowAsync<ConcurrencyException>();
    }

    [Fact]
    public async Task Given_A_Session_That_Never_Saves_There_Is_No_Blob()
    {
        // Arrange
        var session = NewSession();

        // Act
        var token = await SaveAsync(session, Blobs.Image, "image/png", Tomorrow);
        await session.DisposeAsync();
        var blob = await Store.OpenAsync(token, Ct);

        // Assert
        blob.Should().BeNull();
    }

    [Fact]
    public async Task Given_An_Expired_Blob_Nothing_Opens()
    {
        // Arrange
        var token = await SaveAsync(Blobs.Image, "image/png", Fixture.Clock.GetUtcNow());

        // Act
        var blob = await Store.OpenAsync(token, Ct);

        // Assert
        blob.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Deleted_Blob_Nothing_Opens()
    {
        // Arrange
        var token = await SaveAsync(Blobs.Image, "image/png", Tomorrow);
        await using var session = NewSession();

        // Act
        await Store.DeleteAsync(session, token, Ct);
        await session.SaveChangesAsync(Ct);
        var blob = await Store.OpenAsync(token, Ct);

        // Assert
        blob.Should().BeNull();
    }

    private async Task<string> SaveAsync(byte[] content, string contentType, DateTimeOffset expiresAt)
    {
        await using var session = NewSession();
        var token = await SaveAsync(session, content, contentType, expiresAt);
        await session.SaveChangesAsync(Ct);

        return token;
    }

    private async Task<string> SaveAsync(
        Marten.IDocumentSession session, byte[] content, string contentType, DateTimeOffset expiresAt)
    {
        using var stream = new MemoryStream(content);
        return await Store.SaveAsync(session, stream, contentType, expiresAt, Ct);
    }

    private async Task StoreAsync(VersionedNote note)
    {
        await using var session = NewSession();
        session.Store(note);
        await session.SaveChangesAsync(Ct);
    }

    private async Task<byte[]> ReadAsync(string token)
    {
        await using var blob = await Store.OpenAsync(token, Ct);
        using var copy = new MemoryStream();
        await blob!.Content.CopyToAsync(copy, Ct);

        return copy.ToArray();
    }

    private async Task AssertExistsAsync(string token)
    {
        await using var blob = await Store.OpenAsync(token, Ct);
        blob.Should().NotBeNull();
    }

    private async Task<int> StoredBytesAsync(string token)
    {
        await using var command = Host.Services
            .GetRequiredService<NpgsqlDataSource>()
            .CreateCommand("select length(content) from public.crawlstone_blobs where token = $1");

        command.Parameters.Add(new() { Value = token });

        return (int)(await command.ExecuteScalarAsync(Ct))!;
    }
}
