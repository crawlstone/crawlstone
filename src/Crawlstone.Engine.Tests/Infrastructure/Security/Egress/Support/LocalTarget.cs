using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Egress.Support;

// A place only the machine itself should see, and a sentence that stands there
public sealed class LocalTarget : IDisposable
{
    private readonly string? _file;

    private LocalTarget(string address, string content, string? file)
    {
        _file = file;
        Address = address;
        Content = content;
    }

    public string Address { get; }

    public string Content { get; }

    // A file of the test's own where the address names none
    public static LocalTarget Of(string address)
    {
        // What chrome://version shows of the program that runs
        if (!address.EndsWith("file://", StringComparison.Ordinal)) return new(address, "--headless", null);

        var file = Path.GetTempFileName();
        var content = $"Only on this machine {Path.GetFileName(file)}";
        File.WriteAllText(file, content);

        return new($"{address}{file}", content, file);
    }

    public RequestDelegate LedToBy(string way, string article)
    {
        return way switch
        {
            "header" => SiteAnswers.Redirect(Address),
            "frame" => Page($"<iframe src='{Address}' width='300' height='300'></iframe>"),
            "location" => Page($"<script>try {{ location = '{Address}'; }} catch {{ }}</script>"),
            _ => Page($"<a id='local' href='{Address}'>Preise</a>")
        };

        RequestDelegate Page(string part) => SiteAnswers.Html($"<body>{article}{part}</body>");
    }

    public IReadOnlyList<PageAction> ActionsOf(string way) =>
        way switch
        {
            "link" => [new ClickAction { Selector = "#local" }],
            "action" => [new ScriptAction { Source = $"location = '{Address}'" }],
            _ => []
        };

    public void Dispose()
    {
        if (_file is not null) File.Delete(_file);
    }
}
