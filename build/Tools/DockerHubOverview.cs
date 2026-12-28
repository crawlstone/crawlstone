using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Fallout.Common.Git;
using Fallout.Common.Tools.GitHub;

namespace Tools;

/// <summary>The README as the overview of the image on Docker Hub, which can't follow the paths in it.</summary>
static partial class DockerHubOverview
{
    const string Api = "https://hub.docker.com/v2";

    /// <summary>Turns the README's paths into addresses on GitHub, and throws on a link to a file that isn't there.</summary>
    public static string Create(string readme, GitRepository repository, string tag)
    {
        var withPictures = PicturePath.Replace(readme, x => repository.GetGitHubDownloadUrl(x.Value, tag));
        return LinkPath.Replace(withPictures, x => repository.GetGitHubBrowseUrl(x.Value, tag));
    }

    public static async Task PublishAsync(string overview, string image, string? username, string? token)
    {
        using var client = new HttpClient();
        var authorization = await SignInAsync(client, username, token);
        client.DefaultRequestHeaders.Authorization = authorization;

        var update = new
        {
            full_description = overview
        };

        var response = await client.PatchAsJsonAsync($"{Api}/repositories/{image}", update);
        if (response.IsSuccessStatusCode) return;

        var reason = await response.Content.ReadAsStringAsync();
        throw new HttpRequestException($"Docker Hub refused the overview with {response.StatusCode}: {reason}");
    }

    static async Task<AuthenticationHeaderValue> SignInAsync(HttpClient client, string? username, string? token)
    {
        var account = new
        {
            identifier = username,
            secret = token
        };

        var response = await client.PostAsJsonAsync($"{Api}/auth/token", account);
        response.EnsureSuccessStatusCode();

        var answer = await response.Content.ReadFromJsonAsync<JsonElement>();
        return new("Bearer", answer.GetProperty("access_token").GetString());
    }

    [GeneratedRegex("""(?<=\bsrc(set)?="|!\[[^\]]*\]\()(?!https?:)[^)"\s]+""")]
    private static partial Regex PicturePath { get; }

    [GeneratedRegex("""(?<=\bhref="|\]\()(?!https?:|mailto:|#)[^)"#\s]+""")]
    private static partial Regex LinkPath { get; }
}
