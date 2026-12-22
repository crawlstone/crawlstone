namespace Flint.Features.Content.MainContent;

// Which candidate is the page's content; the stripped body is the yardstick (30 §4)
public static class MainContentRule
{
    // Below this the stripped body has lost the page
    public const int TooSmall = 100;

    public const double MarkedShare = 0.5;

    public static bool TakesBody(int stripped, int body) => stripped < TooSmall && body >= TooSmall;

    public static bool TakesMarked(int marked, int stripped) => marked > 0 && marked >= MarkedShare * stripped;
}
