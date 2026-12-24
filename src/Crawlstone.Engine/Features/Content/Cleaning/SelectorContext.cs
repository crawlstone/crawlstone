namespace Crawlstone.Engine.Features.Content.Cleaning;

// The steps each relative of an element has met, one bit mask per selector
public sealed record SelectorContext(int[] Parent, int[] Above, int[] Previous, int[] Earlier);
