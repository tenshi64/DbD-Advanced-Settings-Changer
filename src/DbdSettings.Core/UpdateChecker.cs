using System.Text.Json;

namespace DbdSettings.Core;

public sealed record Release(Version Version, string Url);

/// <summary>Asks GitHub for the latest release of the repository the app was built from.</summary>
public static class UpdateChecker
{
    public static async Task<Release?> FindNewerAsync(HttpClient http, string repositoryUrl, Version current)
    {
        try
        {
            var repository = new Uri(repositoryUrl).AbsolutePath.Trim('/');
            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{repository}/releases/latest");
            request.Headers.UserAgent.ParseAdd("DbD-Settings-Changer");
            using var response = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return null;
            var release = Parse(await response.Content.ReadAsStringAsync(), repositoryUrl);
            return release?.Version > current ? release : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or UriFormatException)
        {
            // Being offline is no reason to bother the player.
            return null;
        }
    }

    /// <summary>Reads a release, accepting only a link that stays inside the same repository.</summary>
    public static Release? Parse(string json, string repositoryUrl)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("tag_name", out var tag)
            || !document.RootElement.TryGetProperty("html_url", out var link)
            || !Version.TryParse(tag.GetString()?.TrimStart('v'), out var version)
            || link.GetString() is not { } url
            || !url.StartsWith(repositoryUrl.TrimEnd('/') + "/releases/", StringComparison.OrdinalIgnoreCase))
            return null;
        return new Release(version, url);
    }
}
