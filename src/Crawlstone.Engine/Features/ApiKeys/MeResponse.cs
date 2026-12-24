namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>The calling key. During a rotation the last four and the end are those of the secret it sent.</summary>
public sealed record MeResponse(
    string Name,
    string LastFour,
    DateTimeOffset? ExpiresAt,
    RequestAllowance Requests,
    RequestAllowance StatusRequests
);
