using Crawlstone.Engine.Extraction.Results;
using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Extraction.Answers;

// The words of an answer, without what models wrap around them
internal static class AnswerText
{
    private const string Fence = "```";

    private const string ThoughtStart = "<think>";

    private const string ThoughtEnd = "</think>";

    public static string Of(ChatResponse response)
    {
        // Half an answer stays half when it is asked for again
        if (response.FinishReason == ChatFinishReason.Length) throw ModelFailures.CutOff();

        // What the provider's filter left of one looks like a whole answer
        if (response.FinishReason == ChatFinishReason.ContentFilter) throw ModelFailures.Withheld();

        var text = WithoutThoughts(response.Text.Trim());

        return text.Length > 0
            ? text
            : throw ModelFailures.Withheld();
    }

    public static string WithoutFence(string text)
    {
        if (!text.StartsWith(Fence, StringComparison.Ordinal)) return text;

        // The first line names the language
        var start = text.IndexOf('\n');
        if (start < 0) return text;

        var end = text.LastIndexOf(Fence, StringComparison.Ordinal);

        return end > start
            ? text[start..end].Trim()
            : text[start..].Trim();
    }

    // Some servers leave a local model's reasoning in its answer
    private static string WithoutThoughts(string text)
    {
        var end = text.IndexOf(ThoughtEnd, StringComparison.Ordinal);
        var isOpened = text.StartsWith(ThoughtStart, StringComparison.Ordinal);
        if (!isOpened && !EndsThoughts(text, end)) return text;

        return end < 0
            ? ""
            : text[(end + ThoughtEnd.Length)..].Trim();
    }

    // Many templates open the thoughts in the prompt, so the answer holds their end alone, on a line that ends there
    private static bool EndsThoughts(string text, int end) =>
        end >= 0
        && text[0] is not ('{' or '[' or '`')
        && text[(end + ThoughtEnd.Length)..].StartsWith('\n')
        && !text[..end].Contains(ThoughtStart, StringComparison.Ordinal);
}
