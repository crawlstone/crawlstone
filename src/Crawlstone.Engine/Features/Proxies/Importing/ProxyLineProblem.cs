namespace Crawlstone.Engine.Features.Proxies.Importing;

/// <summary>
/// Why a line adds no proxy.
/// </summary>
/// <param name="Number">The line number, which names the line since its text can hold a password.</param>
/// <param name="Message">Why the line adds no proxy.</param>
public sealed record ProxyLineProblem(int Number, string Message);
