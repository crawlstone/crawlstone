using AngleSharp.Css.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// One compound selector and how it relates to the step before it.
/// </summary>
/// <param name="Combinator">Relation to the step before: <c>' '</c>, <c>&gt;</c>, <c>+</c> or <c>~</c>.</param>
/// <param name="Compound">The compound selector an element has to match.</param>
public sealed record SelectorStep(char Combinator, ISelector Compound);
