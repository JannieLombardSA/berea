// PACK LIBRARY: installs the packs bundled with the app and opens every installed pack.

namespace Berea.Core.Packs;

/// <summary>
/// The packs installed on this device, kept in the app's own data folder.
/// </summary>
public sealed class PackLibrary : IDisposable
{
    /// <summary>
    /// The file name ending used by content packs.
    /// </summary>
    public const string PackExtension = ".berea";

    /// <summary>
    /// The opened packs; closed by <see cref="Dispose"/>.
    /// </summary>
    private readonly List<ContentPack> _packs = [];

    /// <summary>
    /// Create a library that keeps its packs in the given folder.
    /// </summary>
    /// <param name="folder">Full path of the folder; it is created if it does not exist.</param>
    public PackLibrary(string folder)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        Folder = folder;
        Directory.CreateDirectory(folder);
    }

    /// <summary>Gets the folder that holds the installed packs.</summary>
    public string Folder { get; }

    /// <summary>Gets the opened packs, after <see cref="OpenAll"/>.</summary>
    public IReadOnlyList<ContentPack> Packs => _packs;

    /// <summary>
    /// The default folder for installed packs on this device.
    /// </summary>
    /// <returns>
    /// A <c>Berea/packs</c> folder in the user's local application data: <c>~/.local/share</c> on Linux,
    /// <c>%LOCALAPPDATA%</c> on Windows and the app's private files folder on Android.
    /// </returns>
    public static string DefaultFolder()
    {
        string root = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
        return Path.Combine(root, "Berea", "packs");
    }

    /// <summary>
    /// Copy a bundled pack into the library, unless the same file name is already installed.
    /// </summary>
    /// <param name="fileName">The pack's file name, e.g. <c>heidelberg-0.1.0.berea</c>; the version is part of
    /// the name, so a newer bundled pack is installed beside the old one.</param>
    /// <param name="openBundled">Opens the bundled pack's bytes; called only when the pack must be copied.</param>
    /// <remarks>
    /// The pack is written to a temporary name first and renamed when complete, so an interrupted copy never
    /// leaves a half-written pack that looks installed.
    /// </remarks>
    public void InstallBundled(string fileName, Func<Stream> openBundled)
    {
        ArgumentException.ThrowIfNullOrEmpty(fileName);
        ArgumentNullException.ThrowIfNull(openBundled);

        string target = Path.Combine(Folder, fileName);
        if (File.Exists(target))
        {
            return;
        }

        string temporary = target + ".part";
        using (Stream source = openBundled())
        using (FileStream destination = File.Create(temporary))
        {
            source.CopyTo(destination);
        }

        File.Move(temporary, target, overwrite: true);
    }

    /// <summary>
    /// Open every pack in the library, newest version of each work only.
    /// </summary>
    /// <remarks>
    /// Pack file names are <c>id-version.berea</c>; sorting by name and keeping the last per id keeps the newest
    /// version while versions stay single-digit per part. A proper version comparison comes with downloadable
    /// packs in the alpha.
    /// </remarks>
    public void OpenAll()
    {
        CloseAll();
        // A pack's file is named <id>-<version>; the id may itself hold hyphens (luther-stellings), so the version
        // is what follows the last one. Versions are compared as numbers, so 1.10.0 is newer than 1.9.0.
        IEnumerable<string> newestPerWork = Directory.EnumerateFiles(Folder, "*" + PackExtension)
            .GroupBy(WorkOf, StringComparer.Ordinal)
            .Select(group => group.MaxBy(VersionOf)!);
        foreach (string path in newestPerWork)
        {
            _packs.Add(ContentPack.Open(path));
        }
    }

    /// <summary>
    /// Close every opened pack.
    /// </summary>
    public void Dispose()
    {
        CloseAll();
    }

    /// <summary>
    /// The work a pack file belongs to: its name up to the last hyphen.
    /// </summary>
    /// <param name="path">The pack file.</param>
    /// <returns>The work's id, e.g. <c>luther-stellings</c>.</returns>
    private static string WorkOf(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        int dash = name.LastIndexOf('-');
        return dash > 0 ? name[..dash] : name;
    }

    /// <summary>
    /// The version a pack file holds: its name after the last hyphen; a name without a readable version counts as
    /// the oldest, so a properly named pack always wins.
    /// </summary>
    /// <param name="path">The pack file.</param>
    /// <returns>The version.</returns>
    private static Version VersionOf(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        int dash = name.LastIndexOf('-');
        return dash > 0 && Version.TryParse(name[(dash + 1)..], out Version? version) ? version : new Version(0, 0);
    }

    /// <summary>
    /// Close and forget every opened pack.
    /// </summary>
    private void CloseAll()
    {
        foreach (ContentPack pack in _packs)
        {
            pack.Dispose();
        }

        _packs.Clear();
    }
}
