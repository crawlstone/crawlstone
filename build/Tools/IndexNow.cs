using System.Net.Http.Json;
using Fallout.Common;
using Serilog;

namespace Tools;

/// <summary>Submits pages to IndexNow, which passes them on to Bing and the other search engines that take part.</summary>
static class IndexNow
{
    const string Endpoint = "https://api.indexnow.org/indexnow";

    public static async Task SubmitAsync(string host, string? key, IReadOnlyList<string> pages)
    {
        if (pages.Count is 0) return;

        using var client = new HttpClient();
        var submission = new { host, key, urlList = pages };
        using var response = await client.PostAsJsonAsync(Endpoint, submission);
        var answer = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, $"IndexNow refused the pages with {(int)response.StatusCode}: {answer}");
        Log.Information("IndexNow took {Count} pages with {Status}", pages.Count, (int)response.StatusCode);
    }
}
