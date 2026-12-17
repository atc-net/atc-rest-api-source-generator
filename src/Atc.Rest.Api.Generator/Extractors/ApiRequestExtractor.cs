namespace Atc.Rest.Api.Generator.Extractors;

/// <summary>
/// The C# clients' request stamp and credentials. Each generated request names its operation and the credentials it
/// accepts in <c>HttpRequestMessage.Options</c> (<c>ApiRequest.Stamp</c>), so a <c>DelegatingHandler</c> can act per
/// operation without guessing from the URL; the generated <c>ApiCredentialsHandler</c> sends an access token or an API key
/// only where the operation's <c>security</c> asks for that scheme (<c>AddApiCredentials(…)</c> on the client's
/// <c>IHttpClientBuilder</c>) - the TypeScript client's <c>getAccessToken</c> / <c>apiKeys</c>, in C#.
/// </summary>
public static class ApiRequestExtractor
{
    /// <summary>
    /// The class that stamps and reads a request.
    /// </summary>
    public const string ClassName = "ApiRequest";

    /// <summary>
    /// The class with the credentials each operation accepts, one member per operation.
    /// </summary>
    public const string SecuritiesClassName = "ApiOperationSecurities";

    private static readonly ConditionalWeakTable<OpenApiDocument, object> DeclaresSecurityCache = new();

    /// <summary>
    /// The statement that stamps an operation's request.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <param name="path">Its path.</param>
    /// <param name="httpMethod">Its HTTP method.</param>
    /// <param name="openApiDoc">The specification.</param>
    /// <param name="projectName">The project name (root namespace).</param>
    /// <param name="requestVariable">The <c>HttpRequestMessage</c> variable.</param>
    /// <returns>The statement, ending in a semicolon.</returns>
    public static string BuildStampStatement(
        OpenApiOperation operation,
        string path,
        string httpMethod,
        OpenApiDocument openApiDoc,
        string projectName,
        string requestVariable)
    {
        var endpointName = OperationNamesExtractor.EndpointName(operation, (httpMethod ?? string.Empty).ToUpperInvariant(), path);
        var root = $"global::{projectName}.Generated";
        var security = OperationSecurityHelper.Resolve(operation, path, openApiDoc, DeclaresSecurity(openApiDoc)) is null
            ? string.Empty
            : $", {root}.{SecuritiesClassName}.{OperationNamesExtractor.MemberName(endpointName, SecuritiesClassName)}";
        return $"{root}.{ClassName}.Stamp({requestVariable}, {OperationNamesExtractor.ConstantReference(projectName, endpointName)}{security});";
    }

    /// <summary>
    /// The expression that says why a response is not the answer to an operation's request
    /// (<c>ApiRequest.Unanswered</c>, a string or null): with the operation's method - none for an operation that declares a
    /// redirect of its own, whose request may go on as another - and the media types it answers each success status with.
    /// Beside a model (a model or a file), a range of file media types stands for the HTML page it takes: the client reads
    /// the answer as the file only when it is no JSON or XML, so an XHTML page is read as the model there, and is no answer.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <param name="httpMethod">Its HTTP method.</param>
    /// <param name="projectName">The project name (root namespace).</param>
    /// <param name="responseVariable">The <c>HttpResponseMessage</c> variable.</param>
    /// <returns>The expression.</returns>
    public static string BuildUnansweredExpression(
        OpenApiOperation operation,
        string httpMethod,
        string projectName,
        string responseVariable = "response")
    {
        if (operation is null)
        {
            throw new ArgumentNullException(nameof(operation));
        }

        var responses = operation.Responses?.ToList() ?? [];
        var method = responses.Exists(r => r.Key.StartsWith("3", StringComparison.Ordinal))
            ? "null"
            : EndpointMapHelper.BuildHttpMethodExpression(httpMethod ?? string.Empty);

        // Each success status with each media type it is answered with
        var answers = AnsweredMediaTypeHelper
            .SuccessMediaTypes(operation)
            .SelectMany(s => s.MediaTypes.Select(m => $", ({CSharpLiteralHelper.ToStringLiteral(s.StatusCode)}, {CSharpLiteralHelper.ToStringLiteral(m)})"));

        return $"global::{projectName}.Generated.{ClassName}.Unanswered({responseVariable}, {method}{string.Concat(answers)})";
    }

