namespace Flint.Features.Jobs;

/// <summary>What the caller of a job should know about its pages, in a sentence each.</summary>
internal static class JobWarnings
{
    private const string Where =
        "read without the actions, which run only on the site that was asked for, "
        + "and not over http when that is https.";

    public static IReadOnlyList<string> Of(int withoutActions) =>
        withoutActions switch
        {
            0 => [],
            1 => [$"1 page was {Where}"],
            _ => [$"{withoutActions} pages were {Where}"]
        };
}
