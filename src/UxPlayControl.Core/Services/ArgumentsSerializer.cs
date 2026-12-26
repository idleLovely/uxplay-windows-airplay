using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UxPlayControl.Core.Models;

namespace UxPlayControl.Core.Services;

/// <summary>
/// Parses and serializes UxPlay <c>arguments.txt</c> content using
/// <c>QProcess::splitCommand</c>-compatible tokenization.
/// </summary>
public static partial class ArgumentsSerializer
{
    [GeneratedRegex(@"^\d{3,4}x\d{3,4}(@\d{2,3})?$", RegexOptions.CultureInvariant)]
    private static partial Regex ResolutionPattern();

    /// <summary>
    /// Tokenizes a command-line string following Qt's <c>QProcess::splitCommand</c> quoting rules.
    /// </summary>
    /// <param name="content">Raw text read from <c>arguments.txt</c>.</param>
    /// <returns>Ordered list of parsed command tokens.</returns>
    public static IReadOnlyList<string> Tokenize(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return [];
        }

        List<string> tokens = [];
        StringBuilder current = new();
        bool inQuotes = false;
        bool hasToken = false;

        for (int i = 0; i < content.Length; i++)
        {
            char ch = content[i];

            if (ch == '"')
            {
                if (inQuotes && i + 1 < content.Length && content[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                    hasToken = true;
                }
            }
            else if (char.IsWhiteSpace(ch) && !inQuotes)
            {
                if (hasToken)
                {
                    tokens.Add(current.ToString());
                    current.Clear();
                    hasToken = false;
                }
            }
            else
            {
                current.Append(ch);
                hasToken = true;
            }
        }

        if (hasToken)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }

    /// <summary>
    /// Parses <c>arguments.txt</c> text into strongly-typed <see cref="UxPlayOptions"/>,
    /// preserving any unrecognized flags inside <see cref="UxPlayOptions.ExtraArguments"/>.
    /// </summary>
    /// <param name="content">Raw contents of <c>arguments.txt</c>.</param>
    /// <returns>Parsed <see cref="UxPlayOptions"/> instance.</returns>
    public static UxPlayOptions Parse(string? content)
    {
        IReadOnlyList<string> tokens = Tokenize(content);
        if (tokens.Count == 0)
        {
            return UxPlayOptions.Default;
        }

        string deviceName = "uxplay-windows";
        bool hideHostname = false;
        bool fullscreen = false;
        bool enableHevc = false;
        bool requirePin = false;
        string resolution = string.Empty;
        string audioLatency = string.Empty;
        List<string> extras = [];

        for (int i = 0; i < tokens.Count; i++)
        {
            string token = tokens[i];
            switch (token)
            {
                case "-n" when i + 1 < tokens.Count:
                    deviceName = tokens[++i];
                    break;
                case "-nh":
                    hideHostname = true;
                    break;
                case "-fs":
                    fullscreen = true;
                    break;
                case "-h265":
                    enableHevc = true;
                    break;
                case "-pin":
                    requirePin = true;
                    break;
                case "-s" when i + 1 < tokens.Count:
                    resolution = tokens[++i];
                    break;
                case "-al" when i + 1 < tokens.Count:
                    audioLatency = tokens[++i];
                    break;
                default:
                    extras.Add(FormatToken(token));
                    break;
            }
        }

        return new UxPlayOptions
        {
            DeviceName = deviceName,
            HideHostname = hideHostname,
            Fullscreen = fullscreen,
            EnableHevc4K = enableHevc,
            RequirePin = requirePin,
            Resolution = resolution,
            AudioLatency = audioLatency,
            ExtraArguments = string.Join(' ', extras),
        };
    }

    /// <summary>
    /// Serializes <see cref="UxPlayOptions"/> into a clean <c>arguments.txt</c> string.
    /// </summary>
    /// <param name="options">Options to serialize.</param>
    /// <returns>Formatted command line compatible with <c>uxplay-windows</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is null.</exception>
    public static string Serialize(UxPlayOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> parts = [];

        string name = string.IsNullOrWhiteSpace(options.DeviceName)
            ? "uxplay-windows"
            : options.DeviceName.Trim();
        parts.Add("-n");
        parts.Add(FormatToken(name));

        if (options.HideHostname)
        {
            parts.Add("-nh");
        }

        if (options.Fullscreen)
        {
            parts.Add("-fs");
        }

        if (options.EnableHevc4K)
        {
            parts.Add("-h265");
        }

        if (options.RequirePin)
        {
            parts.Add("-pin");
        }

        if (!string.IsNullOrWhiteSpace(options.Resolution))
        {
            parts.Add("-s");
            parts.Add(options.Resolution.Trim());
        }

        if (!string.IsNullOrWhiteSpace(options.AudioLatency))
        {
            parts.Add("-al");
            parts.Add(options.AudioLatency.Trim());
        }

        if (!string.IsNullOrWhiteSpace(options.ExtraArguments))
        {
            foreach (string extra in Tokenize(options.ExtraArguments))
            {
                parts.Add(FormatToken(extra));
            }
        }

        return string.Join(' ', parts);
    }

    /// <summary>
    /// Validates user-entered options before writing to disk.
    /// </summary>
    /// <param name="options">Options to validate.</param>
    /// <returns>Validation error message, or <see langword="null"/> when valid.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is null.</exception>
    public static string? Validate(UxPlayOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.DeviceName))
        {
            return "Receiver name cannot be empty.";
        }

        if (options.DeviceName.Any(ch => ch is '\r' or '\n'))
        {
            return "Receiver name must be a single line.";
        }

        if (!string.IsNullOrWhiteSpace(options.Resolution) &&
            !ResolutionPattern().IsMatch(options.Resolution.Trim()))
        {
            return "Resolution must use WIDTHxHEIGHT or WIDTHxHEIGHT@FPS (e.g., 1920x1080@60).";
        }

        if (!string.IsNullOrWhiteSpace(options.AudioLatency))
        {
            if (!double.TryParse(
                    options.AudioLatency.Trim(),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double seconds) ||
                seconds < 0.0 ||
                seconds > 5.0)
            {
                return "Audio latency must be a number between 0 and 5 seconds (e.g., 0.25).";
            }
        }

        return null;
    }

    /// <summary>
    /// Quotes a single token if it contains whitespace or double quotes.
    /// </summary>
    /// <param name="token">Raw token value.</param>
    /// <returns>Properly escaped token for <c>QProcess::splitCommand</c>.</returns>
    public static string FormatToken(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return "\"\"";
        }

        bool needsQuotes = token.Any(ch => char.IsWhiteSpace(ch) || ch == '"');
        if (!needsQuotes)
        {
            return token;
        }

        return $"\"{token.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
