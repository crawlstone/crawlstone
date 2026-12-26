namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// The selector steps the relatives of an element have met, one bit mask per selector.
/// </summary>
/// <param name="Parent">Steps the parent has met.</param>
/// <param name="Above">Steps any ancestor has met.</param>
/// <param name="Previous">Steps the previous sibling has met.</param>
/// <param name="Earlier">Steps any earlier sibling has met.</param>
public sealed record SelectorContext(int[] Parent, int[] Above, int[] Previous, int[] Earlier);
