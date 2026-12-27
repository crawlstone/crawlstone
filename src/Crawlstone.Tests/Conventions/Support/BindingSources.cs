using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions.Support;

// The app's markup read for fields that would lose typed letters on a slow line, as "<file>:<line>: <what to do>"
public static class BindingSources
{
    private const string Hint = "bind with @bind:get, @bind:set and @bind:event, and check with scripts/qa/typing.js";

    public static IEnumerable<string> UnboundTyping() =>
        StyleSources.MarkupFiles.SelectMany(file => Markup
            .UnboundTypingLines(File.ReadAllText(Path.Combine(TestSources.RepositoryDirectory, file)))
            .Select(line => $"{file}:{line}: {Hint}"));
}
