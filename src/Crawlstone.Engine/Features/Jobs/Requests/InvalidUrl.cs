namespace Crawlstone.Engine.Features.Jobs.Requests;

/// <summary>An address of a batch that no page can have; `Index` is its place in the request.</summary>
public sealed record InvalidUrl(int Index, string Text, string Problem);
