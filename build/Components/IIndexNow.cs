using System.Net;
using System.Xml.Linq;
using Fallout.Common;
using Fallout.Common.CI.GitHubActions;
using Fallout.Common.IO;
using Serilog;
using Tools;

namespace Components;

/// <summary>Tells the search engines of IndexNow which pages of the docs a deployment changed.</summary>
interface IIndexNow : IDocs
{
    const string DocsUrl = "https://docs.crawlstone.com";

    [Secret]
    [Parameter("The key the docs show to the search engines of IndexNow. Without one nothing is submitted")]
    string? IndexNowKey => TryGetValue(() => IndexNowKey)?.Trim();

    private bool HasKey => !string.IsNullOrEmpty(IndexNowKey);

    private AbsolutePath ChangedPages => TemporaryDirectory / "changed-pages.txt";

    // Before the deployment, since the old pages are gone after it
    Target CompareDocs => _ => _
        .Description("Puts the IndexNow key into the built docs and lists the pages that differ from the live ones")
        .After(Docs)
        .OnlyWhenStatic(() => HasKey)
        .Executes(async () =>
        {
            (Site / $"{IndexNowKey}.txt").WriteAllText(IndexNowKey);

            var pages = await FindChangedPagesAsync();
            ChangedPages.WriteAllText(string.Join('\n', pages));
            Log.Information("{Count} pages changed: {Pages}", pages.Count, pages);
        });

    Target SubmitDocs => _ => _
        .Description("Submits the pages that CompareDocs listed to IndexNow, on GitHub only")
        .Requires(() => Host is GitHubActions)
        .OnlyWhenStatic(() => HasKey)
        .OnlyWhenDynamic(() => ChangedPages.FileExists())
        .Executes(() => IndexNow.SubmitAsync(new Uri(DocsUrl).Host, IndexNowKey, ChangedPages.ReadAllLines()));

    // A removed page counts as changed, so that the search engines drop it
    private async Task<IReadOnlyList<string>> FindChangedPagesAsync()
    {
        using var client = new HttpClient();
        var liveSitemap = await client.GetStringAsync($"{DocsUrl}/sitemap.xml");

        var builtPages = ReadPages((Site / "sitemap.xml").ReadAllText());
        var changed = ReadPages(liveSitemap).Except(builtPages).ToList();

        foreach (var page in builtPages)
        {
            if (await HasChangedAsync(client, page)) changed.Add(page);
        }

        return changed;
    }

    private static IReadOnlyList<string> ReadPages(string sitemap) =>
    [
        .. XDocument
            .Parse(sitemap)
            .Descendants()
            .Where(x => x.Name.LocalName is "loc")
            .Select(x => new Uri(new Uri(DocsUrl), x.Value).AbsoluteUri)
    ];

    // Rspress writes each page as Markdown too. Its HTML would differ whenever a script gets another name
    private async Task<bool> HasChangedAsync(HttpClient client, string page)
    {
        var path = new Uri(page).AbsolutePath;
        var file = path.EndsWith('/') ? $"{path}index.md" : $"{path}.md";
        using var response = await client.GetAsync($"{DocsUrl}{file}");

        if (response.StatusCode is HttpStatusCode.NotFound) return true;

        response.EnsureSuccessStatusCode();
        var live = await response.Content.ReadAsStringAsync();
        var built = (Site / file.TrimStart('/')).ReadAllText();
        return live != built;
    }
}
