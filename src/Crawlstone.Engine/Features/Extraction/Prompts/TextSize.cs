namespace Crawlstone.Engine.Features.Extraction.Prompts;

// An estimate of tokens in quarters, since no provider tells which tokenizer its model has
internal static class TextSize
{
    private const int QuartersPerToken = 4;

    // Chinese, Japanese and Korean start about here, and take about a token for each character
    private const char FirstDense = '\u2E80';

    public static int TokensOf(string text) =>
        (int)(text.Sum(character => (long)QuartersOf(character)) / QuartersPerToken);

    // How many characters from the start fit into that many tokens
    public static int FittingLength(string text, int tokens)
    {
        var left = (long)tokens * QuartersPerToken;

        for (var index = 0; index < text.Length; index++)
        {
            left -= QuartersOf(text[index]);
            if (left < 0) return index;
        }

        return text.Length;
    }

    private static int QuartersOf(char character) => character >= FirstDense ? QuartersPerToken : 1;
}
