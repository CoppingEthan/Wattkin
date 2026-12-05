using Wattkin.Hardware;
using Xunit;

namespace Wattkin.Tests;

public sealed class SteelSeriesZoneLightingTests
{
    [Fact]
    public void MatchesTheWindowsHidCollectionOnTheGt62vr()
    {
        var device = new MysticLightInfo("hid#vid_1770&pid_ff00", "MSI EPF USB", 0xFFA0, 257);
        Assert.True(device.Usable);
        Assert.False((device with { UsagePage = 0x01 }).Usable);
        Assert.False((device with { FeatureReportLength = 64 }).Usable);
    }

    [Fact]
    public void SendsThreeRgbZonesThenCommitsSteadyMode()
    {
        var reports = MysticLight.PacketSteelSeriesZones(3, new LightColor(0x06, 0x80, 0xFF));
        Assert.Equal(4, reports.Length);
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(257, reports[i].Length);
            Assert.Equal(new byte[] { 1, 2, 0x40, (byte)(i + 1), 0x06, 0x80, 0xFF, 0xEC }, reports[i][..8]);
            Assert.All(reports[i][8..], value => Assert.Equal(0, value));
        }
        Assert.Equal(new byte[] { 1, 2, 0x41, 1, 0, 0, 0, 0xEC }, reports[3][..8]);
    }

    [Fact]
    public void OffSendsBlackToEveryZone()
    {
        var reports = MysticLight.PacketSteelSeriesZones(0, LightColor.White);
        Assert.All(reports[..3], report => Assert.Equal(new byte[] { 0, 0, 0 }, report[4..7]));
    }
}
