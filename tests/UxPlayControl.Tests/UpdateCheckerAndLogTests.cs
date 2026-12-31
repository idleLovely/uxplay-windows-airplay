using System.Net;
using System.Text;
using UxPlayControl.Core.Models;
using UxPlayControl.Core.Services;
using Xunit;

namespace UxPlayControl.Tests;

public sealed class UpdateCheckerAndLogTests
{
    [Theory]
    [InlineData("3.0.0", "v3.1.0", true)]
    [InlineData("3.0.0", "3.0.1", true)]
    [InlineData("3.0.0", "v4.0.0", true)]
    [InlineData("3.0.0", "v3.0.0", false)]
    [InlineData("3.0.0", "v2.1.0", false)]
    [InlineData("3.0.0", "v2.0.0.1736", false)]
    [InlineData("3.0.0", "v3.1.0-beta.1", false)]
    [InlineData("3.0.0", "not-a-version", false)]
    public void UpdateVersionComparer_IsNewerRelease_ComparesCorrectly(
        string current,
        string candidate,
        bool expectedNewer)
    {
        bool actual = UpdateVersionComparer.IsNewerRelease(current, candidate);
        Assert.Equal(expectedNewer, actual);
    }

    [Fact]
    public async Task GitHubUpdateChecker_NewerStableRelease_ReturnsUpdateAndSendsUserAgent()
    {
        string? capturedUserAgent = null;
        StubHttpMessageHandler handler = new(req =>
        {
            capturedUserAgent = req.Headers.UserAgent.ToString();
            const string json = """
                {
                  "tag_name": "v3.2.0",
                  "name": "UxPlay Control v3.2.0",
                  "html_url": "https://github.com/idleLovely/uxplay-windows-airplay/releases/tag/v3.2.0",
                  "draft": false,
                  "prerelease": false
                }
                """;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            };
        });

        using HttpClient httpClient = new(handler);
        using GitHubUpdateChecker checker = new(httpClient);

        UpdateCheckResult result = await checker.CheckForUpdatesAsync("3.0.0");

        Assert.True(result.IsUpdateAvailable);
        Assert.Equal("v3.2.0", result.LatestTag);
        Assert.Equal("https://github.com/idleLovely/uxplay-windows-airplay/releases/tag/v3.2.0", result.ReleaseUrl);
        Assert.Contains("UxPlayControl/3.0.0", capturedUserAgent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GitHubUpdateChecker_PrereleaseOrOlderTag_ReturnsNotAvailable()
    {
        StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """{"tag_name":"v3.5.0-rc.1","html_url":"https://example.com","prerelease":true}""",
                Encoding.UTF8,
                "application/json"),
        });

        using HttpClient httpClient = new(handler);
        using GitHubUpdateChecker checker = new(httpClient);

        UpdateCheckResult result = await checker.CheckForUpdatesAsync("3.0.0");

        Assert.False(result.IsUpdateAvailable);
    }

    [Fact]
    public async Task GitHubUpdateChecker_NetworkOffline_ReturnsUnavailableWithoutThrowing()
    {
        StubHttpMessageHandler handler = new(_ => throw new HttpRequestException("No internet connection"));
        using HttpClient httpClient = new(handler);
        using GitHubUpdateChecker checker = new(httpClient);

        UpdateCheckResult result = await checker.CheckForUpdatesAsync("3.0.0");

        Assert.False(result.IsUpdateAvailable);
    }

    [Fact]
    public void LogRingBuffer_EnforcesCapacityEvictsOldestAndIgnoresBlankLines()
    {
        LogRingBuffer buffer = new(capacity: 3);

        Assert.False(buffer.Append("stdout", "   "));
        Assert.True(buffer.Append("stdout", "Line 1"));
        Assert.True(buffer.Append("stdout", "Line 2"));
        Assert.True(buffer.Append("stdout", "Line 3"));
        Assert.True(buffer.Append("stderr", "Line 4"));

        Assert.Equal(3, buffer.Count);
        IReadOnlyList<UxPlayLogEntry> snapshot = buffer.Snapshot();
        Assert.Equal("Line 2", snapshot[0].Message);
        Assert.Equal("Line 3", snapshot[1].Message);
        Assert.Equal("Line 4", snapshot[2].Message);

        string formatted = buffer.FormatAll();
        Assert.DoesNotContain("Line 1", formatted, StringComparison.Ordinal);
        Assert.Contains("Line 4", formatted, StringComparison.Ordinal);

        buffer.Clear();
        Assert.Equal(0, buffer.Count);
    }

    [Fact]
    public void ConnectionStateParser_TracksLifecycleFromStoppedToStreamingAndBack()
    {
        ReceiverConnectionState state = ReceiverConnectionState.Stopped;

        state = ConnectionStateParser.InferNextState(state, "Session started", isProcessRunning: true);
        Assert.Equal(ReceiverConnectionState.IdleListening, state);

        state = ConnectionStateParser.InferNextState(state, "Accepted IPv4 client on socket 24", isProcessRunning: true);
        Assert.Equal(ReceiverConnectionState.Connecting, state);

        state = ConnectionStateParser.InferNextState(state, "raop_rtp starting audio stream", isProcessRunning: true);
        Assert.Equal(ReceiverConnectionState.StreamingAudio, state);

        state = ConnectionStateParser.InferNextState(state, "raop_rtp_mirror starting mirroring", isProcessRunning: true);
        Assert.Equal(ReceiverConnectionState.StreamingMirror, state);

        state = ConnectionStateParser.InferNextState(state, "Connection closed by remote", isProcessRunning: true);
        Assert.Equal(ReceiverConnectionState.IdleListening, state);

        state = ConnectionStateParser.InferNextState(state, null, isProcessRunning: false);
        Assert.Equal(ReceiverConnectionState.Stopped, state);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}
