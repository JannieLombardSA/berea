// PLATFORM SERVICE: the key that locks the study notes (Ondersoek, My aantekeninge). Each platform keeps it in its
// safest place: on Android it is itself locked by a key in the phone's secure hardware (the Android Keystore), which
// can never be copied off the phone; on the desktop it lives in a file only the user's own account may read. The
// notes themselves are encrypted with it in Berea.Core (Notes/NoteBook), the same on every platform.

namespace Berea.Core.Platform;

/// <summary>
/// Supplies the 256-bit key the notes are encrypted with.
/// </summary>
public interface INoteKeySource
{
    /// <summary>
    /// Get the notes key, making a new random one the first time.
    /// </summary>
    /// <returns>The 32-byte key.</returns>
    /// <exception cref="NoteKeyUnavailableException">The key exists but cannot be read on this device.</exception>
    byte[] GetOrCreateKey();
}

/// <summary>
/// The notes key exists but cannot be read here, for example after the phone's secure storage was reset. The notes
/// are then left untouched, never overwritten, so nothing is lost by accident.
/// </summary>
public sealed class NoteKeyUnavailableException : Exception
{
    /// <summary>
    /// Create the exception.
    /// </summary>
    public NoteKeyUnavailableException()
    {
    }

    /// <summary>
    /// Create the exception with a message.
    /// </summary>
    /// <param name="message">What went wrong.</param>
    public NoteKeyUnavailableException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Create the exception with a message and its cause.
    /// </summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">The platform's own error.</param>
    public NoteKeyUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
