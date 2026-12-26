using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Tests.Extraction.Support;

internal sealed record ScriptedCall(IReadOnlyList<ChatMessage> Messages, ChatOptions Options)
{
    public string Instructions => Messages[0].Text;

    public string Page => Messages[1].Text;

    public bool HasSchema => Options.ResponseFormat is ChatResponseFormatJson { Schema: not null };
}
