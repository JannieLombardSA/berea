// FAKE NETWORK: answers HTTP requests from the tests' own table, so update tests never touch the internet.

using System.Net;

namespace Berea.Core.Tests;

/// <summary>
/// An HTTP handler that serves fixed answers by address.
/// </summary>
internal sealed class FakeHttpHandler : HttpMessageHandler
{
    /// <summary>The answer body for each address; an address not in the table gets 404.</summary>
    private readonly Dictionary<Uri, byte[]> _answers = [];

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
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        HttpResponseMessage response = request.RequestUri is not null && _answers.TryGetValue(request.RequestUri, out byte[]? body)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) }
            : new HttpResponseMessage(HttpStatusCode.NotFound);
        return Task.FromResult(response);
    }
}
