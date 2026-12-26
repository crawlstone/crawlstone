namespace Crawlstone.Engine.Features.Extraction.Schemas;

// A pair of keywords that limits a count, with the count it limits
internal sealed record CountKeywords(
    string Least,
    string Most,
    int Count,
    string Unit
);
