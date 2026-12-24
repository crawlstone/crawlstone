namespace Crawlstone.Engine.Tests.Features.Jobs.Support;

// A part of a job's completed pages, and what asks for the part after it
public sealed record JobPart(IReadOnlyList<string> Urls, string? Next);
