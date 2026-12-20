// FAKE NETWORK: answers HTTP requests from the tests' own table, so update and feedback tests never touch the
// internet. It also keeps what was last posted, and can act as if there is no connection.

using System.Net;

namespace Berea.Core.Tests;

/// <summary>
/// An HTTP handler that serves fixed answers by address.
/// </summary>
internal sealed class FakeHttpHandler : HttpMessageHandler
{
    /// <summary>The answer body for each address; an address not in the table gets 404.</summary>
    private readonly Dictionary<Uri, byte[]> _answers = [];

    /// <summary>Gets or sets a value indicating whether every request fails as if there were no connection.</summary>
    public bool Offline { get; set; }

    /// <summary>Gets the text of the last request that carried a body, such as a POST; null if none yet.</summary>
    public string? LastPosted { get; private set; }

    /// <summary>
    /// Serve this body for this address.
    /// </summary>
    /// <param name="address">The address.</param>
    /// <param name="body">The bytes to answer with.</param>
    public void Serve(Uri address, byte[] body)
    {
        _answers[address] = body;
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Offline)
        {
            throw new HttpRequestException("No connection (test).");
        }

        if (request.Content is not null)
        {
            LastPosted = await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }

        HttpResponseMessage response = request.RequestUri is not null && _answers.TryGetValue(request.RequestUri, out byte[]? body)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) }
            : new HttpResponseMessage(HttpStatusCode.NotFound);
        return response;
    }
}
