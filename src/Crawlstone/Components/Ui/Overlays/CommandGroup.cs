namespace Crawlstone.Components.Ui.Overlays;

/// <summary>A heading over related commands of a <see cref="CommandPalette"/>, hidden while none matches.</summary>
/// <param name="Heading">What the commands have in common, in a word or two ("Navigation", "Letters").</param>
public sealed record CommandGroup(string Heading, IReadOnlyList<CommandItem> Items) : CommandEntry;
