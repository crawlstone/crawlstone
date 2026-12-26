namespace Crawlstone.Ui.Overlays.Menus;

/// <summary>
/// A heading over the items that follow it in a <see cref="DropdownMenu"/>; the arrows pass over it.
/// </summary>
/// <param name="Text">The heading, or the first line of an account's label (the person's name).</param>
/// <param name="Detail">A second line, muted under the first (the account's email).</param>
public sealed record DropdownMenuLabel(string Text, string? Detail = null) : DropdownMenuEntry;
