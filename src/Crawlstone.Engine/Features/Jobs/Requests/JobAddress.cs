namespace Crawlstone.Engine.Features.Jobs.Requests;

/// <summary>A page a job starts with, and the key no other page of it has.</summary>
public sealed record JobAddress(Uri Url, string Key);
