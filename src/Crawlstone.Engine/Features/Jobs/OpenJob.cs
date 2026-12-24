using System.Text.Json;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>A job that runs, with how many of its pages wait and how many are on their way to a worker.</summary>
public sealed record OpenJob(
    Guid Id,
    JobKind Kind,
    Uri? Url,
    // Without its secrets, as `Job` has it
    JsonElement Request,
    int Waiting,
    int Active
);
