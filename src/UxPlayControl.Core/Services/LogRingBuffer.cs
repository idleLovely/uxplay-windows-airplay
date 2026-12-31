using UxPlayControl.Core.Models;

namespace UxPlayControl.Core.Services;

/// <summary>
/// Thread-safe, fixed-capacity ring buffer for live <c>uxplay-windows.exe</c> output lines.
/// </summary>
public sealed class LogRingBuffer
{
    private readonly Lock _sync = new();
    private readonly Queue<UxPlayLogEntry> _entries;

    /// <summary>
    /// Initializes a new instance with the specified maximum line capacity.
    /// </summary>
    /// <param name="capacity">Maximum number of log entries retained in memory (minimum 1).</param>
    public LogRingBuffer(int capacity = 500)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        Capacity = capacity;
        _entries = new Queue<UxPlayLogEntry>(Math.Min(capacity, 64));
    }

    /// <summary>
    /// Gets the maximum number of log entries retained in memory.
    /// </summary>
    public int Capacity { get; }

    /// <summary>
    /// Gets the current number of buffered log entries.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>
    /// Appends a new log entry, evicting the oldest entry if <see cref="Capacity"/> is reached.
    /// Blank or whitespace-only lines are ignored.
    /// </summary>
    /// <param name="entry">Log entry to append.</param>
    /// <returns><see langword="true"/> if appended; <see langword="false"/> if empty.</returns>
    public bool Append(UxPlayLogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (string.IsNullOrWhiteSpace(entry.Message))
        {
            return false;
        }

        UxPlayLogEntry sanitized = entry with { Message = entry.Message.TrimEnd('\r', '\n') };

        lock (_sync)
        {
            while (_entries.Count >= Capacity)
            {
                _entries.Dequeue();
            }

            _entries.Enqueue(sanitized);
        }

        return true;
    }

    /// <summary>
    /// Appends a raw text message with an optional timestamp.
    /// </summary>
    /// <param name="stream">Source stream name.</param>
    /// <param name="message">Message text.</param>
    /// <param name="timestamp">Optional explicit timestamp.</param>
    /// <returns><see langword="true"/> if appended; otherwise <see langword="false"/>.</returns>
    public bool Append(string stream, string message, DateTimeOffset? timestamp = null) =>
        Append(new UxPlayLogEntry(timestamp ?? DateTimeOffset.Now, stream, message));

    /// <summary>
    /// Clears all buffered entries.
    /// </summary>
    public void Clear()
    {
        lock (_sync)
        {
            _entries.Clear();
        }
    }

    /// <summary>
    /// Returns an immutable point-in-time snapshot of buffered entries in chronological order.
    /// </summary>
    /// <returns>Ordered list of buffered entries.</returns>
    public IReadOnlyList<UxPlayLogEntry> Snapshot()
    {
        lock (_sync)
        {
            return [.. _entries];
        }
    }

    /// <summary>
    /// Formats all buffered entries into a single newline-delimited text block.
    /// </summary>
    /// <returns>Formatted log output.</returns>
    public string FormatAll()
    {
        IReadOnlyList<UxPlayLogEntry> items = Snapshot();
        return items.Count == 0
            ? string.Empty
            : string.Join(Environment.NewLine, items.Select(e => e.FormatLine()));
    }
}

/// <summary>
/// Infers live AirPlay connection transitions from <c>uxplay-windows</c> log lines.
/// </summary>
public static class ConnectionStateParser
{
    /// <summary>
    /// Computes the next <see cref="ReceiverConnectionState"/> given the current state,
    /// a newly emitted log line, and whether the receiver process is running.
    /// </summary>
    /// <param name="current">Current connection state.</param>
    /// <param name="logLine">Newly observed log line.</param>
    /// <param name="isProcessRunning">Whether <c>uxplay-windows.exe</c> is alive.</param>
    /// <returns>Updated <see cref="ReceiverConnectionState"/>.</returns>
    public static ReceiverConnectionState InferNextState(
        ReceiverConnectionState current,
        string? logLine,
        bool isProcessRunning)
    {
        if (!isProcessRunning)
        {
            return ReceiverConnectionState.Stopped;
        }

        if (string.IsNullOrWhiteSpace(logLine))
        {
            return current == ReceiverConnectionState.Stopped
                ? ReceiverConnectionState.IdleListening
                : current;
        }

        if (ContainsAny(logLine,
                "Connection closed",
                "client disconnected",
                "raop_rtp_mirror stopped",
                "video_renderer_stop",
                "Engine exited",
                "Session ended"))
        {
            return ReceiverConnectionState.IdleListening;
        }

        if (ContainsAny(logLine,
                "raop_rtp_mirror starting",
                "Begin streaming to GStreamer video",
                "starting mirroring",
                "video_renderer_init",
                "first video packet"))
        {
            return ReceiverConnectionState.StreamingMirror;
        }

        if (ContainsAny(logLine,
                "raop_rtp starting audio",
                "AirPlay Audio (ALAC)",
                "audio_renderer_start",
                "ALAC audio stream"))
        {
            return current == ReceiverConnectionState.StreamingMirror
                ? ReceiverConnectionState.StreamingMirror
                : ReceiverConnectionState.StreamingAudio;
        }

        if (ContainsAny(logLine,
                "Accepted IPv",
                "Connection from",
                "client connected",
                "pair-verify",
                "fp-setup"))
        {
            return current is ReceiverConnectionState.StreamingMirror or ReceiverConnectionState.StreamingAudio
                ? current
                : ReceiverConnectionState.Connecting;
        }

        return current == ReceiverConnectionState.Stopped
            ? ReceiverConnectionState.IdleListening
            : current;
    }

    private static bool ContainsAny(string text, params ReadOnlySpan<string> needles)
    {
        foreach (string needle in needles)
        {
            if (text.Contains(needle, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
