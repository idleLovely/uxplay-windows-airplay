using System.Globalization;
using System.Text;
using UxPlayControl.Core.Models;

namespace UxPlayControl.Core.Services;

/// <summary>
/// Parses and serializes UxPlay <c>arguments.txt</c> content using
/// <c>QProcess::splitCommand</c>-compatible tokenization while preserving custom flags and comments.
/// </summary>
public static class ArgumentsSerializer
{
    /// <summary>
    /// Tokenizes a command-line string following Qt's <c>QProcess::splitCommand</c> quoting rules.
    /// </summary>
    /// <param name="content">Raw command text without comments.</param>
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
    /// preserving comment lines and all unrecognized flags across multi-line files.
    /// </summary>
    /// <param name="content">Raw contents of <c>arguments.txt</c>.</param>
    /// <returns>Parsed <see cref="UxPlayOptions"/> instance.</returns>
    public static UxPlayOptions Parse(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return UxPlayOptions.Default;
        }

        (string strippedContent, string preservedComments) = ExtractComments(content);
        IReadOnlyList<string> tokens = Tokenize(strippedContent);
        if (tokens.Count == 0)
        {
            return UxPlayOptions.Default with { PreservedComments = preservedComments };
        }

        string deviceName = "uxplay-windows";
        bool hideHostname = false;
        bool fullscreen = false;
        bool enableHevc = false;
        bool requirePin = false;
        string fixedPin = string.Empty;
        bool keepRegister = false;
        string registerPath = string.Empty;
        string resolution = string.Empty;
        string audioLatency = string.Empty;
        string maxFps = string.Empty;
        string rotation = string.Empty;
        string flip = string.Empty;
        string vsync = string.Empty;
        bool forceSoftwareDecode = false;
        bool noHold = false;
        string resetTimeout = string.Empty;
        string videoSink = string.Empty;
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
                    fixedPin = string.Empty;
                    break;
                case string pinToken when pinToken.StartsWith("-pin", StringComparison.Ordinal) &&
                                          pinToken.Length == 8 &&
                                          ArgumentsValidator.FourDigitPinPattern().IsMatch(pinToken.AsSpan(4)):
                    requirePin = true;
                    fixedPin = pinToken[4..];
                    break;
                case "-reg":
                    keepRegister = true;
                    if (i + 1 < tokens.Count && !tokens[i + 1].StartsWith('-'))
                    {
                        registerPath = tokens[++i];
                    }
                    break;
                case "-s" when i + 1 < tokens.Count:
                    resolution = tokens[++i];
                    break;
                case "-al" when i + 1 < tokens.Count:
                    audioLatency = tokens[++i];
                    break;
                case "-fps" when i + 1 < tokens.Count:
                    maxFps = tokens[++i];
                    break;
                case "-r" when i + 1 < tokens.Count:
                    rotation = tokens[++i].Trim().ToUpperInvariant();
                    break;
                case "-f" when i + 1 < tokens.Count:
                    flip = tokens[++i].Trim().ToUpperInvariant();
                    break;
                case "-vsync":
                    if (i + 1 < tokens.Count && IsVsyncArgument(tokens[i + 1]))
                    {
                        string next = tokens[++i].Trim();
                        vsync = string.Equals(next, "no", StringComparison.OrdinalIgnoreCase) ? "no" : next;
                    }
                    else
                    {
                        vsync = "auto";
                    }
                    break;
                case "-avdec":
                    forceSoftwareDecode = true;
                    break;
                case "-nohold":
                    noHold = true;
                    break;
                case "-reset" when i + 1 < tokens.Count:
                    resetTimeout = tokens[++i];
                    break;
                case "-vs" when i + 1 < tokens.Count:
                    videoSink = tokens[++i];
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
            FixedPin = fixedPin,
            KeepClientRegister = keepRegister,
            ClientRegisterPath = registerPath,
            Resolution = resolution,
            AudioLatency = audioLatency,
            MaxFps = maxFps,
            Rotation = rotation,
            Flip = flip,
            Vsync = vsync,
            ForceSoftwareDecode = forceSoftwareDecode,
            NoHold = noHold,
            ResetTimeout = resetTimeout,
            VideoSink = videoSink,
            ExtraArguments = string.Join(' ', extras),
            PreservedComments = preservedComments,
        };
    }

    /// <summary>
    /// Serializes <see cref="UxPlayOptions"/> into <c>arguments.txt</c> content,
    /// preserving any <see cref="UxPlayOptions.PreservedComments"/> lines.
    /// </summary>
    /// <param name="options">Options to serialize.</param>
    /// <returns>Formatted <c>arguments.txt</c> text.</returns>
    public static string Serialize(UxPlayOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        string commandLine = SerializeFlagsOnly(options);
        if (string.IsNullOrWhiteSpace(options.PreservedComments))
        {
            return commandLine;
        }

        List<string> commentLines = options.PreservedComments
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.StartsWith('#') ? line : $"# {line}")
            .ToList();

        return commentLines.Count == 0
            ? commandLine
            : string.Join('\n', commentLines) + "\n" + commandLine;
    }

    /// <summary>
    /// Serializes only the CLI flags portion of <paramref name="options"/> without comment lines.
    /// </summary>
    /// <param name="options">Options to serialize.</param>
    /// <returns>Single-line command flags compatible with <c>QProcess::splitCommand</c>.</returns>
    public static string SerializeFlagsOnly(UxPlayOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        List<string> parts = [];
        string name = string.IsNullOrWhiteSpace(options.DeviceName) ? "uxplay-windows" : options.DeviceName.Trim();
        parts.Add("-n");
        parts.Add(FormatToken(name));

        if (options.HideHostname) parts.Add("-nh");
        if (options.Fullscreen) parts.Add("-fs");
        if (options.EnableHevc4K) parts.Add("-h265");

        if (options.RequirePin || !string.IsNullOrWhiteSpace(options.FixedPin))
        {
            string pinSuffix = options.FixedPin.Trim();
            parts.Add(string.IsNullOrEmpty(pinSuffix) ? "-pin" : $"-pin{pinSuffix}");
        }

        if (options.KeepClientRegister)
        {
            parts.Add("-reg");
            if (!string.IsNullOrWhiteSpace(options.ClientRegisterPath))
            {
                parts.Add(FormatToken(options.ClientRegisterPath.Trim()));
            }
        }

        AddPair(parts, "-s", options.Resolution);
        AddPair(parts, "-fps", options.MaxFps);
        AddPair(parts, "-al", options.AudioLatency);
        AddPair(parts, "-r", options.Rotation.Trim().ToUpperInvariant());
        AddPair(parts, "-f", options.Flip.Trim().ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(options.Vsync))
        {
            string v = options.Vsync.Trim();
            parts.Add("-vsync");
            if (!string.Equals(v, "auto", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(v, "yes", StringComparison.OrdinalIgnoreCase))
            {
                parts.Add(string.Equals(v, "no", StringComparison.OrdinalIgnoreCase) ? "no" : v);
            }
        }

        if (options.ForceSoftwareDecode) parts.Add("-avdec");
        if (options.NoHold) parts.Add("-nohold");

        AddPair(parts, "-reset", options.ResetTimeout);
        if (!string.IsNullOrWhiteSpace(options.VideoSink))
        {
            parts.Add("-vs");
            parts.Add(FormatToken(options.VideoSink.Trim()));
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
    /// <param name="languageCode">Language code (<c>"en"</c> or <c>"ar"</c>) for error messages.</param>
    /// <returns>Validation error message, or <see langword="null"/> when valid.</returns>
    public static string? Validate(UxPlayOptions options, string languageCode = "en") =>
        ArgumentsValidator.Validate(options, languageCode);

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

        return token.Any(ch => char.IsWhiteSpace(ch) || ch == '"')
            ? $"\"{token.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : token;
    }

    private static void AddPair(List<string> parts, string flag, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parts.Add(flag);
            parts.Add(value.Trim());
        }
    }

    private static bool IsVsyncArgument(string candidate) =>
        string.Equals(candidate, "no", StringComparison.OrdinalIgnoreCase) ||
        double.TryParse(candidate, NumberStyles.Float, CultureInfo.InvariantCulture, out _);

    private static (string StrippedArgs, string PreservedComments) ExtractComments(string content)
    {
        StringBuilder argsBuilder = new();
        List<string> comments = [];

        foreach (string line in content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            bool inQuotes = false;
            int commentStart = -1;

            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') i++;
                    else inQuotes = !inQuotes;
                }
                else if (ch == '#' && !inQuotes && (i == 0 || char.IsWhiteSpace(line[i - 1])))
                {
                    commentStart = i;
                    break;
                }
            }

            if (commentStart >= 0)
            {
                string before = line[..commentStart];
                if (!string.IsNullOrWhiteSpace(before)) argsBuilder.AppendLine(before);
                comments.Add(line[commentStart..].Trim());
            }
            else
            {
                argsBuilder.AppendLine(line);
            }
        }

        return (argsBuilder.ToString(), string.Join('\n', comments));
    }
}
