using System.Net.Http.Headers;
using System.Text.Json;

namespace MouseButtons;

internal sealed class UpdateCheckResult
{
    public bool Ok { get; init; }

    public bool UpdateAvailable { get; init; }

    public string CurrentVersion { get; init; } = "";

    public string LatestVersion { get; init; } = "";

    public string? DownloadUrl { get; init; }

    public string Message { get; init; } = "";
}

internal static class UpdateCheck
{
    private const string LatestReleaseUrl = "https://api.github.com/repos/BandDewGunn/mouse-buttons/releases/latest";
    private const string ZipName = "MouseButtons-win-x64.zip";

    private static readonly HttpClient Http = CreateClient();

    public static HttpClient Client => Http;

    public static async Task<UpdateCheckResult> QueryAsync()
    {
        try
        {
            using var response = await Http.GetAsync(LatestReleaseUrl);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return Fail("На GitHub ещё нет опубликованного релиза.");

            if (!response.IsSuccessStatusCode)
                return Fail("Не удалось получить последний релиз с GitHub.");

            await using var stream = await response.Content.ReadAsStreamAsync();
            using var document = await JsonDocument.ParseAsync(stream);
            if (!document.RootElement.TryGetProperty("tag_name", out var tagProperty))
                return Fail("Не удалось сравнить версии.");

            var latestText = tagProperty.GetString()?.Trim().TrimStart('v', 'V') ?? "";
            var currentText = AppVersion.Current;
            if (!TryParse(currentText, out var current) || !TryParse(latestText, out var latest))
                return Fail("Не удалось сравнить версии.");

            var downloadUrl = FindDownloadUrl(document.RootElement);
            if (latest > current)
            {
                return new UpdateCheckResult
                {
                    Ok = true,
                    UpdateAvailable = true,
                    CurrentVersion = currentText,
                    LatestVersion = latestText,
                    DownloadUrl = downloadUrl,
                    Message = "Доступно обновление: " + currentText + " → " + latestText + ".",
                };
            }

            if (latest < current)
            {
                return new UpdateCheckResult
                {
                    Ok = true,
                    CurrentVersion = currentText,
                    LatestVersion = latestText,
                    Message = "Локальная версия " + currentText + " новее опубликованной " + latestText + ".",
                };
            }

            return new UpdateCheckResult
            {
                Ok = true,
                CurrentVersion = currentText,
                LatestVersion = latestText,
                Message = "Установлена последняя версия " + currentText + ".",
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or IOException)
        {
            return Fail("Не удалось проверить обновления: " + ex.Message);
        }
    }

    private static string? FindDownloadUrl(JsonElement release)
    {
        if (!release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            return null;

        foreach (var asset in assets.EnumerateArray())
        {
            if (!asset.TryGetProperty("name", out var name) || name.GetString() != ZipName)
                continue;
            if (asset.TryGetProperty("browser_download_url", out var url))
                return url.GetString();
        }

        return null;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(5),
        };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MouseButtons", AppVersion.Current));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    private static bool TryParse(string value, out Version version)
    {
        version = new Version(0, 0);
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var clean = value.Trim();
        var parts = clean.Split('.');
        if (parts.Length < 3)
            clean += string.Concat(Enumerable.Repeat(".0", 3 - parts.Length));

        return Version.TryParse(clean, out version!);
    }

    private static UpdateCheckResult Fail(string message) => new()
    {
        Ok = false,
        CurrentVersion = AppVersion.Current,
        Message = message,
    };
}
