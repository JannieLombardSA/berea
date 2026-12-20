// BUNDLED PACKS: copies the content packs that ship inside the app into the library on first start.
// SQLite needs a real file, so a pack cannot be read straight from inside the app package.

using Avalonia.Platform;
using Berea.Core.Packs;

namespace Berea.App.Services;

/// <summary>
/// Installs the packs bundled in <c>Assets/Packs</c> and opens the library.
/// </summary>
public static class BundledPacks
{
    /// <summary>
    /// Where the bundled packs sit inside the app.
    /// </summary>
    private static readonly Uri PacksFolder = new("avares://Berea.App/Assets/Packs/");

    /// <summary>
    /// Install every bundled pack that is not yet in the library, then open all installed packs.
    /// </summary>
    /// <param name="folder">The library folder on this device.</param>
    /// <returns>The opened library.</returns>
    public static PackLibrary InstallAndOpen(string folder)
    {
        PackLibrary library = new(folder);
        foreach (Uri asset in AssetLoader.GetAssets(PacksFolder, null))
        {
            string fileName = Path.GetFileName(asset.AbsolutePath);
            if (fileName.EndsWith(PackLibrary.PackExtension, StringComparison.Ordinal))
            {
                library.InstallBundled(fileName, () => AssetLoader.Open(asset));
            }
        }

        library.OpenAll();
        return library;
    }
}
