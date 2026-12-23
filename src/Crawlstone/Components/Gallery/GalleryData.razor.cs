using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Gallery;

public partial class GalleryData
{
    private const string Curl =
        "curl https://crawlstone.example.com/api/v1/scrape \\\n"
        + "  -H \"Authorization: Bearer $CRAWLSTONE_KEY\" \\\n"
        + "  -d '{\"url\": \"https://example.com\"}'";

    private DateTimeOffset _loaded;

    private string? _opened;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    private IReadOnlyList<GalleryRequest> Requests { get; set; } = [];

    protected override void OnInitialized()
    {
        _loaded = Time.GetUtcNow();
        Requests =
        [
            new("https://example.com/pricing", Failed: false, _loaded.AddMinutes(-3)),
            new("https://docs.example.net/getting-started/authentication", Failed: false, _loaded.AddHours(-5)),
            new("https://shop.example.com/search?q=" + new string('a', 120), Failed: true, _loaded.AddDays(-2))
        ];
    }
}
