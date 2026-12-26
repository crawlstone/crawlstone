using Crawlstone.Engine.Extraction.Models;
using Crawlstone.Engine.Extraction.Requests;
using Crawlstone.Engine.Extraction.Results;
using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Extraction.Prompts;

// The two messages every talk starts with: what to do, and the page
internal static class PageMessages
{
    private const string Shortened = "The page is longer than the language model may read, so its end was left out.";

    // Its address, title and marks
    private const int FrameTokens = 200;

    // With less of a page there is nothing to find
    private const int LeastPageTokens = 200;

    // `unseen` is what goes along outside the messages, such as a schema
    public static IReadOnlyList<ChatMessage> Of(ModelTalk talk, PageText page, string instructions, string unseen = "")
    {
        if (string.IsNullOrWhiteSpace(page.Markdown)) throw ModelFailures.NoText();

        var taken = TextSize.TokensOf(instructions) + TextSize.TokensOf(unseen) + FrameTokens;
        var room = talk.Settings.MaxInputTokens - taken;
        if (room < LeastPageTokens) throw ModelFailures.NoRoom();

        var excerpt = PageExcerpt.Of(page.Markdown, room);
        if (excerpt.IsCut && !talk.Warnings.Contains(Shortened)) talk.Warnings.Add(Shortened);

        return
        [
            new ChatMessage(ChatRole.System, instructions),
            new ChatMessage(ChatRole.User, PageFrame.Around(page, excerpt.Text))
        ];
    }
}
