using AngleSharp.Css.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

// One compound selector and how it relates to the step before it: ' ', '>', '+' or '~'
public sealed record SelectorStep(char Combinator, ISelector Compound);
