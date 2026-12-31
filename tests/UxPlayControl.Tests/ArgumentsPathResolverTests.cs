using UxPlayControl.Core.Services;
using Xunit;

namespace UxPlayControl.Tests;

public sealed class ArgumentsPathResolverTests
{
    [Fact]
    public void ResolveActivePath_MachineFileMissing_ReturnsUserPath()
    {
        ArgumentsPathResolver resolver = new(
            @"C:\Users\demo\AppData\Roaming",
            @"C:\ProgramData",
            _ => false);

        (string path, bool isMachine) = resolver.ResolveActivePath();

        Assert.False(isMachine);
        Assert.Equal(@"C:\Users\demo\AppData\Roaming\leapbtw\uxplay-windows\arguments.txt", path);
    }

    [Fact]
    public void ResolveActivePath_MachineFileExists_PrefersMachinePath()
    {
        string expectedMachine = Path.Combine(@"C:\ProgramData", "uxplay-windows", "arguments.txt");
        ArgumentsPathResolver resolver = new(
            @"C:\Users\demo\AppData\Roaming",
            @"C:\ProgramData",
            p => string.Equals(p, expectedMachine, StringComparison.OrdinalIgnoreCase));

        (string path, bool isMachine) = resolver.ResolveActivePath();

        Assert.True(isMachine);
        Assert.Equal(expectedMachine, path);
    }

    [Fact]
    public void Constructor_InvalidDirectories_ThrowsArgumentException()
    {
        Assert.ThrowsAny<ArgumentException>(() => new ArgumentsPathResolver("", @"C:\ProgramData", _ => false));
        Assert.ThrowsAny<ArgumentException>(() => new ArgumentsPathResolver(@"C:\AppData", "   ", _ => false));
        Assert.Throws<ArgumentNullException>(() => new ArgumentsPathResolver(@"C:\AppData", @"C:\ProgramData", null!));
    }
}