    /// <summary>
    /// The file content: the stamp, the credentials each operation accepts, and the credentials handler.
    /// </summary>
    /// <param name="openApiDoc">The specification.</param>
    /// <param name="projectName">The project name (root namespace).</param>
    /// <param name="includeDeprecated">Whether deprecated operations are generated.</param>
    /// <param name="hasHttpClientFactory">Whether the project has Microsoft.Extensions.Http (the
    /// <c>AddApiCredentials</c> extension of <c>IHttpClientBuilder</c>).</param>
    /// <returns>The file content.</returns>
    public static string Generate(
        OpenApiDocument openApiDoc,
        string projectName,
        bool includeDeprecated,
        bool hasHttpClientFactory)
    {
        if (openApiDoc is null)
        {
            throw new ArgumentNullException(nameof(openApiDoc));
        }

        var securities = new StringBuilder();

        if (DeclaresSecurity(openApiDoc))
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var members = new List<string>();

            foreach (var (path, method, operation) in openApiDoc.GetAllOperations())
            {
                if (!includeDeprecated && operation.Deprecated)
                {
                    continue;
                }

                var endpointName = OperationNamesExtractor.EndpointName(operation, method, path);
                var member = OperationNamesExtractor.MemberName(endpointName, SecuritiesClassName);
                if (!seen.Add(member) ||
                    OperationSecurityHelper.Resolve(operation, path, openApiDoc, declaresSecurity: true) is not { } schemes)
                {
                    continue;
                }

                var value = schemes.Count == 0
                    ? "ApiOperationSecurity.Anonymous"
                    : "new(new[] { " + string.Join(", ", schemes.Select(SchemeLiteral)) + " })";
                members.Add($$"""
                                  /// <summary>
                                  /// <c>{{CSharpLiteralHelper.ToXmlDocText($"{method} {path}")}}</c>
                                  /// </summary>
                                  public static ApiOperationSecurity {{member}} { get; } = {{value}};
                              """);
            }

            securities.AppendLine();
            securities.AppendLine();
            securities.AppendLine("/// <summary>");
            securities.AppendLine("/// The credentials each operation accepts, from its <c>security</c> in the specification.");
            securities.AppendLine("/// </summary>");
            securities.AppendLine($"[GeneratedCode(\"{GeneratorInfo.Name}\", \"{GeneratorInfo.Version}\")]");
            securities.AppendLine($"public static class {SecuritiesClassName}");
            securities.AppendLine("{");
            securities.AppendLine(string.Join(Environment.NewLine + Environment.NewLine, members));
            securities.Append('}');
        }

        var builderExtensions = hasHttpClientFactory
            ? Environment.NewLine + Environment.NewLine + HttpClientBuilderExtensions()
            : string.Empty;

