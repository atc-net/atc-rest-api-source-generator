namespace HttpsRedirectDemo.ClientApp;

/// <summary>
/// Adds a bearer token to every request, the way a client that gets its token from an identity provider does, and
/// writes what became of the request: the address it was sent to, the address that answered, and whether the
/// request that reached that address still carried the token.
/// </summary>
/// <remarks>
/// The handler is added with <c>AddHttpMessageHandler</c>, so it runs before the primary handler that sends the
/// request. A redirect is followed inside the primary handler: this handler is called once per call, also for a call
/// that is redirected, and only sees the redirect afterwards - <c>response.RequestMessage</c> is the request as it was
/// last sent.
/// </remarks>
public sealed class BearerTokenHandler : DelegatingHandler
{
    /// <summary>
    /// The token the demo API accepts - it accepts any bearer token.
    /// </summary>
    public const string DemoToken = "demo-token";

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", DemoToken);

        var sentTo = request.RequestUri;
        Console.WriteLine($"   -> {request.Method} {sentTo} {DescribeAuthorization(request)}");

        // Set a breakpoint here, and step over: the redirect is followed inside base.SendAsync
        var response = await base
            .SendAsync(request, cancellationToken)
            .ConfigureAwait(false);

        if (response.RequestMessage is { } lastSent &&
            lastSent.RequestUri != sentTo)
        {
            Console.WriteLine($"   -> redirected: {lastSent.Method} {lastSent.RequestUri} {DescribeAuthorization(lastSent)}");
        }

        Console.WriteLine($"   <- {(int)response.StatusCode} {response.StatusCode}");

        return response;
    }

    private static string DescribeAuthorization(HttpRequestMessage request)
        => request.Headers.Authorization is null
            ? "WITHOUT Authorization"
            : "with Authorization";
}