// PROGRAM FOLDER UPDATE: puts a checked update archive in place of the installed program, for platforms where Berea
// lives in a folder of its own in the user's home (Linux). No password is needed, because only that folder changes.
//
// The installed layout (made by packaging/linux/install.sh):
//   ~/.local/share/Berea/.installed    marker: only a copy installed this way updates itself
//   ~/.local/share/Berea/program/      the program; the menu entry starts program/Berea
//   ~/.local/share/Berea/…             settings and packs, which an update never touches
//
// The archive (Berea-trial-linux-x64.tar.gz, made by CI) holds one top folder, berea/, with the new program in
// berea/program/. The old program is only replaced at the very end, by two renames inside one folder, so Berea is
// never left half-copied; if the second rename fails, the first is undone.

using System.Formats.Tar;
using System.IO.Compression;

namespace Berea.Core.Updates;

/// <summary>
/// Replaces the installed program folder with the one in an update archive.
/// </summary>
public static class ProgramFolderUpdate
{
    /// <summary>The marker file install.sh leaves in the install folder.</summary>
    public const string MarkerName = ".installed";

    /// <summary>The program's folder inside the install folder and inside the archive's top folder.</summary>
    public const string ProgramFolderName = "program";

    /// <summary>The program file the menu entry starts.</summary>
    public const string ProgramFileName = "Berea";

    /// <summary>The archive's one top folder.</summary>
    private const string ArchiveTopFolder = "berea";

    /// <summary>
    /// Find the install folder, if the running program may update itself.
    /// </summary>
    /// <param name="programFolder">The folder the running program is in (AppContext.BaseDirectory).</param>
    /// <returns>
    /// The install folder, or null when this copy was not installed by install.sh (for example a copy run straight
    /// from a download) or the folder cannot be written.
    /// </returns>
    public static string? FindInstallFolder(string programFolder)
    {
        DirectoryInfo program = new(Path.TrimEndingDirectorySeparator(programFolder));
        DirectoryInfo? root = program.Parent;
        if (root is null || program.Name != ProgramFolderName || !File.Exists(Path.Combine(root.FullName, MarkerName)))
        {
            return null;
        }

        return CanWrite(root.FullName) ? root.FullName : null;
    }

    /// <summary>
    /// Unpack a checked archive and put its program in place of the installed one.
    /// </summary>
    /// <param name="archivePath">The downloaded archive, already checked against its SHA-256.</param>
    /// <param name="installFolder">The install folder from <see cref="FindInstallFolder"/>.</param>
    /// <param name="cancellationToken">Stops the unpacking; the installed program is then untouched.</param>
    /// <returns>
    /// The path of the new program file, to start it; or null when the archive is damaged, unsafe or holds no Berea
    /// program, in which case the installed program is untouched. A refused archive is an expected outcome, so it
    /// is a return value, not an exception.
    /// </returns>
    public static async Task<string?> ApplyAsync(
        string archivePath, string installFolder, CancellationToken cancellationToken)
    {
        string current = Path.Combine(installFolder, ProgramFolderName);
        string staged = current + ".new";
        string backup = current + ".old";
        string unpacked = Path.Combine(installFolder, "update-unpacked");

        // Leftovers from an update that was interrupted.
        DeleteFolder(staged);
        DeleteFolder(backup);
        DeleteFolder(unpacked);
        Directory.CreateDirectory(unpacked);

        try
        {
            FileStream file = File.OpenRead(archivePath);
            await using (file.ConfigureAwait(false))
            {
                GZipStream gzip = new(file, CompressionMode.Decompress);
                await using (gzip.ConfigureAwait(false))
                {
                    // .NET refuses any entry or link that would land outside the folder, so a harmful archive
                    // cannot write anywhere else in the home folder.
                    await TarFile.ExtractToDirectoryAsync(gzip, unpacked, overwriteFiles: false, cancellationToken)
                        .ConfigureAwait(false);
                }
            }

            string newProgram = Path.Combine(unpacked, ArchiveTopFolder, ProgramFolderName);
            if (!File.Exists(Path.Combine(newProgram, ProgramFileName)))
            {
                return null;
            }

            // Same file system, so these moves are renames: instant, never half done.
            Directory.Move(newProgram, staged);
            Directory.Move(current, backup);
            try
            {
                Directory.Move(staged, current);
            }
            catch (IOException)
            {
                Directory.Move(backup, current);
                throw;
            }
        }
        catch (InvalidDataException)
        {
            // The .NET archive readers report a damaged file this way.
            return null;
        }
        catch (IOException exception) when (exception is not FileNotFoundException)
        {
            // …and an entry that would land outside the folder this way. The caller only needs to know it failed.
            return null;
        }
        finally
        {
            DeleteFolder(unpacked);
            DeleteFolder(staged);
        }

        // The running program keeps its files open, so removing the old folder now is safe on Linux.
        DeleteFolder(backup);
        return Path.Combine(current, ProgramFileName);
    }

    /// <summary>
    /// Test whether new files can be made in a folder. Trying is the only reliable test: permission bits do not show
    /// a read-only file system.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns>True if a test file could be made (it is deleted at once).</returns>
    private static bool CanWrite(string folder)
    {
        string probe = Path.Combine(folder, ".write-test");
        try
        {
            File.WriteAllBytes(probe, []);
            File.Delete(probe);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Delete a folder and everything in it, if it is there.
    /// </summary>
    /// <param name="folder">The folder.</param>
    private static void DeleteFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
