namespace Crawlstone.Engine.Features.Proxies.Checking;

/// <summary>
/// A proxy whose turn it is. A test that nothing but a suspicion asks for can be left out, and so can one that is only
/// owed, once another instance has run it.
/// </summary>
public sealed record WaitingCheck(Guid Id, bool IsSuspicion, bool IsOwed);
