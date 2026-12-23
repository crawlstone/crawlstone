namespace Crawlstone.Tests.Components.Ui.Primitives.Support;

public static class PartsPageExtensions
{
    extension(IRenderedComponent<PartsPage> cut)
    {
        // The parts' names as the owner shows them: its tabs, the trail's items or the table's column heads
        public IReadOnlyList<string> PartNames() =>
            [.. cut.FindAll(SelectorOf(cut.Instance.Owner)).Select(part => part.TextContent.Trim())];
    }

    private static string SelectorOf(PartsOwner owner) =>
        owner switch
        {
            PartsOwner.DataTable => "thead th",
            _ => throw new ArgumentOutOfRangeException(nameof(owner), owner, null)
        };
}
