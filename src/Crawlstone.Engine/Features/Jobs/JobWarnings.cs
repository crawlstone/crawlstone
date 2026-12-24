namespace Crawlstone.Engine.Features.Jobs;

/// <summary>What the caller of a job should know about its pages, in a sentence each.</summary>
internal static class JobWarnings
{
    private const string Where =
        "read without the job's actions, such as clicks and typing. Those run only on the site that was asked for, "
        + "and never over http when its address is https.";

    public static IReadOnlyList<string> Of(int withoutActions) =>
        withoutActions switch
        {
            0 => [],
            1 => [$"1 page was {Where}"],
            _ => [$"{withoutActions} pages were {Where}"]
        };
}
