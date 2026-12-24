namespace Crawlstone.Ui.Tests.Overlays.Support;

// A typed item for Combobox, so a test sees the item itself come back rather than the text it shows
public sealed record City(string Name, string State);
