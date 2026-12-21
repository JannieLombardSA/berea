// PROGRAM FOLDER UPDATE TESTS: on Linux an update replaces only the program folder, keeps the settings, refuses an
// archive without Berea in it, and leaves the old program working when it refuses.

using System.Formats.Tar;
using System.IO.Compression;
using Berea.Core.Updates;

namespace Berea.Core.Tests;

/// <summary>
/// Tests for <see cref="ProgramFolderUpdate"/>.
/// </summary>
public sealed class ProgramFolderUpdateTests : IDisposable
{
    /// <summary>A fresh stand-in for ~/.local/share/Berea.</summary>
    private readonly string _root = Path.Combine(Path.GetTempPath(), "berea-install-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Make an installed Berea: the marker, an old program and a settings file.
    /// </summary>
    public ProgramFolderUpdateTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "program"));
        File.WriteAllText(Path.Combine(_root, "program", "Berea"), "old");
        File.WriteAllText(Path.Combine(_root, ProgramFolderUpdate.MarkerName), string.Empty);
        File.WriteAllText(Path.Combine(_root, "settings.json"), "mine");
    }

    /// <summary>
    /// Only a copy installed by install.sh may update itself.
    /// </summary>
    [Fact]
    public void OnlyAnInstalledCopyUpdatesItself()
    {
        Assert.Equal(_root, ProgramFolderUpdate.FindInstallFolder(Path.Combine(_root, "program") + "/"));

        File.Delete(Path.Combine(_root, ProgramFolderUpdate.MarkerName));
        Assert.Null(ProgramFolderUpdate.FindInstallFolder(Path.Combine(_root, "program")));
    }

    /// <summary>
    /// The new program replaces the old one; the settings stay as they were.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [Fact]
    public async Task NewProgramReplacesOldAndSettingsStayAsync()
    {
        string archive = MakeArchive("berea/program/Berea", "new");

        string started = await ProgramFolderUpdate.ApplyAsync(archive, _root, TestContext.Current.CancellationToken);

        Assert.Equal(Path.Combine(_root, "program", "Berea"), started);
        Assert.Equal("new", await File.ReadAllTextAsync(started, TestContext.Current.CancellationToken));
        Assert.Equal("mine", await File.ReadAllTextAsync(Path.Combine(_root, "settings.json"), TestContext.Current.CancellationToken));
        Assert.False(Directory.Exists(Path.Combine(_root, "program.old")));

        // The new program must still be startable: the archive's "may run" permission survives unpacking.
        if (!OperatingSystem.IsWindows())
        {
            Assert.True(File.GetUnixFileMode(started).HasFlag(UnixFileMode.UserExecute));
        }
    }

    /// <summary>
    /// An archive without Berea in it is refused and the old program still works.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [Fact]
    public async Task ArchiveWithoutBereaIsRefusedAsync()
    {
        string archive = MakeArchive("something/else.txt", "x");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => ProgramFolderUpdate.ApplyAsync(archive, _root, TestContext.Current.CancellationToken));

        Assert.Equal("old", await File.ReadAllTextAsync(Path.Combine(_root, "program", "Berea"), TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// A damaged download is refused and the old program still works.
    /// </summary>
    /// <returns>A task that finishes when the test is done.</returns>
    [Fact]
    public async Task DamagedArchiveIsRefusedAsync()
    {
        string archive = Path.Combine(_root, "damaged.tar.gz");
        await File.WriteAllTextAsync(archive, "not an archive", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => ProgramFolderUpdate.ApplyAsync(archive, _root, TestContext.Current.CancellationToken));

        Assert.Equal("old", await File.ReadAllTextAsync(Path.Combine(_root, "program", "Berea"), TestContext.Current.CancellationToken));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Directory.Delete(_root, recursive: true);
    }

    /// <summary>
    /// Make a .tar.gz holding one file.
    /// </summary>
    /// <param name="name">The file's path inside the archive.</param>
    /// <param name="text">The file's contents.</param>
    /// <returns>The archive's path.</returns>
    private string MakeArchive(string name, string text)
    {
        string archive = Path.Combine(_root, "update.tar.gz");
        using FileStream file = File.Create(archive);
        using GZipStream gzip = new(file, CompressionLevel.Fastest);
        using TarWriter tar = new(gzip);
        PaxTarEntry entry = new(TarEntryType.RegularFile, name)
        {
            DataStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text)),
            Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
        };
        tar.WriteEntry(entry);
        return archive;
    }
}
