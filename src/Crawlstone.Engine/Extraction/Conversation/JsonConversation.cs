using System.Text.Json;
using Crawlstone.Engine.Extraction.Answers;
using Crawlstone.Engine.Extraction.Models;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Prompts;
using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Extraction.Results;
using Crawlstone.Engine.Extraction.Schemas;
using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Extraction.Conversation;

// Asks for JSON, checks the answer, and shows the model its mistakes once
internal sealed class JsonConversation(ModelTalk talk, PageText page, JsonQuery query)
{
    private const string SchemaName = "page";

    private readonly string? _schemaText = query.Schema?.GetRawText();

    public async Task<JsonElement> RunAsync(CancellationToken cancellationToken)
    {
        var form = await StartAsync(cancellationToken);
        var answer = Read(form.Response, cancellationToken);
        if (answer.Problems.Count == 0) return answer.Value;

        var second = await CorrectAsync(form, answer.Problems, cancellationToken);
        var corrected = Read(second, cancellationToken);

        return corrected.Problems.Count == 0
            ? corrected.Value
            : throw ModelFailures.Unfitting(corrected.Problems);
    }

    private Task<Opening> StartAsync(CancellationToken cancellationToken)
    {
        if (query.Schema is null) return OpenAsync(withSchema: false, cancellationToken);

        return talk.Settings.StructuredOutput switch
        {
            StructuredOutput.Schema => OpenAsync(withSchema: true, cancellationToken),
            StructuredOutput.Json => OpenAsync(withSchema: false, cancellationToken),
            _ => OpenEitherWayAsync(cancellationToken)
        };
    }

    private async Task<Opening> OpenEitherWayAsync(CancellationToken cancellationToken)
    {
        var connection = talk.Connection;
        if (connection.RefusesSchemas) return await OpenAsync(withSchema: false, cancellationToken);

        try
        {
            var opening = await OpenAsync(withSchema: true, cancellationToken);
            connection.SchemaTaken();

            return opening;
        }
        catch (ModelRefusalException)
        {
            // Only an answer to the same question in JSON mode shows that the schema was to blame
            var opening = await OpenAsync(withSchema: false, cancellationToken);
            connection.SchemaRefused();

            return opening;
        }
    }

    // The schema goes along as the format of the answer, or else in the prompt
    private async Task<Opening> OpenAsync(bool withSchema, CancellationToken cancellationToken)
    {
        var format = withSchema
            ? ChatResponseFormat.ForJsonSchema(query.Schema!.Value, SchemaName)
            : ChatResponseFormat.Json;
        var instructions = Instructions.ForJson(query, withSchema ? null : _schemaText);
        var messages = PageMessages.Of(talk, page, instructions, withSchema ? _schemaText! : "");
        var response = await talk.AskAsync(messages, format);

        return new Opening(messages, format, response);
    }

    private async Task<ChatResponse> CorrectAsync(
        Opening opening, IReadOnlyList<string> problems, CancellationToken cancellationToken)
    {
        // A server that ignores the format never told its model the schema
        var isUntold = opening.Format is ChatResponseFormatJson { Schema: not null };
        var correction = Instructions.ToCorrect(problems, isUntold ? _schemaText : null);

        ChatMessage[] messages =
        [
            .. opening.Messages,
            new ChatMessage(ChatRole.Assistant, AnswerText.Of(opening.Response)),
            new ChatMessage(ChatRole.User, correction)
        ];

        try
        {
            return await talk.AskAsync(messages, opening.Format);
        }
        catch (ModelRefusalException)
        {
            // It took the question before, so the longer talk is what it refused
            throw ModelFailures.Unfitting(problems);
        }
    }

    private JsonAnswer Read(ChatResponse response, CancellationToken cancellationToken)
    {
        // Half an answer stays half when it is asked for again
        if (response.FinishReason == ChatFinishReason.Length) throw ModelFailures.CutOff();

        var validator = query.Schema is { } schema ? new SchemaValidator(schema) : null;

        return JsonAnswer.Read(AnswerText.Of(response), validator, cancellationToken);
    }

    private sealed record Opening(
        IReadOnlyList<ChatMessage> Messages,
        ChatResponseFormat Format,
        ChatResponse Response
    );
}
