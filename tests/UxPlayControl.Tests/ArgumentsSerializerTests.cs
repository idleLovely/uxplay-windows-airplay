using UxPlayControl.Core.Models;
using UxPlayControl.Core.Services;
using Xunit;

namespace UxPlayControl.Tests;

public sealed class ArgumentsSerializerTests
{
    [Fact]
    public void Parse_EmptyOrNull_ReturnsDefaults()
    {
        UxPlayOptions fromNull = ArgumentsSerializer.Parse(null);
        UxPlayOptions fromEmpty = ArgumentsSerializer.Parse("   ");

        Assert.Equal("uxplay-windows", fromNull.DeviceName);
        Assert.True(fromNull.HideHostname);
        Assert.Equal(UxPlayOptions.Default, fromEmpty);
    }

    [Fact]
    public void Parse_QuotedDeviceNameWithHashInsideQuotes_DoesNotTreatHashAsComment()
    {
        const string raw = "-n \"Studio #2\" -nh -fs";

        UxPlayOptions parsed = ArgumentsSerializer.Parse(raw);

        Assert.Equal("Studio #2", parsed.DeviceName);
        Assert.True(parsed.HideHostname);
        Assert.True(parsed.Fullscreen);
        Assert.Equal(string.Empty, parsed.PreservedComments);
    }

    [Fact]
    public void Parse_AllV3DocumentedUxPlayFlags_ParsesAccurately()
    {
        const string raw =
            "-n \"Living Room PC\" -nh -fs -h265 -pin4821 -reg \"C:\\uxplay\\clients.reg\" " +
            "-s 3840x2160@60 -fps 60 -al 0.12 -r r -f i -vsync no -avdec -nohold -reset 0 -vs d3d12videosink";

        UxPlayOptions parsed = ArgumentsSerializer.Parse(raw);

        Assert.Equal("Living Room PC", parsed.DeviceName);
        Assert.True(parsed.HideHostname);
        Assert.True(parsed.Fullscreen);
        Assert.True(parsed.EnableHevc4K);
        Assert.True(parsed.RequirePin);
        Assert.Equal("4821", parsed.FixedPin);
        Assert.True(parsed.KeepClientRegister);
        Assert.Equal(@"C:\uxplay\clients.reg", parsed.ClientRegisterPath);
        Assert.Equal("3840x2160@60", parsed.Resolution);
        Assert.Equal("60", parsed.MaxFps);
        Assert.Equal("0.12", parsed.AudioLatency);
        Assert.Equal("R", parsed.Rotation);
        Assert.Equal("I", parsed.Flip);
        Assert.Equal("no", parsed.Vsync);
        Assert.True(parsed.ForceSoftwareDecode);
        Assert.True(parsed.NoHold);
        Assert.Equal("0", parsed.ResetTimeout);
        Assert.Equal("d3d12videosink", parsed.VideoSink);
        Assert.Equal(string.Empty, parsed.ExtraArguments);
    }

    [Theory]
    [InlineData("-n PC -vsync -fs", "auto")]
    [InlineData("-n PC -vsync no -fs", "no")]
    [InlineData("-n PC -vsync 22.5 -fs", "22.5")]
    [InlineData("-n PC -vsync -15 -fs", "-15")]
    public void Parse_VsyncVariants_DistinguishesAutoOffAndNumericOffset(string raw, string expectedVsync)
    {
        UxPlayOptions parsed = ArgumentsSerializer.Parse(raw);

        Assert.Equal(expectedVsync, parsed.Vsync);
        Assert.True(parsed.Fullscreen);
    }

    [Fact]
    public void Parse_MultilineWithCommentsAndUnknownCustomFlags_PreservesEveryCommentAndFlag()
    {
        const string raw = """
            # Main AirPlay configuration
            -n MyDesktop -nh
            -h265 -s 2560x1440@60 # High-DPI monitor
            # Extra GStreamer & network flags
            -srgb -nc -p 7000
            -hls 3
            """;

        UxPlayOptions parsed = ArgumentsSerializer.Parse(raw);

        Assert.Equal("MyDesktop", parsed.DeviceName);
        Assert.True(parsed.HideHostname);
        Assert.True(parsed.EnableHevc4K);
        Assert.Equal("2560x1440@60", parsed.Resolution);
        Assert.Equal("-srgb -nc -p 7000 -hls 3", parsed.ExtraArguments);
        Assert.Equal(
            "# Main AirPlay configuration\n# High-DPI monitor\n# Extra GStreamer & network flags",
            parsed.PreservedComments);
    }

    [Fact]
    public void Serialize_ThenParse_FullOptionsWithCommentsAndCustomArgs_RoundTripsLosslessly()
    {
        UxPlayOptions original = new()
        {
            DeviceName = "Desk Setup",
            HideHostname = true,
            Fullscreen = true,
            EnableHevc4K = true,
            RequirePin = true,
            FixedPin = "1357",
            KeepClientRegister = true,
            Resolution = "1920x1080@60",
            MaxFps = "60",
            AudioLatency = "0.15",
            Rotation = "L",
            Flip = "H",
            Vsync = "18.5",
            ForceSoftwareDecode = true,
            NoHold = true,
            ResetTimeout = "30",
            VideoSink = "d3d11videosink",
            ExtraArguments = "-srgb -nc -p 7000",
            PreservedComments = "# Managed header\n# Keep srgb active",
        };

        string serialized = ArgumentsSerializer.Serialize(original);
        UxPlayOptions roundTripped = ArgumentsSerializer.Parse(serialized);

        Assert.Equal(original, roundTripped);
        Assert.StartsWith("# Managed header\n# Keep srgb active\n-n \"Desk Setup\"", serialized, StringComparison.Ordinal);
    }

