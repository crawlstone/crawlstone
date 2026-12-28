using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;

// Leaks made on purpose, one for each place a look has to see. A search that misses one proves nothing
public static class Planted
{
    private const string Name = "Crawlstone.Planted";

    private const string Table =
        "create table if not exists planted_secrets (words text, document jsonb, body bytea)";

    private static readonly ActivitySource Source = new(Name);

    extension(IServiceProvider services)
    {
        public string[] PlantInLog(string secret)
        {
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(Name);
            var fault = new InvalidOperationException("outside", new InvalidOperationException($"{secret}-exception"));
            KeyValuePair<string, object>[] scope = [new("Word", $"{secret}-scope")];
            KeyValuePair<string, object>[] state = [new("Word", $"{secret}-field")];

            using (logger.BeginScope(scope))
            {
                logger.Log(LogLevel.Trace, default, state, fault, (_, _) => $"{secret}-message");
            }

            return [$"{secret}-exception", $"{secret}-scope", $"{secret}-field", $"{secret}-message"];
        }

        // As text, JSON, bytes and a document's bytes, without the line breaks of Postgres' base64. Returns their number
        public async Task<int> PlantInTableAsync(string secret, CancellationToken cancellationToken)
        {
            const string sql =
                """
                insert into planted_secrets (words, document, body) values
                    ($1 || '-text', null, null),
                    (null, jsonb_build_object('word', $1 || '-json'), null),
                    (null, null, convert_to('body of ' || $1, 'UTF8')),
                    (null, jsonb_build_object(
                        'body', translate(encode(convert_to($1, 'UTF8'), 'base64'), E'\n', '')), null),
                    (null, jsonb_build_object(
                        'body', translate(encode(convert_to('a' || $1, 'UTF8'), 'base64'), E'\n', '')), null),
                    (null, jsonb_build_object(
                        'body', translate(encode(convert_to('at' || $1, 'UTF8'), 'base64'), E'\n', '')), null)
                """;

            var database = services.GetRequiredService<NpgsqlDataSource>();
            await using var table = database.CreateCommand(Table);
            await using var rows = database.CreateCommand(sql);
            rows.Parameters.AddWithValue(secret);

            await table.ExecuteNonQueryAsync(cancellationToken);
            return await rows.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    // Without a status or an exception, whose words Crawlstone takes out of every span
    public static string[] PlantInSpan(string secret)
    {
        var link = new ActivityLink(new ActivityContext(), new ActivityTagsCollection([new("Word", $"{secret}-link")]));
        var happened = new ActivityEvent($"{secret}-event", tags: new([new("Word", $"{secret}-detail")]));
        string[] several = ["one", $"{secret}-list"];

        using var span = Source.StartActivity(Name, ActivityKind.Internal, default(ActivityContext), links: [link])!;
        span.DisplayName = $"{secret}-name";
        span.TraceStateString = $"word={secret}-state";
        span.AddEvent(happened);
        span.SetTag("word", $"{secret}-tag");
        span.SetTag("words", several);
        span.AddBaggage("word", $"{secret}-baggage");

        return
        [
            $"{secret}-link", $"{secret}-event", $"{secret}-detail", $"{secret}-name", $"{secret}-state",
            $"{secret}-tag", $"{secret}-list", $"{secret}-baggage"
        ];
    }
}
