// APP VERSION: this installation's version, as the build wrote it into the assembly (Directory.Build.props).
// The same on every platform, so no platform code is needed to read it.

using System.Reflection;

namespace Berea.App.Services;

/// <summary>
/// This installation's version.
/// </summary>
public sealed class AppVersion
{
    /// <summary>
    /// Read the version from the assembly.
    /// </summary>
    public AppVersion()
    {
        Assembly assembly = typeof(AppVersion).Assembly;
        string? code = Read(assembly, "BereaVersionCode");
        VersionCode = long.TryParse(code, out long parsed) ? parsed : 0;
        Display = Read(assembly, "BereaDisplayVersion") ?? "0";
    }

    /// <summary>Gets the version number updates are compared against; higher is newer.</summary>
    public long VersionCode { get; }

    /// <summary>Gets the version as people read it, for example "0.1.0-proef.12".</summary>
    public string Display { get; }

    /// <summary>
    /// Read one metadata value the build wrote into the assembly.
    /// </summary>
    /// <param name="assembly">The assembly to read.</param>
    /// <param name="key">The metadata's name.</param>
    /// <returns>The value, or null if the build did not write it.</returns>
    private static string? Read(Assembly assembly, string key)
    {
        return assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == key)?.Value;
    }
}
