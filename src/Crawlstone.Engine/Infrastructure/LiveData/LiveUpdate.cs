namespace Crawlstone.Engine.Infrastructure.LiveData;

/// <summary>
/// Something changed on a topic.
/// </summary>
/// <param name="Topic">The topic, one of the names such as <see cref="LiveTopics.Jobs"/>.</param>
/// <param name="Id">The id of the changed record, <c>null</c> when the update names none.</param>
public sealed record LiveUpdate(string Topic, Guid? Id = null);
