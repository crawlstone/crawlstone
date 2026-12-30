using Microsoft.AspNetCore.Components;

namespace Crawlstone.Dashboard.Jobs;

/// <summary>
/// What a job's page puts into the header of its host.
/// </summary>
/// <param name="Title">The name of the job, or what stands there without one.</param>
/// <param name="Actions">What can be done with the job, <c>null</c> without one.</param>
public sealed record JobHead(string Title, RenderFragment? Actions = null);
