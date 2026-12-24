using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Content;

/// <summary>Whether PDFs and office documents are parsed.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DocumentOptions
{
    public bool Parse { get; init; } = true;

    public int? MaxPages { get; init; }
}
