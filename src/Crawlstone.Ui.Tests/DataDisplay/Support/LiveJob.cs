namespace Crawlstone.Ui.Tests.DataDisplay.Support;

// A row that changes while someone reads it: its id stays, its state moves on
public sealed record LiveJob(Guid Id, string Host, string State);
