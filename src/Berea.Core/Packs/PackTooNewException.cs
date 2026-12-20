// PACK TOO NEW: raised when a pack was built for a newer version of Berea than the one running.

namespace Berea.Core.Packs;

/// <summary>
/// The pack's schema is newer than this app understands; the user must update Berea to read it.
/// </summary>
public sealed class PackTooNewException : Exception
{
    /// <summary>
    /// Create the exception with a plain message.
    /// </summary>
    public PackTooNewException()
    {
    }

    /// <summary>
    /// Create the exception with the given message.
    /// </summary>
    /// <param name="message">What went wrong, for the log (never shown to users as is).</param>
    public PackTooNewException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Create the exception with a message and the error that caused it.
    /// </summary>
    /// <param name="message">What went wrong, for the log.</param>
    /// <param name="innerException">The underlying error.</param>
    public PackTooNewException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
