using Flint.Features.Jobs;

namespace Flint.Features.Activity;

/// <summary>A job that runs, with how far it is.</summary>
public sealed record RunningJob(Guid Id, JobKind Kind, string? Host, int Done, int Total);
