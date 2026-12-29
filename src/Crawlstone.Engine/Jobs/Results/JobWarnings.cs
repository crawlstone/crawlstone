namespace Crawlstone.Engine.Jobs.Results;

// What the caller of a job should know about its start and its pages, in a sentence each
internal static class JobWarnings
{
    private const string Where =
        "read without the job's actions, such as clicks and typing. Those run only on the site that was asked for, "
        + "and never over http when its address is https.";

    public static IReadOnlyList<string> Of(IReadOnlyList<string> ofStart, int withoutActions) =>
        withoutActions switch
        {
            0 => ofStart,
            1 => [.. ofStart, $"1 page was {Where}"],
            _ => [.. ofStart, $"{withoutActions} pages were {Where}"]
        };
}
