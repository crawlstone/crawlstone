using System.ClientModel;
using Crawlstone.Engine.Features.Fetching;
using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Features.Extraction.Models;

/// <summary>
/// One question to a model, repeated when the provider is only busy; failures are in Crawlstone's words.
/// </summary>
internal sealed partial class ModelCalls(NetworkClock clock, ILogger<ModelCalls> logger)
{
    // What `AnswerLimitHandler` ends an answer with
    private const HttpRequestError TooLong = HttpRequestError.ConfigurationLimitExceeded;

    // Before the second and the third try
    private static readonly TimeSpan[] Pauses = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(4)];

    // Whoever asks for more than this is out of quota, and the page wouldn't wait for it
    private static readonly TimeSpan LongestPause = TimeSpan.FromSeconds(20);

    /// <summary>Throws a `ModelRefusalException` for a 400, which may be about the form of the answer alone.</summary>
    public async Task<ChatResponse> AskAsync(
        ModelConnection connection, IReadOnlyList<ChatMessage> messages, ChatOptions options, Deadline deadline)
    {
        for (var attempt = 0; ; attempt++)
        {
            var (response, error) = await TryAskAsync(connection, messages, options, deadline.Token);
            if (response is not null) return response;

            LogFailure(connection.Address.Model, error!.Status, attempt + 1);
            var pause = PauseAfter(error, attempt);
            if (pause is null || pause > deadline.Remaining) throw FailureOf(error);

            await Task.Delay(pause.Value, clock.Provider, deadline.Token);
        }
    }

    private async Task<(ChatResponse? Response, ProviderError? Error)> TryAskAsync(
        ModelConnection connection, IReadOnlyList<ChatMessage> messages, ChatOptions options,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await connection.Client.GetResponseAsync(messages, options, cancellationToken);

            return (response, null);
        }
        catch (Exception exception)
        {
            // Also when it failed for another reason just then, or the provider's words would get out
            cancellationToken.ThrowIfCancellationRequested();

            return exception switch
            {
                { InnerException: HttpRequestException { HttpRequestError: TooLong } }
                    => throw Unreadable(connection, exception),
                ClientResultException refused => (null, ProviderError.Of(refused, clock.Provider.GetUtcNow())),
                HttpRequestException { HttpRequestError: not TooLong }
                    => (null, new ProviderError(Status: 0, RetryAfter: null)),
                _ => throw Unreadable(connection, exception)
            };
        }
    }

    // The type alone, since the message can quote the answer
    private Exception Unreadable(ModelConnection connection, Exception exception)
    {
        LogUnreadable(connection.Address.Model, exception.GetType().Name);

        return ModelFailures.Unreadable();
    }

    private static TimeSpan? PauseAfter(ProviderError error, int attempt)
    {
        if (!error.IsPassing || attempt >= Pauses.Length) return null;

        var asked = error.RetryAfter ?? TimeSpan.Zero;
        if (asked > LongestPause) return null;

        return asked > Pauses[attempt]
            ? asked
            : Pauses[attempt];
    }

    private static Exception FailureOf(ProviderError error) =>
        error switch
        {
            { IsUnreachable: true } => ModelFailures.Unreachable(),
            { Status: 400 or 422 } => new ModelRefusalException(error.Status),
            _ => ModelFailures.OfStatus(error.Status)
        };

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The provider of the model {Model} failed with status {Status} at attempt {Attempt}")]
    private partial void LogFailure(string model, int status, int attempt);

    [LoggerMessage(
        Level = LogLevel.Warning, Message = "The answer of the model {Model} could not be read: {ExceptionType}")]
    private partial void LogUnreadable(string model, string exceptionType);
}
