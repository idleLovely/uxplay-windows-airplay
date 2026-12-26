using Microsoft.VisualStudio.TestTools.UnitTesting;
using UxPlayControl.Core.Models;
using UxPlayControl.Core.Services;

namespace UxPlayControl.Tests;

[TestClass]
public sealed class ArgumentsSerializerTests
{
    [TestMethod]
    public void Parse_EmptyOrNull_ReturnsDefaults()
    {
        // Act
        UxPlayOptions fromNull = ArgumentsSerializer.Parse(null);
        UxPlayOptions fromEmpty = ArgumentsSerializer.Parse("   ");

        // Assert
        Assert.AreEqual("uxplay-windows", fromNull.DeviceName);
        Assert.IsTrue(fromNull.HideHostname);
        Assert.AreEqual(UxPlayOptions.Default, fromEmpty);
    }

    [TestMethod]
    public void Parse_QuotedDeviceNameAndFlags_ParsesCorrectly()
    {
        // Arrange
        const string raw = "-n \"Living Room PC\" -nh -fs -h265 -pin -s 3840x2160@60 -al 0.15 -vs d3d11videosink";

        // Act
        UxPlayOptions parsed = ArgumentsSerializer.Parse(raw);

        // Assert
        Assert.AreEqual("Living Room PC", parsed.DeviceName);
        Assert.IsTrue(parsed.HideHostname);
        Assert.IsTrue(parsed.Fullscreen);
        Assert.IsTrue(parsed.EnableHevc4K);
        Assert.IsTrue(parsed.RequirePin);
        Assert.AreEqual("3840x2160@60", parsed.Resolution);
        Assert.AreEqual("0.15", parsed.AudioLatency);
        Assert.AreEqual("-vs d3d11videosink", parsed.ExtraArguments);
    }

    [TestMethod]
    public void Parse_MultilineArgumentsFile_ParsesTokens()
    {
        // Arrange
        const string raw = "-n MyDesktop\r\n-nh\r\n-h265\r\n-s 2560x1440@60";

        // Act
        UxPlayOptions parsed = ArgumentsSerializer.Parse(raw);

        // Assert
        Assert.AreEqual("MyDesktop", parsed.DeviceName);
        Assert.IsTrue(parsed.HideHostname);
        Assert.IsTrue(parsed.EnableHevc4K);
        Assert.AreEqual("2560x1440@60", parsed.Resolution);
    }

    [TestMethod]
    public void Serialize_ThenParse_RoundTripsLosslessly()
    {
        // Arrange
        UxPlayOptions original = new()
        {
            DeviceName = "Desk Setup",
            HideHostname = true,
            Fullscreen = true,
            EnableHevc4K = true,
            RequirePin = false,
            Resolution = "1920x1080@60",
            AudioLatency = "0.25",
            ExtraArguments = "-reset 5",
        };

        // Act
        string serialized = ArgumentsSerializer.Serialize(original);
        UxPlayOptions roundTripped = ArgumentsSerializer.Parse(serialized);

        // Assert
        Assert.AreEqual("-n \"Desk Setup\" -nh -fs -h265 -s 1920x1080@60 -al 0.25 -reset 5", serialized);
        Assert.AreEqual(original, roundTripped);
    }

    [TestMethod]
    public void Validate_InvalidResolution_ReturnsError()
    {
        // Arrange
        UxPlayOptions invalid = UxPlayOptions.Default with { Resolution = "4K-HDR" };

        // Act
        string? error = ArgumentsSerializer.Validate(invalid);

        // Assert
        Assert.IsNotNull(error);
        StringAssert.Contains(error, "Resolution");
    }

    [TestMethod]
    public void Validate_InvalidLatency_ReturnsError()
    {
        // Arrange
        UxPlayOptions negative = UxPlayOptions.Default with { AudioLatency = "-0.5" };
        UxPlayOptions tooHigh = UxPlayOptions.Default with { AudioLatency = "12" };

        // Act & Assert
        Assert.IsNotNull(ArgumentsSerializer.Validate(negative));
        Assert.IsNotNull(ArgumentsSerializer.Validate(tooHigh));
    }

    [TestMethod]
    public void Validate_ValidOptions_ReturnsNull()
    {
        // Arrange
        UxPlayOptions valid = new()
        {
            DeviceName = "MyPC",
            HideHostname = true,
            Resolution = "1920x1080@60",
            AudioLatency = "0.25",
        };

        // Act
        string? error = ArgumentsSerializer.Validate(valid);

        // Assert
        Assert.IsNull(error);
    }

    [TestMethod]
    public void Serialize_NullOptions_ThrowsArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ArgumentsSerializer.Serialize(null!));
    }
}
