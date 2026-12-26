using Microsoft.VisualStudio.TestTools.UnitTesting;
using UxPlayControl.Core.Services;

namespace UxPlayControl.Tests;

[TestClass]
public sealed class ArgumentsPathResolverTests
{
    [TestMethod]
    public void ResolveActivePath_MachineFileMissing_ReturnsUserPath()
    {
        // Arrange
        ArgumentsPathResolver resolver = new(
            @"C:\Users\demo\AppData\Roaming",
            @"C:\ProgramData",
            _ => false);

        // Act
        (string path, bool isMachine) = resolver.ResolveActivePath();

        // Assert
        Assert.IsFalse(isMachine);
        Assert.AreEqual(@"C:\Users\demo\AppData\Roaming\leapbtw\uxplay-windows\arguments.txt", path);
    }

    [TestMethod]
    public void ResolveActivePath_MachineFileExists_PrefersMachinePath()
    {
        // Arrange
        string expectedMachine = Path.Combine(@"C:\ProgramData", "uxplay-windows", "arguments.txt");
        ArgumentsPathResolver resolver = new(
            @"C:\Users\demo\AppData\Roaming",
            @"C:\ProgramData",
            p => string.Equals(p, expectedMachine, StringComparison.OrdinalIgnoreCase));

        // Act
        (string path, bool isMachine) = resolver.ResolveActivePath();

        // Assert
        Assert.IsTrue(isMachine);
        Assert.AreEqual(expectedMachine, path);
    }
}
