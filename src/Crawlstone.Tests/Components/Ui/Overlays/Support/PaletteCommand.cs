namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

// A command's text and the one word of it no other command contains, so typing the word finds that command alone
public sealed record PaletteCommand(string Text, string Word);
