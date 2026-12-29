using Crawlstone.Engine.Extraction.Answers;
using Crawlstone.Engine.Extraction.Models;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Prompts;
using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Extraction.Conversation;

internal sealed class PageExtractor(
    ModelConnections connections, ModelCalls calls, IOptionsMonitor<LlmOptions> options, NetworkClock clock)
    : IPageExtractor
{
    public bool IsConfigured => options.CurrentValue.NamesModel();

    public Task<JsonExtraction> ExtractAsync(
        PageText page, JsonQuery query, TimeSpan within, CancellationToken cancellationToken) =>
        TalkAsync("json", within, async (talk, ct) =>
        {
            var value = await new JsonConversation(talk, page, query).RunAsync(ct);

            return new JsonExtraction(value, talk.Usage, talk.Warnings);
        }, cancellationToken);

    public Task<PageSummary> SummarizeAsync(PageText page, TimeSpan within, CancellationToken cancellationToken) =>
        TalkAsync("summary", within, async (talk, _) =>
        {
            var text = await WriteAsync(talk, page, Instructions.ForSummary);

            return new PageSummary(text, talk.Usage, talk.Warnings);
        }, cancellationToken);

    public Task<PageAnswer> AnswerAsync(
        PageText page, string question, TimeSpan within, CancellationToken cancellationToken) =>
        TalkAsync("question", within, async (talk, _) =>
        {
            var text = await WriteAsync(talk, page, Instructions.ForQuestion(question));

            return new PageAnswer(text, talk.Usage, talk.Warnings);
        }, cancellationToken);

    public Task<PageAnswer> HighlightAsync(
        PageText page, HighlightQuery query, TimeSpan within, CancellationToken cancellationToken) =>
        TalkAsync("highlights", within, async (talk, _) =>
        {
            var text = await WriteAsync(talk, page, Instructions.ForHighlights(query));
            if (text is Instructions.NoPassage) text = "";
            if (query.MaxCharacters is { } most) text = Passages.Shorten(text, most);

            return new PageAnswer(text, talk.Usage, talk.Warnings);
        }, cancellationToken);

    private static async Task<string> WriteAsync(ModelTalk talk, PageText page, string instructions)
    {
        var messages = PageMessages.Of(talk, page, instructions);

        // Some providers refuse even the format `text`, which is what they answer without one
        var response = await talk.OpenAsync(() => talk.AskAsync(messages, format: null));
        if (response.FinishReason == ChatFinishReason.Length) throw ModelFailures.CutOff();

        // Postgres takes no null character
        return AnswerText.Of(response).Replace("\0", "");
    }

    private async Task<TResult> TalkAsync<TResult>(
        string kind, TimeSpan within, Func<ModelTalk, CancellationToken, Task<TResult>> hold,
        CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        var connection = connections.Get(settings);
        var own = TimeSpan.FromSeconds(settings.TimeoutSeconds);
        var limit = own < within ? own : within;
        if (limit <= TimeSpan.Zero) throw ModelFailures.NoTime();

        using var span = ExtractionTelemetry.Start(kind, connection.Address.Model);
        using var deadline = new Deadline(limit, clock, cancellationToken);
        var talk = new ModelTalk(connection, settings, calls, deadline);

        try
        {
            return await hold(talk, deadline.Token);
        }
        catch (Exception exception)
        {
            var failure = exception is OperationCanceledException && deadline.HasPassed
                ? ModelFailures.TimedOut(limit)
                : exception;
            ExtractionTelemetry.Failed(span, failure);
            if (failure is CrawlstoneException { Error: var error }) throw new ExtractionException(error, talk.Usage);

            throw;
        }
        finally
        {
            ExtractionTelemetry.Ended(span, talk.Usage);
        }
    }
}
