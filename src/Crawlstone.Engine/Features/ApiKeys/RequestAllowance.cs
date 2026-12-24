namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>What a key may send. `Used` falls evenly and is zero a minute after the last request.</summary>
public sealed record RequestAllowance(int PerMinute, int Used, int Remaining);
