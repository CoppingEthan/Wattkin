using Microsoft.Win32;
using System.Management;
using System.Runtime.InteropServices;
using Wattkin.Monitoring;

namespace Wattkin.Hardware;

/// <summary>Read the four verified MSI WMI1 tachometer instances on the GT62VR 6RE.</summary>
internal sealed class LegacyGt62vrSensors(Func<int, byte?> read) : IEcSensorSource
{
    private const string PathPrefix = $$"""root\WMI:{{WmiSchema.LegacyApClass}}.InstanceName="ACPI\\PNP0C14\\0_""";

    internal static bool Matches(string? manufacturer, string? model, string? board, string? bios) =>
        manufacturer?.Contains("Micro-Star", StringComparison.OrdinalIgnoreCase) == true
        && string.Equals(model?.Trim(), "GT62VR 6RE", StringComparison.OrdinalIgnoreCase)
        && string.Equals(board, "MS-16L2", StringComparison.OrdinalIgnoreCase)
        && string.Equals(bios, "E16L2IMS.117", StringComparison.OrdinalIgnoreCase);

    internal static bool IsSupportedModel()
    {
        using var bios = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS");
        return Matches(bios?.GetValue("SystemManufacturer") as string, bios?.GetValue("SystemProductName") as string,
            bios?.GetValue("BaseBoardProduct") as string, bios?.GetValue("BIOSVersion") as string);
    }

    internal static LegacyGt62vrSensors Open() => new(ReadInstance);

    private static byte? ReadInstance(int index)
    {
        // The other instances in this WMI block have no role in fan monitoring.
        if (index is < 2 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        try
        {
            using var instance = new ManagementObject(PathPrefix + index + '"');
            instance.Get();
            return instance["ApByte"] is byte data ? data : null;
        }
        catch (Exception error) when (error is ManagementException or COMException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private int? ReadRpm(int highIndex, int lowIndex)
    {
        var high = read(highIndex);
        var low = read(lowIndex);
        if (high is not { } hi || low is not { } lo || read(highIndex) != high)
        {
            return null;
        }

        var period = (hi << 8) | lo;
        var rpm = period > 0 ? 478_000 / period : 0;
        return rpm is >= 200 and <= 8000 ? rpm : null;
    }

    public EcSensors? ReadSensors()
    {
        var cpu = ReadRpm(3, 2);
        var gpu = ReadRpm(5, 4);
        return cpu is null && gpu is null ? null : new EcSensors(null, null, cpu, gpu);
    }
}
