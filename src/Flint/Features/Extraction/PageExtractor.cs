using Flint.Features.Extraction.Answers;
using Flint.Features.Extraction.Models;
using Flint.Features.Extraction.Prompts;
using Flint.Features.Fetching;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Flint.Features.Extraction;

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
        TalkAsync("summary", within, async (talk, ct) =>
        {
            var text = await SummarizeAsync(talk, page, ct);

            return new PageSummary(text, talk.Usage, talk.Warnings);
        }, cancellationToken);

    private static async Task<string> SummarizeAsync(
        ModelTalk talk, PageText page, CancellationToken cancellationToken)
    {
        var messages = PageMessages.Of(talk, page, Instructions.ForSummary);
        var response = await talk.AskAsync(messages, ChatResponseFormat.Text, cancellationToken);
        if (response.FinishReason == ChatFinishReason.Length) throw ModelFailures.CutOff();

        // Postgres takes no null character
        return AnswerText.Of(response).Replace("\0", "");
    }

    private async Task<TResult> TalkAsync<TResult>(
        string kind, TimeSpan within, Func<ModelTalk, CancellationToken, Task<TResult>> hold,
        CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        var talk = new ModelTalk(connections.Get(settings), settings, calls);
        var own = TimeSpan.FromSeconds(settings.TimeoutSeconds);
        var limit = own < within ? own : within;
        if (limit <= TimeSpan.Zero) throw ModelFailures.NoTime();

        using var span = ExtractionTelemetry.Start(kind, settings.Model.Trim());
        using var deadline = new Deadline(limit, clock, cancellationToken);

        try
        {
            return await hold(talk, deadline.Token);
        }
        catch (OperationCanceledException) when (deadline.HasPassed)
        {
            var timeout = ModelFailures.TimedOut(limit);
            ExtractionTelemetry.Failed(span, timeout);

            throw timeout;
        }
        catch (Exception exception)
        {
            ExtractionTelemetry.Failed(span, exception);
            throw;
        }
        finally
        {
            ExtractionTelemetry.Ended(span, talk.Usage);
        }
    }
}
