namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// The events of a job's webhook.
/// </summary>
/// <param name="Latest">At most the 100 latest events, the newest first.</param>
/// <param name="Total">All events of the job.</param>
/// <param name="GivenUp">How many of all events were given up.</param>
public sealed record DeliveryList(IReadOnlyList<DeliveryRow> Latest, int Total, int GivenUp);
