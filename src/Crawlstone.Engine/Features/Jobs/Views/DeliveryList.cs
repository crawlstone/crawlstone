namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>The latest events of a job's webhook, the newest first, and how all of them stand.</summary>
public sealed record DeliveryList(IReadOnlyList<DeliveryRow> Latest, int Total, int GivenUp);
