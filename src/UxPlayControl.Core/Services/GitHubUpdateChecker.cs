using System.Net.Http.Headers;
using System.Text.Json;
using UxPlayControl.Core.Abstractions;
using UxPlayControl.Core.Models;

namespace UxPlayControl.Core.Services;

/// <summary>
/// Non-blocking GitHub Releases update checker targeting
/// <c>https://api.github.com/repos/idleLovely/uxplay-windows-airplay/releases/latest</c>.
/// </summary>
public sealed class GitHubUpdateChecker : IUpdateCheckerService, IDisposable
{
    /// <summary>
    /// Official GitHub API endpoint for the latest UxPlay Control release.
    /// </summary>
    public const string LatestReleaseEndpoint =
        "https://api.github.com/repos/idleLovely/uxplay-windows-airplay/releases/latest";

    /// <summary>
    /// User-Agent header sent with GitHub REST API requests.
    /// </summary>
    public const string UserAgentValue = "UxPlayControl/3.0.0";

    private readonly HttpClient _httpClient;
    private readonly bool _ownsClient;
    private readonly string _endpoint;
    private readonly TimeSpan _timeout;

    /// <summary>
    /// Initializes a new instance using a dedicated <see cref="HttpClient"/> and a short 4-second timeout.
    /// </summary>
    public GitHubUpdateChecker()
        : this(new HttpClient(), ownsClient: true, LatestReleaseEndpoint, TimeSpan.FromSeconds(4))
    {
    }

    /// <summary>
    /// Initializes a new instance with an injected <see cref="HttpClient"/> for unit testing.
    /// </summary>
    /// <param name="httpClient">HTTP client to execute requests.</param>
    /// <param name="endpoint">Optional override endpoint URI.</param>
    /// <param name="timeout">Optional per-request timeout.</param>
    public GitHubUpdateChecker(
        HttpClient httpClient,
        string endpoint = LatestReleaseEndpoint,
        TimeSpan? timeout = null)
        : this(httpClient, ownsClient: false, endpoint, timeout ?? TimeSpan.FromSeconds(4))
    {
    }

    private GitHubUpdateChecker(
        HttpClient httpClient,
        bool ownsClient,
        string endpoint,
        TimeSpan timeout)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
        _ownsClient = ownsClient;
        _endpoint = endpoint;
        _timeout = timeout;
    }

    /// <inheritdoc />
    public async Task<UpdateCheckResult> CheckForUpdatesAsync(
        string currentVersion,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currentVersion);

        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(_timeout);

        try
        {
            using HttpRequestMessage request = new(HttpMethod.Get, _endpoint);
            request.Headers.UserAgent.ParseAdd(UserAgentValue);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

            using HttpResponseMessage response = await _httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return UpdateCheckResult.UpToDateOrUnavailable(currentVersion);
            }

            await using Stream stream = await response.Content.ReadAsStreamAsync(cts.Token).ConfigureAwait(false);
            using JsonDocument doc = await JsonDocument.ParseAsync(stream, cancellationToken: cts.Token).ConfigureAwait(false);
            JsonElement root = doc.RootElement;

            bool isDraft = root.TryGetProperty("draft", out JsonElement draftEl) && draftEl.ValueKind == JsonValueKind.True;
            bool isPrerelease = root.TryGetProperty("prerelease", out JsonElement preEl) && preEl.ValueKind == JsonValueKind.True;
            if (isDraft || isPrerelease)
            {
                return UpdateCheckResult.UpToDateOrUnavailable(currentVersion);
            }

            string? tagName = root.TryGetProperty("tag_name", out JsonElement tagEl) ? tagEl.GetString() : null;
            string? htmlUrl = root.TryGetProperty("html_url", out JsonElement urlEl) ? urlEl.GetString() : null;
            string? title = root.TryGetProperty("name", out JsonElement nameEl) ? nameEl.GetString() : tagName;

            if (string.IsNullOrWhiteSpace(tagName) || string.IsNullOrWhiteSpace(htmlUrl))
            {
                return UpdateCheckResult.UpToDateOrUnavailable(currentVersion);
            }

            bool newer = UpdateVersionComparer.IsNewerRelease(currentVersion, tagName, ignorePrereleases: true);
            return newer
                ? new UpdateCheckResult(true, currentVersion, tagName.Trim(), htmlUrl.Trim(), title?.Trim())
                : UpdateCheckResult.UpToDateOrUnavailable(currentVersion, tagName.Trim());
        }
        catch
        {
            // Quietly swallow network errors, DNS failures, timeouts, or invalid JSON
            return UpdateCheckResult.UpToDateOrUnavailable(currentVersion);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_ownsClient)
        {
            _httpClient.Dispose();
        }
    }
}
