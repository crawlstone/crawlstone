using Crawlstone.Engine.ApiKeys.Limits;

namespace Crawlstone.Engine.ApiKeys.Endpoints;

/// <summary>
/// The calling key.
/// During a rotation, the last four and the end are those of the secret it sent.
/// </summary>
/// <param name="Name">The name of the key.</param>
/// <param name="LastFour">The last four characters of the secret sent.</param>
/// <param name="ExpiresAt">When the secret sent stops working, <c>null</c> without an end.</param>
/// <param name="Requests">The allowance of requests per minute.</param>
/// <param name="StatusRequests">The allowance of status requests per minute, counted apart.</param>
public sealed record MeResponse(
    string Name,
    string LastFour,
    DateTimeOffset? ExpiresAt,
    RequestAllowance Requests,
    RequestAllowance StatusRequests
);
