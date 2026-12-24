using Crawlstone.Engine.Features;

namespace Crawlstone.Features.Playground.Pages;

// SignalR closes a circuit whose browser sends more than 32 KB at once, and each key sends the whole field
internal static class FieldLimits
{
    public const int Address = 4_096;

    public const int Query = 500;

    public const int Lines = 4_000;

    public const int LongText = 8_000;
}
