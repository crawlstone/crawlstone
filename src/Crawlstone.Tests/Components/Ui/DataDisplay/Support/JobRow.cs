namespace Crawlstone.Tests.Components.Ui.DataDisplay.Support;

// A row the table tests list: text, a small count and a number a format writes with group separators
public sealed record JobRow(string Host, int Pages, int Number);
