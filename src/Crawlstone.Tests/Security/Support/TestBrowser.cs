using System.Net;
using System.Text.RegularExpressions;
using Crawlstone.Security.Routes;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Crawlstone.Tests.Security.Support;

// Keeps cookies between requests and sends a page's forms with their antiforgery token
public sealed partial class TestBrowser(IAlbaHost host, string address)
{
    private readonly Dictionary<string, string> _cookies = [];

    public Task<BrowserAnswer> GetAsync(string url) => SendAsync(scenario => scenario.Get.Url(url));

    public async Task<BrowserAnswer> SubmitAsync(string url, Dictionary<string, string> fields)
    {
        var page = await GetAsync(url);
        var token = Token().Match(page.Body).Groups["token"].Value;

        var sent = new Dictionary<string, string>(fields)
        {
            ["__RequestVerificationToken"] = token
        };

        return await SendAsync(scenario => scenario.Post.FormData(sent).ToUrl(url));
    }

    // The shell's button is in a circuit, so the token comes from a document that has a form too
    public async Task<BrowserAnswer> SignOutAsync()
    {
        var page = await GetAsync(AnonymousRoutes.AccessDenied);
        var sent = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token().Match(page.Body).Groups["token"].Value
        };

        return await SendAsync(scenario => scenario.Post.FormData(sent).ToUrl(AnonymousRoutes.SignOut));
    }

    public TestBrowser Copy()
    {
        var copy = new TestBrowser(host, address);
        foreach (var (name, value) in _cookies)
        {
            copy._cookies[name] = value;
        }

        return copy;
    }

    private async Task<BrowserAnswer> SendAsync(Action<Scenario> request)
    {
        var result = await host.Scenario(scenario =>
        {
            request(scenario);
            scenario.IgnoreStatusCode();
            scenario.ConfigureHttpContext(Identify);
        });

        var response = result.Context.Response;
        Keep(response);
        var body = await result.ReadAsTextAsync();

        return new BrowserAnswer(response.StatusCode, response.Headers.Location.ToString(), body);
    }

    private void Identify(HttpContext context)
    {
        context.Connection.RemoteIpAddress = IPAddress.Parse(address);
        context.Request.Headers.Cookie = string.Join("; ", _cookies.Select(cookie => $"{cookie.Key}={cookie.Value}"));
    }

    public void Keep(HttpResponse response)
    {
        var sent = response.Headers.SetCookie
            .OfType<string>()
            .ToList();

        foreach (var cookie in SetCookieHeaderValue.ParseList(sent))
        {
            var name = cookie.Name.ToString();
            var value = cookie.Value.ToString();

            if (value.Length == 0) _cookies.Remove(name);
            else _cookies[name] = value;
        }
    }

    [GeneratedRegex("""name="__RequestVerificationToken" value="(?<token>[^"]+)""")]
    private static partial Regex Token();
}
