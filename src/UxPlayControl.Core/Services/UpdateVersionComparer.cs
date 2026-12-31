using System.Globalization;

namespace UxPlayControl.Core.Services;

/// <summary>
/// Parses and compares GitHub release tags (such as <c>v3.0.0</c>, <c>v2.0.0.1736</c>, or <c>v3.1.0-beta.1</c>)
/// against the running application version.
/// </summary>
public static class UpdateVersionComparer
{
    /// <summary>
    /// Attempts to parse a semantic or 4-part version tag into a normalized <see cref="Version"/>.
    /// </summary>
    /// <param name="rawTag">Raw version string or Git tag (e.g., <c>"v3.1.0"</c>).</param>
    /// <param name="version">Normalized 4-part <see cref="Version"/> when successful.</param>
    /// <param name="isPrerelease"><see langword="true"/> when the tag carries a pre-release suffix (<c>-alpha</c>, <c>-rc.1</c>).</param>
    /// <returns><see langword="true"/> when parsed; otherwise <see langword="false"/>.</returns>
    public static bool TryParseTag(string? rawTag, out Version version, out bool isPrerelease)
    {
        version = new Version(0, 0, 0, 0);
        isPrerelease = false;

        if (string.IsNullOrWhiteSpace(rawTag))
        {
            return false;
        }

        string cleaned = rawTag.Trim();
        if (cleaned.StartsWith('v') || cleaned.StartsWith('V'))
        {
            cleaned = cleaned[1..];
        }

        int plusIdx = cleaned.IndexOf('+');
        if (plusIdx >= 0)
        {
            cleaned = cleaned[..plusIdx];
        }

        int dashIdx = cleaned.IndexOf('-');
        if (dashIdx >= 0)
        {
            string suffix = cleaned[(dashIdx + 1)..];
            // Distinguish real pre-release suffixes (-beta.1, -rc1) from empty dashes
            isPrerelease = !string.IsNullOrWhiteSpace(suffix);
            cleaned = cleaned[..dashIdx];
        }

        string[] parts = cleaned.Split('.');
        if (parts.Length is < 2 or > 4)
        {
            return false;
        }

        int[] nums = new int[4];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) || parsed < 0)
            {
                return false;
            }

            nums[i] = parsed;
        }

        version = new Version(nums[0], nums[1], nums[2], nums[3]);
        return true;
    }

    /// <summary>
    /// Determines whether <paramref name="candidateTag"/> is strictly newer than <paramref name="currentVersion"/>.
    /// </summary>
    /// <param name="currentVersion">Running application version string (e.g., <c>"3.0.0"</c>).</param>
    /// <param name="candidateTag">GitHub release tag to compare (e.g., <c>"v3.1.0"</c>).</param>
    /// <param name="ignorePrereleases">When <see langword="true"/>, pre-release tags never trigger an update prompt.</param>
    /// <returns><see langword="true"/> when <paramref name="candidateTag"/> represents a newer release.</returns>
    public static bool IsNewerRelease(
        string currentVersion,
        string? candidateTag,
        bool ignorePrereleases = true)
    {
        if (!TryParseTag(currentVersion, out Version current, out _))
        {
            return false;
        }

        if (!TryParseTag(candidateTag, out Version candidate, out bool candidateIsPre))
        {
            return false;
        }

        if (candidateIsPre && ignorePrereleases)
        {
            return false;
        }

        if (candidate > current)
        {
            // When candidate has equal major.minor.patch as a pre-release of the next version, already filtered above
            return true;
        }

        return false;
    }
}