        return $$"""
                 // <auto-generated />
                 #nullable enable

                 using System;
                 using System.CodeDom.Compiler;
                 using System.Collections.Generic;
                 using System.Net;
                 using System.Net.Http;
                 using System.Net.Http.Headers;
                 using System.Threading;
                 using System.Threading.Tasks;

                 namespace {{projectName}}.Generated;

                 /// <summary>
                 /// What a generated request carries in <see cref="HttpRequestMessage.Options"/>: the operation it is for (its
                 /// <see cref="ApiOperations"/> name) and the credentials the operation accepts - for a <see cref="DelegatingHandler"/>
                 /// that acts per operation.
                 /// </summary>
                 [GeneratedCode("{{GeneratorInfo.Name}}", "{{GeneratorInfo.Version}}")]
                 public static class {{ClassName}}
                 {
                     /// <summary>
                     /// The key of the operation's name.
                     /// </summary>
                     public static HttpRequestOptionsKey<string> OperationKey { get; } = new("Atc.Rest.Api.Operation");

                     /// <summary>
                     /// The key of the credentials the operation accepts.
                     /// </summary>
                     public static HttpRequestOptionsKey<ApiOperationSecurity> SecurityKey { get; } = new("Atc.Rest.Api.Security");

                     /// <summary>
                     /// Stamps a request with its operation and the credentials the operation accepts.
                     /// </summary>
                     /// <param name="request">The request.</param>
                     /// <param name="operation">The operation's name.</param>
                     /// <param name="security">The credentials it accepts; <see langword="null"/> when the specification declares no security.</param>
                     public static void Stamp(
                         HttpRequestMessage request,
                         string operation,
                         ApiOperationSecurity? security = null)
                     {
                         if (request is null)
                         {
                             throw new ArgumentNullException(nameof(request));
                         }

                         request.Options.Set(OperationKey, operation);
                         if (security is not null)
                         {
                             request.Options.Set(SecurityKey, security);
                         }
                     }

                     /// <summary>
                     /// The operation a request is for.
                     /// </summary>
                     /// <param name="request">The request.</param>
                     /// <returns>Its <see cref="ApiOperations"/> name, or <see langword="null"/> for a request no generated client made.</returns>
                     public static string? OperationOf(HttpRequestMessage request)
                         => request is not null && request.Options.TryGetValue(OperationKey, out var operation)
                             ? operation
                             : null;

                     /// <summary>
                     /// The credentials a request's operation accepts.
                     /// </summary>
                     /// <param name="request">The request.</param>
                     /// <returns>The credentials, or <see langword="null"/> when the specification declares no security.</returns>
                     public static ApiOperationSecurity? SecurityOf(HttpRequestMessage request)
                         => request is not null && request.Options.TryGetValue(SecurityKey, out var security)
                             ? security
                             : null;

                     /// <summary>
                     /// Why a success is not the answer to the operation's request, or <see langword="null"/> when it is (and for an
                     /// error status, which the operation's result reads as one). HttpClient follows a redirect below every
                     /// <see cref="DelegatingHandler"/>, without the Authorization header, and the request it sends on is not always the
                     /// operation's: after a 301 or 302 a POST goes on as a GET, after a 303 every method but GET and HEAD does - the
                     /// server never performed the operation. A redirect only ever sends a request on as a GET, so a request sent as
                     /// another method by a handler of the client's (a PUT sent as a POST with X-HTTP-Method-Override) is still the
                     /// operation's. And where a redirect lands - a sign-in, a gateway - answers with a page (HTML), which is not the
                     /// operation's answer unless the operation answers the status with one; a 204 or a 205 carries no body, whatever
                     /// its Content-Type says, while the answer to a HEAD has the headers of the page it landed on, whatever its length
                     /// says. Any other body is the operation's to read: a JSON answer sent as text/plain is still read as JSON.
                     /// </summary>
                     /// <param name="response">The response.</param>
                     /// <param name="method">The operation's method; <see langword="null"/> for an operation that declares a redirect of its own.</param>
                     /// <param name="answers">Each success status the operation answers with content (<c>"200"</c>) with each media type it
                     /// answers it with; a status not among them is answered without content, or not at all.</param>
                     /// <returns>Why the success is not the operation's answer, or <see langword="null"/>.</returns>
                     public static string? Unanswered(
                         HttpResponseMessage response,
                         HttpMethod? method,
                         params (string StatusCode, string MediaType)[] answers)
                     {
                         if (response is null)
                         {
                             throw new ArgumentNullException(nameof(response));
                         }

                         if (!response.IsSuccessStatusCode)
                         {
                             return null;
                         }

                         var sent = response.RequestMessage;
                         if (method is not null && method != HttpMethod.Get && sent is not null && sent.Method == HttpMethod.Get)
                         {
                             var to = sent.RequestUri is { } target ? " to " + Address(target) : string.Empty;
                             return $"The {method} request was sent on as a {sent.Method} request{to} when the client followed a redirect: the server did not perform the operation.";
                         }

                         // No body (a 204 or a 205, an empty answer) has no media type to go by; the answer to a HEAD has the
                         // headers of the body it would have, so a HEAD that landed on a page is answered with the page's. Its
                         // length is nothing to go by: a HEAD has no body, and HttpClient makes the length 0 once the answer is
                         // buffered, also when the server told none
                         var content = response.Content;
                         var mediaType = content?.Headers.ContentType?.MediaType;
                         var answered = Answered(response.StatusCode, answers ?? Array.Empty<(string StatusCode, string MediaType)>());
                         var isHead = (sent?.Method ?? method) == HttpMethod.Head;
                         if (mediaType is null ||
                             !IsPage(mediaType) ||
                             response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.ResetContent ||
                             (!isHead && content!.Headers.ContentLength == 0) ||
                             IsAnswerMediaType(mediaType, answered))
                         {
                             return null;
                         }

                         var from = sent?.RequestUri is { } address ? " from " + Address(address) : string.Empty;
                         var status = (int)response.StatusCode;
                         return answered.Length == 0
                             ? $"The {status} answer{from} is {mediaType}, and the operation does not answer a {status} with content."
                             : $"The {status} answer{from} is {mediaType}, not the {string.Join(" or ", answered)} the operation answers a {status} with.";
                     }

                     // The media types the operation answers a status with; none for a status it answers without content, or
                     // does not declare
                     private static string[] Answered(
                         HttpStatusCode statusCode,
                         (string StatusCode, string MediaType)[] answers)
                     {
                         var status = ((int)statusCode).ToString(global::System.Globalization.CultureInfo.InvariantCulture);
                         var mediaTypes = new List<string>();
                         foreach (var answer in answers)
                         {
                             if (string.Equals(answer.StatusCode, status, StringComparison.Ordinal))
                             {
                                 mediaTypes.Add(answer.MediaType);
                             }
                         }

                         return mediaTypes.ToArray();
                     }

                     // The address without its query, fragment or user info: a presigned address's signature is a credential,
                     // and a reason ends up in logs
                     private static string Address(Uri address)
                         => address.IsAbsoluteUri
                             ? address.GetComponents(UriComponents.SchemeAndServer, UriFormat.UriEscaped) + address.AbsolutePath
                             : address.OriginalString.Split('?', '#')[0];

                     // A page: a sign-in's, a gateway's, an error page's - HTML
                     private static bool IsPage(string mediaType)
                         => string.Equals(mediaType, "text/html", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(mediaType, "application/xhtml+xml", StringComparison.OrdinalIgnoreCase);

                     // A media type the operation answers with: the same, or in a range it declares (text/*, */*)
                     private static bool IsAnswerMediaType(
                         string mediaType,
                         string[] mediaTypes)
                     {
                         foreach (var answered in mediaTypes)
                         {
                             if (string.Equals(answered, mediaType, StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(answered, "*/*", StringComparison.Ordinal) ||
                                 (answered.EndsWith("/*", StringComparison.Ordinal) && mediaType.StartsWith(answered.Substring(0, answered.Length - 1), StringComparison.OrdinalIgnoreCase)))
                             {
                                 return true;
                             }
                         }

                         return false;
                     }
                 }

                 /// <summary>
                 /// A credential an operation accepts: a bearer token (http bearer, OAuth2, OpenID Connect), or an API key in a header,
                 /// a query parameter or a cookie.
                 /// </summary>
                 /// <param name="Name">The scheme's name in the specification's <c>components.securitySchemes</c>.</param>
                 /// <param name="IsBearer">Whether it is a bearer token; else an API key.</param>
                 /// <param name="In">Where an API key goes: <c>header</c>, <c>query</c> or <c>cookie</c>.</param>
                 /// <param name="ParameterName">The header, query parameter or cookie an API key goes in.</param>
                 [GeneratedCode("{{GeneratorInfo.Name}}", "{{GeneratorInfo.Version}}")]
                 public sealed record ApiSecurityScheme(
                     string Name,
                     bool IsBearer,
                     string? In,
                     string? ParameterName);

                 /// <summary>
                 /// The credentials an operation accepts: any one of its schemes - none for an anonymous operation.
                 /// </summary>
                 [GeneratedCode("{{GeneratorInfo.Name}}", "{{GeneratorInfo.Version}}")]
                 public sealed class ApiOperationSecurity
                 {
                     /// <summary>
                     /// Initializes a new instance of the <see cref="ApiOperationSecurity"/> class.
                     /// </summary>
                     /// <param name="schemes">The schemes the operation accepts.</param>
                     public ApiOperationSecurity(IReadOnlyList<ApiSecurityScheme> schemes)
                         => Schemes = schemes ?? throw new ArgumentNullException(nameof(schemes));

                     /// <summary>
                     /// An operation that takes no credentials (<c>security: []</c>).
                     /// </summary>
                     public static ApiOperationSecurity Anonymous { get; } = new(Array.Empty<ApiSecurityScheme>());

                     /// <summary>
                     /// The schemes the operation accepts.
                     /// </summary>
                     public IReadOnlyList<ApiSecurityScheme> Schemes { get; }

                     /// <summary>
                     /// Whether the operation takes no credentials.
                     /// </summary>
                     public bool IsAnonymous => Schemes.Count == 0;
                 }

                 /// <summary>
                 /// The credentials the generated <see cref="ApiCredentialsHandler"/> sends. Each is read per request, so a token can be
                 /// renewed while the client is in use.
                 /// </summary>
                 [GeneratedCode("{{GeneratorInfo.Name}}", "{{GeneratorInfo.Version}}")]
                 public sealed class ApiCredentials
                 {
                     /// <summary>
                     /// The access token, sent as a bearer token to the operations whose security has a bearer, OAuth2 or OpenID
                     /// Connect scheme - and to every operation when the specification declares no security.
                     /// </summary>
                     public Func<CancellationToken, ValueTask<string?>>? AccessToken { get; set; }

                     /// <summary>
                     /// The API keys, by the scheme's name in the specification: sent in the header, query parameter or cookie the scheme
                     /// declares, to the operations that accept the scheme.
                     /// </summary>
                     public IDictionary<string, Func<CancellationToken, ValueTask<string?>>> ApiKeys { get; } = new Dictionary<string, Func<CancellationToken, ValueTask<string?>>>(StringComparer.Ordinal);

                     /// <summary>
                     /// Renews the access token after a 401 to a read (GET, HEAD, OPTIONS) sent with one, given the token that was
                     /// refused: when it returns <see langword="true"/> the read is sent once more with the token <see cref="AccessToken"/>
                     /// now gives. When <see cref="AccessToken"/> already gives another token (a call that was refused before renewed
                     /// it), the read is sent again with that one without renewing. A write is answered with its 401.
                     /// </summary>
                     public Func<string, CancellationToken, ValueTask<bool>>? RenewAccessToken { get; set; }
                 }

                 /// <summary>
                 /// Sends each request the credentials its operation accepts (<see cref="ApiRequest.SecurityOf"/>): the access token
                 /// for a bearer scheme, an API key where its scheme says - nothing for an anonymous operation. A request no generated
                 /// client made, or one of a specification that declares no security, gets the access token.
                 /// </summary>
                 [GeneratedCode("{{GeneratorInfo.Name}}", "{{GeneratorInfo.Version}}")]
                 public sealed class ApiCredentialsHandler : DelegatingHandler
                 {
                     private static readonly ApiSecurityScheme[] Unspecified = new[] { new ApiSecurityScheme("bearer", IsBearer: true, In: null, ParameterName: null) };

                     private readonly ApiCredentials credentials;

                     /// <summary>
                     /// Initializes a new instance of the <see cref="ApiCredentialsHandler"/> class.
                     /// </summary>
                     /// <param name="credentials">The credentials.</param>
                     public ApiCredentialsHandler(ApiCredentials credentials)
                         => this.credentials = credentials ?? throw new ArgumentNullException(nameof(credentials));

                     /// <inheritdoc />
                     protected override async Task<HttpResponseMessage> SendAsync(
                         HttpRequestMessage request,
                         CancellationToken cancellationToken)
                     {
                         var schemes = ApiRequest.SecurityOf(request)?.Schemes ?? Unspecified;
                         var sentToken = await ApplyAsync(request, schemes, cancellationToken).ConfigureAwait(false);
                         var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
                         if (response.StatusCode != HttpStatusCode.Unauthorized ||
                             sentToken is null ||
                             credentials.RenewAccessToken is not { } renew ||
                             !IsRead(request.Method))
                         {
                             return response;
                         }

                         // Renewed by another call since this one was sent: send it again with the new token
                         var current = credentials.AccessToken is { } accessToken
                             ? await accessToken(cancellationToken).ConfigureAwait(false)
                             : null;
                         if ((current is not { Length: > 0 } || string.Equals(current, sentToken, StringComparison.Ordinal)) &&
                             !await renew(sentToken, cancellationToken).ConfigureAwait(false))
                         {
                             return response;
                         }

                         response.Dispose();
                         await ApplyAsync(request, schemes, cancellationToken).ConfigureAwait(false);
                         return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
                     }

                     private static bool IsRead(HttpMethod method)
                         => method == HttpMethod.Get || method == HttpMethod.Head || method == HttpMethod.Options;

                     // Sets each credential the request's schemes take and there is a value for - replacing one set before (a request
                     // the resilience handler sends again passes here again). Returns the access token sent, if any.
                     private async ValueTask<string?> ApplyAsync(
                         HttpRequestMessage request,
                         IReadOnlyList<ApiSecurityScheme> schemes,
                         CancellationToken cancellationToken)
                     {
                         string? sentToken = null;
                         foreach (var scheme in schemes)
                         {
                             if (scheme.IsBearer)
                             {
                                 if (sentToken is null &&
                                     credentials.AccessToken is { } accessToken &&
                                     await accessToken(cancellationToken).ConfigureAwait(false) is { Length: > 0 } token)
                                 {
                                     request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                                     sentToken = token;
                                 }

                                 continue;
                             }

                             if (scheme.ParameterName is not { Length: > 0 } name ||
                                 !credentials.ApiKeys.TryGetValue(scheme.Name, out var apiKey) ||
                                 await apiKey(cancellationToken).ConfigureAwait(false) is not { } key)
                             {
                                 continue;
                             }

                             switch (scheme.In)
                             {
                                 case "query":
                                     request.RequestUri = WithQueryParameter(request.RequestUri, name, key);
                                     break;
                                 case "cookie":
                                     SetCookie(request, name, key);
                                     break;
                                 default:
                                     request.Headers.Remove(name);
                                     request.Headers.TryAddWithoutValidation(name, key);
                                     break;
                             }
                         }

                         return sentToken;
                     }

                     private static Uri? WithQueryParameter(
                         Uri? uri,
                         string name,
                         string value)
                     {
                         if (uri is null)
                         {
                             return null;
                         }

                         var text = uri.OriginalString;
                         var fragmentAt = text.IndexOf('#');
                         var fragment = fragmentAt < 0 ? string.Empty : text.Substring(fragmentAt);
                         var withoutFragment = fragmentAt < 0 ? text : text.Substring(0, fragmentAt);
                         var queryAt = withoutFragment.IndexOf('?');
                         var path = queryAt < 0 ? withoutFragment : withoutFragment.Substring(0, queryAt);
                         var pairs = new List<string>();
                         if (queryAt >= 0)
                         {
                             foreach (var pair in withoutFragment.Substring(queryAt + 1).Split('&'))
                             {
                                 var key = pair.Split('=')[0];
                                 if (pair.Length > 0 && !string.Equals(Uri.UnescapeDataString(key), name, StringComparison.Ordinal))
                                 {
                                     pairs.Add(pair);
                                 }
                             }
                         }

                         pairs.Add(Uri.EscapeDataString(name) + "=" + Uri.EscapeDataString(value));
                         return new Uri(path + "?" + string.Join("&", pairs) + fragment, uri.IsAbsoluteUri ? UriKind.Absolute : UriKind.Relative);
                     }

                     private static void SetCookie(
                         HttpRequestMessage request,
                         string name,
                         string value)
                     {
                         var cookies = new List<string>();
                         if (request.Headers.TryGetValues("Cookie", out var existing))
                         {
                             foreach (var header in existing)
                             {
                                 foreach (var cookie in header.Split(';'))
                                 {
                                     var trimmed = cookie.Trim();
                                     if (trimmed.Length > 0 && !trimmed.StartsWith(name + "=", StringComparison.Ordinal))
                                     {
                                         cookies.Add(trimmed);
                                     }
                                 }
                             }

                             request.Headers.Remove("Cookie");
                         }

                         cookies.Add(name + "=" + Uri.EscapeDataString(value));
                         request.Headers.TryAddWithoutValidation("Cookie", string.Join("; ", cookies));
                     }
                 }{{securities}}{{builderExtensions}}
                 """;
    }

    /// <summary>
    /// Whether the specification declares security, once per document.
    /// </summary>
    private static bool DeclaresSecurity(OpenApiDocument openApiDoc)
        => (bool)DeclaresSecurityCache.GetValue(openApiDoc, d => OperationSecurityHelper.DeclaresSecurity(d));

    private static string SchemeLiteral(OperationSecurityScheme scheme)
        => scheme.IsBearer
            ? $"new ApiSecurityScheme({CSharpLiteralHelper.ToStringLiteral(scheme.Name)}, IsBearer: true, In: null, ParameterName: null)"
            : $"new ApiSecurityScheme({CSharpLiteralHelper.ToStringLiteral(scheme.Name)}, IsBearer: false, In: {CSharpLiteralHelper.ToStringLiteral(scheme.In!)}, ParameterName: {CSharpLiteralHelper.ToStringLiteral(scheme.ParameterName!)})";

    private static string HttpClientBuilderExtensions()
        => $$"""
             /// <summary>
             /// Sends the credentials each operation accepts with a generated client's requests.
             /// </summary>
             [GeneratedCode("{{GeneratorInfo.Name}}", "{{GeneratorInfo.Version}}")]
             public static class ApiCredentialsHttpClientBuilderExtensions
             {
                 /// <summary>
                 /// Adds the <see cref="ApiCredentialsHandler"/> to the client: the access token and API keys go only to the
                 /// operations whose security asks for them.
                 /// </summary>
                 /// <param name="builder">The client's builder.</param>
                 /// <param name="configure">Sets the credentials, with the services (a token store, the configuration).</param>
                 /// <returns>The builder.</returns>
                 public static global::Microsoft.Extensions.DependencyInjection.IHttpClientBuilder AddApiCredentials(
                     this global::Microsoft.Extensions.DependencyInjection.IHttpClientBuilder builder,
                     Action<IServiceProvider, ApiCredentials> configure)
                 {
                     if (configure is null)
                     {
                         throw new ArgumentNullException(nameof(configure));
                     }

                     return global::Microsoft.Extensions.DependencyInjection.HttpClientBuilderExtensions.AddHttpMessageHandler(
                         builder,
                         services =>
                         {
                             var credentials = new ApiCredentials();
                             configure(services, credentials);
                             return new ApiCredentialsHandler(credentials);
                         });
                 }

                 /// <summary>
                 /// Adds the <see cref="ApiCredentialsHandler"/> to the client: the access token and API keys go only to the
                 /// operations whose security asks for them.
                 /// </summary>
                 /// <param name="builder">The client's builder.</param>
                 /// <param name="configure">Sets the credentials.</param>
                 /// <returns>The builder.</returns>
                 public static global::Microsoft.Extensions.DependencyInjection.IHttpClientBuilder AddApiCredentials(
                     this global::Microsoft.Extensions.DependencyInjection.IHttpClientBuilder builder,
                     Action<ApiCredentials> configure)
                 {
                     if (configure is null)
                     {
                         throw new ArgumentNullException(nameof(configure));
                     }

                     return builder.AddApiCredentials((_, credentials) => configure(credentials));
                 }
             }
             """;
}