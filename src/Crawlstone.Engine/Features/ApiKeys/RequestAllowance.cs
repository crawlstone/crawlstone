namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// What a key may send in a minute.
/// </summary>
/// <param name="PerMinute">The limit per minute.</param>
/// <param name="Used">How much of the limit is used; it falls evenly, to zero within a minute at most.</param>
/// <param name="Remaining">How many requests the key may send now.</param>
public sealed record RequestAllowance(int PerMinute, int Used, int Remaining);
