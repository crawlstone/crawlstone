namespace Flint.Features.Content.MainContent;

// What a candidate holds: its visible characters and the structures an extractor tends to lose
public sealed record ContentShape(int Text, int Tables, int CodeBlocks, int Lists);
