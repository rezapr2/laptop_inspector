using System.Runtime.Versioning;
using System.Security.Principal;

namespace LaptopInspector.Core.DependencyInjection;

/// <summary>Detects whether the current process is running with administrator rights.</summary>
[SupportedOSPlatform("windows")]
internal static class ElevationHelper
{
    public static bool IsProcessElevated()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }
}
