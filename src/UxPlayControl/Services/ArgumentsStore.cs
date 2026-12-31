using System.IO;
using System.Text;
using UxPlayControl.Core.Abstractions;
using UxPlayControl.Core.Models;
using UxPlayControl.Core.Services;

namespace UxPlayControl.Services;

/// <summary>
/// Reads and writes UxPlay's <c>arguments.txt</c> file safely.
/// </summary>
public sealed class ArgumentsStore(ArgumentsPathResolver pathResolver) : IArgumentsStore
{
    private readonly ArgumentsPathResolver _pathResolver =
        pathResolver ?? throw new ArgumentNullException(nameof(pathResolver));

    /// <inheritdoc />
    public (string Path, bool IsMachineScoped) GetActivePath() => _pathResolver.ResolveActivePath();

    /// <inheritdoc />
    public async Task<UxPlayOptions> LoadAsync(CancellationToken cancellationToken = default)
    {
        (string path, _) = _pathResolver.ResolveActivePath();
        if (!File.Exists(path))
        {
            return UxPlayOptions.Default;
        }

        string raw = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken)
            .ConfigureAwait(false);
        return ArgumentsSerializer.Parse(raw);
    }

    /// <inheritdoc />
    public async Task<string> SaveAsync(UxPlayOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        string? validationError = ArgumentsSerializer.Validate(options);
        if (validationError is not null)
        {
            throw new InvalidOperationException(validationError);
        }

        (string path, _) = _pathResolver.ResolveActivePath();
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string serialized = ArgumentsSerializer.Serialize(options);
        await File.WriteAllTextAsync(path, serialized + Environment.NewLine, new UTF8Encoding(false), cancellationToken)
            .ConfigureAwait(false);
        return path;
    }
}
