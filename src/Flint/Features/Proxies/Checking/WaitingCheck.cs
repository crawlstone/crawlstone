namespace Flint.Features.Proxies.Checking;

/// <summary>A proxy whose turn it is; a test that nothing but a suspicion asks for can be left out.</summary>
public sealed record WaitingCheck(Guid Id, bool IsSuspicion);
