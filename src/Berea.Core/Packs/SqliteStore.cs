// SQLITE START-UP: makes sure the bundled SQLite engine (with FTS5) is loaded before any database is opened.

namespace Berea.Core.Packs;

/// <summary>
/// Loads Berea's own bundled SQLite engine once per process.
/// </summary>
/// <remarks>
/// Berea ships its own SQLite (<c>SQLitePCLRaw.bundle_e_sqlite3</c>) so full-text search (FTS5) works the same on
/// every phone, and Android's built-in SQLite is never used (docs/STANDARD.md, section 9).
/// </remarks>
internal static class SqliteStore
{
    /// <summary>
    /// Guards <see cref="EnsureInitialised"/> so the engine is set up only once, even from several threads.
    /// </summary>
    private static readonly Lazy<bool> Initialised = new(() =>
    {
        SQLitePCL.Batteries_V2.Init();
        return true;
    });

    /// <summary>
    /// Set up the bundled SQLite engine if this has not been done yet in this process.
    /// </summary>
    public static void EnsureInitialised()
    {
        _ = Initialised.Value;
    }
}
