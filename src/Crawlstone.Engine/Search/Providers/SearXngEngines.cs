using System.Collections.Concurrent;
using Crawlstone.Engine.Search.Requests;

namespace Crawlstone.Engine.Search.Providers;

// Which of SearXNG's engines found something lately, so an engine it never gets an answer from hides no empty search
internal sealed class SearXngEngines(TimeProvider time)
{
    private static readonly TimeSpan Lately = TimeSpan.FromHours(1);

    private readonly ConcurrentDictionary<(SearXngEnginesKind Kind, string Name), DateTimeOffset> _found = new();

    public void Note(SearXngEnginesKind kind, IEnumerable<SearXngResult> results)
    {
        var now = time.GetUtcNow();
        foreach (var name in results.SelectMany(result => result.FoundBy))
        {
            _found[(kind, name)] = now;
        }
    }

    // Most of those that found something lately answered this time too, so nothing found means that there is nothing
    public bool DoMostAnswer(SearXngEnginesKind kind, IReadOnlyCollection<string> failed)
    {
        var since = time.GetUtcNow() - Lately;
        var working = _found
            .Where(engine => engine.Key.Kind == kind && engine.Value > since)
            .Select(engine => engine.Key.Name)
            .ToList();

        var lost = working.Count(failed.Contains);
        return working.Count - lost > lost;
    }
}

// SearXNG asks only the engines that know a time range or a language, and doesn't name the others
internal readonly record struct SearXngEnginesKind(SearchSource Source, TimeRangePreset? Range, string? Language);
