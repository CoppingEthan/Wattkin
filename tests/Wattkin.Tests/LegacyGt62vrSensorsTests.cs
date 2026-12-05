using Wattkin.Hardware;
using Xunit;

namespace Wattkin.Tests;

public sealed class LegacyGt62vrSensorsTests
{
    [Fact]
    public void MatchesOnlyTheVerifiedModelAndBios()
    {
        Assert.True(LegacyGt62vrSensors.Matches("Micro-Star International Co., Ltd.", "GT62VR 6RE ", "MS-16L2", "E16L2IMS.117"));
        Assert.False(LegacyGt62vrSensors.Matches("Micro-Star International Co., Ltd.", "GT62VR 7RE", "MS-16L2", "E16L2IMS.117"));
        Assert.False(LegacyGt62vrSensors.Matches("Micro-Star International Co., Ltd.", "GT62VR 6RE", "MS-16L2", "E16L2IMS.120"));
    }

    [Fact]
    public void ReadsOnlyTheTwoDocumentedTachometers()
    {
        var requests = new List<int>();
        var source = new LegacyGt62vrSensors(index =>
        {
            requests.Add(index);
            return index switch { 2 => 200, 3 => 0, 4 => 250, 5 => 0, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
        });

        var snapshot = Assert.IsType<Wattkin.Monitoring.EcSensors>(source.ReadSensors());
        Assert.Equal(2390, snapshot.Fan1Rpm);
        Assert.Equal(1912, snapshot.Fan2Rpm);
        Assert.Equal(new[] { 3, 2, 3, 5, 4, 5 }, requests);
    }

    [Fact]
    public void DropsMissingAndInconsistentPeriods()
    {
        Queue<byte?> bytes = new(new byte?[] { 1, 200, 0, 0, null, 0 });
        Assert.Null(new LegacyGt62vrSensors(_ => bytes.Dequeue()).ReadSensors());
    }
}
