namespace HttpsRedirectDemo.Api;

/// <summary>
/// Logs one line per request, once it is answered: the scheme it came in on, whether it carried a bearer token, the
/// status code it got and, for a redirect, where the redirect points.
/// </summary>
/// <remarks>
/// It is the first middleware, so it sees every request - also the ones the HTTPS redirection answers. A client that
/// is given the http address shows up twice: once on http, answered with a redirect, and once on https.
/// </remarks>
public sealed partial class RequestTraceMiddleware
{
    private readonly RequestDelegate next;
    private readonly ILogger<RequestTraceMiddleware> logger;

    public RequestTraceMiddleware(
        RequestDelegate next,
        ILogger<RequestTraceMiddleware> logger)
    {
        this.next = next;
        this.logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        var bearerToken = request.Headers.Authorization.Count > 0
            ? "with Authorization"
            : "WITHOUT Authorization";

        // Set a breakpoint here to stop on every request that reaches the API
        await next(context);

        var location = context.Response.Headers.Location.ToString();
        LogRequest(
            request.Scheme,
            request.Method,
            $"{request.Path}{request.QueryString}",
            bearerToken,
            context.Response.StatusCode,
            string.IsNullOrEmpty(location) ? string.Empty : $" -> {location}");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Scheme,-5} {Method} {Path} {BearerToken} => {StatusCode}{Location}")]
    private partial void LogRequest(
        string scheme,
        string method,
        string path,
        string bearerToken,
        int statusCode,
        string location);
}