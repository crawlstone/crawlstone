namespace Crawlstone.Tests.Components.Ui.Forms.Support;

// A typed item for Select, so a test sees the item itself come back rather than the option's text
public sealed record District(int Number, string Name);
