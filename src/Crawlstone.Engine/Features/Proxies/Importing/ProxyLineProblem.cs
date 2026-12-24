namespace Crawlstone.Engine.Features.Proxies.Importing;

/// <summary>Why a line adds no proxy. It names the line by its number, since its text can hold a password.</summary>
public sealed record ProxyLineProblem(int Number, string Message);