    [Fact]
    public void Serialize_WithoutComments_ProducesSingleLineCommand()
    {
        UxPlayOptions options = new()
        {
            DeviceName = "GameRig",
            HideHostname = true,
            Fullscreen = true,
            Resolution = "1920x1080@60",
            AudioLatency = "0.1",
        };

        string serialized = ArgumentsSerializer.Serialize(options);

        Assert.Equal("-n GameRig -nh -fs -s 1920x1080@60 -al 0.1", serialized);
    }

    [Fact]
    public void Validate_ValidV3Options_ReturnsNull()
    {
        UxPlayOptions valid = new()
        {
            DeviceName = "OfficeReceiver",
            HideHostname = true,
            RequirePin = true,
            FixedPin = "9042",
            Resolution = "3840x2160@60",
            MaxFps = "60",
            AudioLatency = "0.2",
            Rotation = "R",
            Flip = "I",
            Vsync = "no",
            ResetTimeout = "0",
            VideoSink = "d3d11videosink",
        };

        Assert.Null(ArgumentsSerializer.Validate(valid, "en"));
        Assert.Null(ArgumentsSerializer.Validate(valid, "ar"));
    }

    [Fact]
    public void Validate_EmptyOrMultilineDeviceName_ReturnsLocalizedError()
    {
        UxPlayOptions empty = UxPlayOptions.Default with { DeviceName = "  " };
        UxPlayOptions multiline = UxPlayOptions.Default with { DeviceName = "Line1\nLine2" };

        string? enError = ArgumentsSerializer.Validate(empty, "en");
        string? arError = ArgumentsSerializer.Validate(empty, "ar");
        string? multiError = ArgumentsSerializer.Validate(multiline, "en");

        Assert.NotNull(enError);
        Assert.Contains("empty", enError, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(arError);
        Assert.Contains("اسم المستقبل", arError, StringComparison.Ordinal);
        Assert.NotNull(multiError);
    }

    [Theory]
    [InlineData("4K-HDR", false)]
    [InlineData("1920x1080", true)]
    [InlineData("1920x1080@60", true)]
    [InlineData("3840x2160@120", true)]
    [InlineData("80x60", false)]
    public void Validate_ResolutionFormats_ValidatesCorrectly(string resolution, bool expectedValid)
    {
        UxPlayOptions opts = UxPlayOptions.Default with { Resolution = resolution };
        Assert.Equal(expectedValid, ArgumentsSerializer.Validate(opts) is null);
    }

    [Theory]
    [InlineData("-0.1", false)]
    [InlineData("5.01", false)]
    [InlineData("abc", false)]
    [InlineData("0", true)]
    [InlineData("0.25", true)]
    [InlineData("5", true)]
    public void Validate_AudioLatencyBoundaries_ValidatesCorrectly(string latency, bool expectedValid)
    {
        UxPlayOptions opts = UxPlayOptions.Default with { AudioLatency = latency };
        Assert.Equal(expectedValid, ArgumentsSerializer.Validate(opts) is null);
    }

    [Theory]
    [InlineData("0", false)]
    [InlineData("241", false)]
    [InlineData("sixty", false)]
    [InlineData("30", true)]
    [InlineData("60", true)]
    [InlineData("240", true)]
    public void Validate_MaxFpsBoundaries_ValidatesCorrectly(string fps, bool expectedValid)
    {
        UxPlayOptions opts = UxPlayOptions.Default with { MaxFps = fps };
        Assert.Equal(expectedValid, ArgumentsSerializer.Validate(opts) is null);
    }

    [Fact]
    public void Validate_RotationAndFlip_EnforcesAuthenticUxPlayFlags()
    {
        // In UxPlay, -r only takes R or L; 180-degree inversion is -f I (not -r I)
        Assert.NotNull(ArgumentsSerializer.Validate(UxPlayOptions.Default with { Rotation = "I" }));
        Assert.Null(ArgumentsSerializer.Validate(UxPlayOptions.Default with { Rotation = "R" }));
        Assert.Null(ArgumentsSerializer.Validate(UxPlayOptions.Default with { Rotation = "L" }));
        Assert.Null(ArgumentsSerializer.Validate(UxPlayOptions.Default with { Flip = "I" }));
        Assert.Null(ArgumentsSerializer.Validate(UxPlayOptions.Default with { Flip = "H" }));
        Assert.Null(ArgumentsSerializer.Validate(UxPlayOptions.Default with { Flip = "V" }));
        Assert.NotNull(ArgumentsSerializer.Validate(UxPlayOptions.Default with { Flip = "X" }));
    }

    [Fact]
    public void Validate_InvalidFixedPinVsyncAndReset_ReturnsErrors()
    {
        Assert.NotNull(ArgumentsSerializer.Validate(UxPlayOptions.Default with { FixedPin = "12" }));
        Assert.NotNull(ArgumentsSerializer.Validate(UxPlayOptions.Default with { FixedPin = "abcd" }));
        Assert.NotNull(ArgumentsSerializer.Validate(UxPlayOptions.Default with { Vsync = "invalid" }));
        Assert.NotNull(ArgumentsSerializer.Validate(UxPlayOptions.Default with { Vsync = "99999" }));
        Assert.NotNull(ArgumentsSerializer.Validate(UxPlayOptions.Default with { ResetTimeout = "-5" }));
    }

    [Fact]
    public void Serialize_NullOptions_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ArgumentsSerializer.Serialize(null!));
    }
}
