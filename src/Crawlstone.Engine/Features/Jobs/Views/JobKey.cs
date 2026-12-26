namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// An API key to filter the jobs by.
/// </summary>
/// <param name="Id">Unique identifier of the key.</param>
/// <param name="Name">Name of the key.</param>
public sealed record JobKey(Guid Id, string Name);
