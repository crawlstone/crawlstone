using System.Text.RegularExpressions;

namespace Flint.Tests.Conventions.Support;

// Where the app itself opens connections or starts programs; whatever sends to a user's address uses IPageFetcher
public static partial class WaysOut
{
    // A file joins once a reviewer agreed that a caller can't choose the address it dials
    private static readonly HashSet<string> Known =
    [
        // The guarded network and the pool over it
        "src/Flint/Features/Fetching/Addresses/DnsHostResolver.cs",
        "src/Flint/Features/Fetching/Http/EgressNetwork.cs",
        "src/Flint/Features/Fetching/Http/HttpEgress.cs",
        "src/Flint/Features/Fetching/Http/HttpEgressPool.cs",
        "src/Flint/Features/Fetching/Http/PooledSender.cs",

        // Takes Chrome's connections, and leaves through the network
        "src/Flint/Features/Fetching/Gateway/EgressGateway.cs",

        // Starts Chrome with the gateway as its only way out
        "src/Flint/Features/Fetching/Browsing/ChromeProcess.cs",

        // Finds the Chromes of an earlier run
        "src/Flint/Features/Fetching/Browsing/ProcessIdentity.cs",

        // Starts the app itself to read a document, and ends that one in time
        "src/Flint/Features/Content/Documents/DocumentProcess.cs",
        "src/Flint/Features/Content/Documents/DocumentWorker.cs",

        // The owner's language model
        "src/Flint/Features/Extraction/ExtractionRegistration.cs",
        "src/Flint/Features/Extraction/Models/OpenAiClientFactory.cs",

        // The owner's search providers
        "src/Flint/Features/Searching/SearchingRegistration.cs",
        "src/Flint/Features/Searching/Providers/ProviderHttp.cs",
        "src/Flint/Features/Searching/Providers/BraveProvider.cs",
        "src/Flint/Features/Searching/Providers/SearXngProvider.cs",
        "src/Flint/Features/Searching/Providers/SerperProvider.cs"
    ];

    public static IReadOnlyCollection<string> Files => Known;

    public static IEnumerable<string> Violations(string file, IReadOnlyList<string> lines) =>
        Known.Contains(file)
            ? []
            : SourceRules.Code(file, lines)
                .Where(line => IsOne(line.Code))
                .Select(line => $"{file}:{line.Number}: {HintFor(line.Code)}");

    public static bool IsOne(string code) => Opening().IsMatch(code) || Starting().IsMatch(code);

    private static string HintFor(string code) =>
        Starting().IsMatch(code)
            ? "start no program: what it dials or reads is beyond the guard"
            : "fetch through IPageFetcher, whose guard checks each address";

    // By the name of the type, so a target-typed new() is found at its declaration
    [GeneratedRegex(
        @"\b(HttpClient|HttpMessageInvoker|HttpClientHandler|SocketsHttpHandler|IHttpClientFactory|AddHttpClient"
        + @"|WebClient|WebRequest|HttpWebRequest|TcpClient|UdpClient|Socket|ClientWebSocket|QuicConnection|SmtpClient"
        + @"|APIRequest|XmlUrlResolver|WithDefaultLoader|DefaultHttpRequester)\b|\bDns\."
        + @"|\bnew ([\w.]+\.)?Ping\b|\bPing\??\s+\w+\s*="
        + @"|\b(XDocument|XElement|XPathDocument)\.Load(Async)?\(")]
    private static partial Regex Opening();

    [GeneratedRegex(
        @"\bProcess\.|\bProcessStartInfo\b"
        + @"|\bProcess\??\s+\w+\s*=|\bnew ([\w.]+\.)?Process\b"
        + @"|\b(LaunchAsync|LaunchPersistentContextAsync|ConnectOverCDPAsync)\(")]
    private static partial Regex Starting();
}
