namespace Crawlstone.Engine.Tests.Testing.Messaging;

// A message only the tests know, whose handler proves the host's messaging before a feature has one
public sealed record RecordNote(Guid Id, string Text);
