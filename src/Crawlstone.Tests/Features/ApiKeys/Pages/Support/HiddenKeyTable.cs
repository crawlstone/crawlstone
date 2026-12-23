using Marten;
using Npgsql;

namespace Crawlstone.Tests.Features.ApiKeys.Pages.Support;

// Nobody can read the keys until it is back, as when the database is away for a moment
public sealed class HiddenKeyTable : IAsyncDisposable
{
    private readonly IDocumentStore _store;

    private bool _isHidden = true;

    private HiddenKeyTable(IDocumentStore store) => _store = store;

    public static async Task<HiddenKeyTable> HideAsync(IDocumentStore store)
    {
        var table = new HiddenKeyTable(store);
        await table.ExecuteAsync("alter table public.mt_doc_apikey rename to mt_doc_apikey_hidden");

        return table;
    }

    public async Task ShowAsync()
    {
        await ExecuteAsync("alter table public.mt_doc_apikey_hidden rename to mt_doc_apikey");
        _isHidden = false;
    }

    public async ValueTask DisposeAsync()
    {
        if (_isHidden) await ShowAsync();
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = (NpgsqlConnection)_store.Storage.Database.CreateConnection();
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
