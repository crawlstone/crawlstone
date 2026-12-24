namespace Crawlstone.Engine.Infrastructure.Live;

/// <summary>Something changed on a topic; `Id` names the record when there is one.</summary>
public sealed record LiveUpdate(string Topic, Guid? Id = null);
