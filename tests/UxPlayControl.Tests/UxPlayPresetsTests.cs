using UxPlayControl.Core.Models;
using UxPlayControl.Core.Services;
using Xunit;

namespace UxPlayControl.Tests;

public sealed class UxPlayPresetsTests
{
    [Fact]
    public void All_ContainsFiveCanonicalPresets()
    {
        Assert.Equal(5, UxPlayPresets.All.Count);
        Assert.NotNull(UxPlayPresets.GetById(PresetIds.Balanced1080p));
        Assert.NotNull(UxPlayPresets.GetById(PresetIds.Cinema4K));
        Assert.NotNull(UxPlayPresets.GetById(PresetIds.LowLatencyGaming));
        Assert.NotNull(UxPlayPresets.GetById(PresetIds.AudioOnlyAlac));
        Assert.NotNull(UxPlayPresets.GetById(PresetIds.SecurePresentation));
    }

    [Fact]
    public void Apply_Balanced1080p_PreservesReceiverIdentityCommentsAndExtras()
    {
        UxPlayOptions existing = new()
        {
            DeviceName = "Saud-PC",
            HideHostname = false,
            EnableHevc4K = true,
            Fullscreen = true,
            ExtraArguments = "-srgb",
            PreservedComments = "# Custom note",
        };

        UxPlayOptions applied = UxPlayPresets.Apply(PresetIds.Balanced1080p, existing);

        Assert.Equal("Saud-PC", applied.DeviceName);
        Assert.False(applied.HideHostname);
        Assert.Equal("1920x1080@60", applied.Resolution);
        Assert.False(applied.EnableHevc4K);
        Assert.False(applied.Fullscreen);
        Assert.Equal("-srgb", applied.ExtraArguments);
        Assert.Equal("# Custom note", applied.PreservedComments);
    }

    [Fact]
    public void Apply_Cinema4K_Configures2160p60AndHevc()
    {
        UxPlayOptions applied = UxPlayPresets.Apply(PresetIds.Cinema4K, UxPlayOptions.Default);

        Assert.Equal("3840x2160@60", applied.Resolution);
        Assert.True(applied.EnableHevc4K);
        Assert.Null(ArgumentsSerializer.Validate(applied));
    }

    [Fact]
    public void Apply_LowLatencyGaming_Configures1080p60LowLatencyAndFullscreen()
    {
        UxPlayOptions applied = UxPlayPresets.Apply(PresetIds.LowLatencyGaming, UxPlayOptions.Default);

        Assert.Equal("1920x1080@60", applied.Resolution);
        Assert.Equal("0.1", applied.AudioLatency);
        Assert.True(applied.Fullscreen);
        Assert.Contains("-al 0.1", ArgumentsSerializer.Serialize(applied), StringComparison.Ordinal);
        Assert.Contains("-fs", ArgumentsSerializer.Serialize(applied), StringComparison.Ordinal);
    }

    [Fact]
    public void Apply_AudioOnlyAlac_UsesDocumentedUxPlayHeadlessAudioFlags()
    {
        UxPlayOptions applied = UxPlayPresets.Apply(PresetIds.AudioOnlyAlac, UxPlayOptions.Default);
        string serialized = ArgumentsSerializer.Serialize(applied);

        Assert.Equal("0", applied.VideoSink);
        Assert.True(applied.NoHold);
        Assert.Equal("0.1", applied.AudioLatency);
        Assert.Null(ArgumentsSerializer.Validate(applied));
        Assert.Contains("-vs 0", serialized, StringComparison.Ordinal);
        Assert.Contains("-nohold", serialized, StringComparison.Ordinal);
        Assert.Contains("-al 0.1", serialized, StringComparison.Ordinal);
    }

    [Fact]
    public void Apply_SecurePresentation_EnablesPinAndFullscreen()
    {
        UxPlayOptions applied = UxPlayPresets.Apply(PresetIds.SecurePresentation, UxPlayOptions.Default);

        Assert.True(applied.RequirePin);
        Assert.True(applied.Fullscreen);
        Assert.Equal(PresetIds.SecurePresentation, UxPlayPresets.DetectMatchingPresetId(applied));
    }

    [Fact]
    public void DetectMatchingPresetId_ReturnsNullWhenOptionsDivergeFromPresets()
    {
        UxPlayOptions custom = UxPlayPresets.Apply(PresetIds.Cinema4K, UxPlayOptions.Default) with
        {
            Rotation = "R",
        };

        Assert.Null(UxPlayPresets.DetectMatchingPresetId(custom));
    }
}
