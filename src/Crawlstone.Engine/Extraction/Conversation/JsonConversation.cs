using System.Diagnostics;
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
        var opening = await talk.OpenAsync(StartAsync);
        var answer = Read(opening.Response, cancellationToken);
        if (answer.Problems.Count == 0) return answer.Value;

        var second = await CorrectAsync(opening, answer.Problems);
        var corrected = Read(second, cancellationToken);

        return corrected.Problems.Count == 0
            ? corrected.Value
            : throw ModelFailures.Unfitting(corrected.Problems);
    }

    // The strictest form the provider takes, which it only shows by refusing the others
    private async Task<Opening> StartAsync()
    {
        var forms = FormsToTry();
        var refused = new List<AnswerForm>();

        foreach (var form in forms)
        {
            try
            {
                var opening = await OpenAsync(form);
                Remember(form, refused);

                return opening;
            }
            catch (ModelRefusalException) when (form != forms[^1])
            {
                refused.Add(form);
            }
        }

        throw new UnreachableException();
    }

    // The last one is always tried, since nothing is left after it
    private List<AnswerForm> FormsToTry()
    {
        var allowed = AllowedForms();

        return [.. allowed.Where(form => form == allowed[^1] || !talk.Connection.RecordOf(form).IsRefused)];
    }

    private AnswerForm[] AllowedForms()
    {
        if (query.Schema is null) return [AnswerForm.Json, AnswerForm.Text];

        return talk.Settings.StructuredOutput switch
        {
            StructuredOutput.Schema => [AnswerForm.Schema],
            StructuredOutput.Json => [AnswerForm.Json, AnswerForm.Text],
            _ => [AnswerForm.Schema, AnswerForm.Json, AnswerForm.Text]
        };
    }

    // Only an answer to the same question in another form shows that the form was to blame
    private void Remember(AnswerForm taken, List<AnswerForm> refused)
    {
        talk.Connection.RecordOf(taken).Taken();
        foreach (var form in refused) talk.Connection.RecordOf(form).Refused();
    }

    // The schema goes along as the format of the answer, or else in the prompt
    private async Task<Opening> OpenAsync(AnswerForm form)
    {
        var withSchema = form is AnswerForm.Schema;
        var instructions = Instructions.ForJson(query, withSchema ? null : _schemaText);
        var messages = PageMessages.Of(talk, page, instructions, withSchema ? _schemaText! : "");
        var format = FormatOf(form);
        var response = await talk.AskAsync(messages, format);

        return new Opening(messages, format, response);
    }

    private ChatResponseFormat? FormatOf(AnswerForm form) =>
        form switch
        {
            AnswerForm.Schema => ChatResponseFormat.ForJsonSchema(query.Schema!.Value, SchemaName),
            AnswerForm.Json => ChatResponseFormat.Json,
            _ => null
        };

    private async Task<ChatResponse> CorrectAsync(Opening opening, IReadOnlyList<string> problems)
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
        ChatResponseFormat? Format,
        ChatResponse Response
    );
}
