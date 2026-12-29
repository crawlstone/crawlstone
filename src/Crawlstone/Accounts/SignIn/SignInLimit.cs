using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Crawlstone.Components.Pages;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.RateLimiting;

namespace Crawlstone.Accounts.SignIn;

/// <summary>
/// Ten tries a minute for each caller, so nobody guesses passwords or keeps the server busy hashing them.
/// </summary>
public sealed class SignInLimit : IRateLimiterPolicy<string>
{
    public const string Policy = "SignIn";

    private const int Tries = 10;

    // The answer goes to a person, so it is a page
    public Func<OnRejectedContext, CancellationToken, ValueTask> OnRejected { get; } = AnswerAsync;

    public RateLimitPartition<string> GetPartition(HttpContext httpContext)
    {
        var caller = CallerOf(httpContext.Connection.RemoteIpAddress);
        return RateLimitPartition.GetFixedWindowLimiter(caller, _ => CreateWindow());
    }

    // By the first 48 bits of an IPv6 address, as much as one customer of a network can get
    private static string CallerOf(IPAddress? address) =>
        address is { AddressFamily: AddressFamily.InterNetworkV6, IsIPv4MappedToIPv6: false }
            ? Convert.ToHexString(address.GetAddressBytes().AsSpan(0, 6))
            : address?.ToString() ?? "";

    private static FixedWindowRateLimiterOptions CreateWindow() =>
        new()
        {
            PermitLimit = Tries,
            Window = TimeSpan.FromMinutes(1)
        };

    private static async ValueTask AnswerAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var document = new RazorComponentResult<TooManyTriesDocument>
        {
            StatusCode = StatusCodes.Status429TooManyRequests
        };

        await document.ExecuteAsync(context.HttpContext);
    }
}
