using Crawlstone.Engine.Infrastructure.Critterstack.Retention;
using Marten;
using Weasel.Postgresql.Tables;

namespace Crawlstone.Engine.Infrastructure.Blobs;

/// <summary>
/// The table of the blobs in Marten's schema, and the statements on it.
/// </summary>
public sealed class BlobTable(string schema)
{
    private const string Name = "crawlstone_blobs";

    private string QualifiedName => $"{schema}.{Name}";

    public string Insert =>
        $"""
         insert into {QualifiedName}
             (id, token, content, content_type, encoding, size, created_at, expires_at)
         values ($1, $2, $3, $4, $5, $6, $7, $8)
         """;

    public string Select =>
        $"select content_type, encoding, size, content from {QualifiedName} where token = $1 and expires_at > $2";

    public string Keep => $"update {QualifiedName} set expires_at = $2 where token = $1";

    public string Delete => $"delete from {QualifiedName} where token = $1";

    public string DeleteExpired =>
        ExpiredRows.Delete(
            QualifiedName, $"select id from {QualifiedName} where expires_at <= $1 order by expires_at limit $2");

    // Brought up to date on startup with Marten's own tables
    public static void Configure(StoreOptions options)
    {
        var table = new Table($"{options.DatabaseSchemaName}.{Name}");
        table.AddColumn<Guid>("id").AsPrimaryKey();
        table.AddColumn<string>("token").NotNull();
        table.AddColumn("content", "bytea").NotNull();
        table.AddColumn<string>("content_type").NotNull();
        table.AddColumn<string>("encoding");
        table.AddColumn<long>("size").NotNull();
        table.AddColumn<DateTimeOffset>("created_at").NotNull();
        table.AddColumn<DateTimeOffset>("expires_at").NotNull();

        table.Indexes.Add(UniqueIndexOn("token"));
        table.Indexes.Add(new IndexDefinition($"idx_{Name}_expires_at") { Columns = ["expires_at"] });

        options.Storage.ExtendedSchemaObjects.Add(table);
    }

    private static IndexDefinition UniqueIndexOn(string column)
    {
        var index = new IndexDefinition($"idx_{Name}_{column}")
        {
            Columns = [column],
            IsUnique = true
        };

        return index;
    }
}
