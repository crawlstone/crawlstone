namespace Crawlstone.Engine.Features.Proxies.Checking;

/// <summary>
/// A proxy whose turn for a background test has come.
/// </summary>
/// <param name="Id">The id of the proxy.</param>
/// <param name="IsSuspicion">
/// Whether only a suspicion asks for the test, so that it can be left out.
/// </param>
/// <param name="IsOwed">
/// Whether the test is only owed, so that it is left out when another instance ran it.
/// </param>
public sealed record WaitingCheck(Guid Id, bool IsSuspicion, bool IsOwed);
