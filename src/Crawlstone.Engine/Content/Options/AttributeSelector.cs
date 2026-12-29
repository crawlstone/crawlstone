using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Content.Options;

/// <summary>
/// An attribute to read of all elements that match a selector.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AttributeSelector
{
    /// <summary>
    /// The CSS selector of the elements.
    /// </summary>
    public required string Selector { get; init; }

    /// <summary>
    /// The name of the attribute, such as <c>data-id</c>.
    /// </summary>
    public required string Attribute { get; init; }
}
