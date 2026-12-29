namespace Crawlstone.Engine.Content.Results;

/// <summary>
/// The values of an attribute of all elements that match a selector.
/// </summary>
/// <param name="Selector">The CSS selector of the elements.</param>
/// <param name="Attribute">The name of the attribute.</param>
/// <param name="Values">The values as the page has them, in its order; elements without the attribute have none.</param>
public sealed record PageAttribute(string Selector, string Attribute, IReadOnlyList<string> Values);
