namespace Atc.Rest.Api.Generator.Cli.Extractors.TypeScript;

/// <summary>
/// A page is no operation's answer. fetch and Axios follow a redirect on their own, and where it lands - a sign-in, a
/// gateway - answers with a page (HTML, XHTML) and a success status. The generated ApiClient (Fetch and Axios) makes
/// that a <c>parseError</c> that says why (a stream throws it as an <c>ApiError</c>), unless the operation answers the
/// status with that page itself (<c>answersPage</c>: the pages it answers each success status with, as the C# clients'
/// check reads them - see <see cref="AnsweredMediaTypeHelper"/>). Any other body is the operation's to read, whatever
/// its Content-Type says.
/// A method the redirect changed (a POST sent on as a GET after a 302) cannot be seen: fetch does not tell the
/// method it sent last.
/// </summary>
internal static class TypeScriptAnswerPage
{
    /// <summary>
    /// Appends the request option that says the operation answers with a page.
    /// </summary>
    /// <param name="sb">The string builder of the ApiClient file.</param>
    public static void AppendRequestOption(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);

        sb.AppendLine("  /** The pages the operation answers each success status with ('text/html', 'application/xhtml+xml'), by status ('200'), or true for any page with any status: such a page is read as its answer, not taken for a sign-in's or a gateway's where a redirect landed (the generated client passes it). */");
        sb.AppendLine("  answersPage?: boolean | Readonly<Record<string, readonly string[]>>;");
    }

    /// <summary>
    /// Appends the module-level <c>unansweredPage</c> function: why a success is not the operation's answer, or
    /// <c>undefined</c> when it is.
    /// </summary>
    /// <param name="sb">The string builder of the ApiClient file.</param>
    public static void AppendUnansweredPage(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);

        sb.AppendLine("/**");
        sb.AppendLine(" * Why a success is not the operation's answer: a page (HTML, XHTML) - where a followed redirect lands, a sign-in's");
        sb.AppendLine(" * or a gateway's - that the operation does not answer the status with (answersPage; none for a status it does not");
        sb.AppendLine(" * declare); else undefined. Any other body, and an empty one - a 204 or a 205 carries none, whatever its");
        sb.AppendLine(" * Content-Type says - is the operation's to read. The answer to a HEAD has no body: it comes without its length,");
        sb.AppendLine(" * and is judged by its Content-Type.");
        sb.AppendLine(" */");
        sb.AppendLine("function unansweredPage(status: number, contentType: unknown, contentLength: unknown, url: string | undefined, answersPage: boolean | Readonly<Record<string, readonly string[]>> | undefined): string | undefined {");
        sb.AppendLine("  const mediaType = (String(contentType ?? '').split(';')[0] ?? '').trim().toLowerCase();");
        sb.AppendLine("  const pages = answersPage && answersPage !== true ? (answersPage[String(status)] ?? []) : [];");
        sb.AppendLine("  if (answersPage === true || pages.includes(mediaType) || status < 200 || status >= 300 || status === 204 || status === 205 || String(contentLength ?? '') === '0' || (mediaType !== 'text/html' && mediaType !== 'application/xhtml+xml')) {");
        sb.AppendLine("    return undefined;");
        sb.AppendLine("  }");
        sb.AppendLine();
        sb.AppendLine("  return 'The ' + status + ' answer' + (url ? ' from ' + addressOf(url) : '') + ' is ' + mediaType + ', a page the operation does not answer with.';");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("/** The address without its query, fragment or user info: a presigned address's signature is a credential, and an error ends up in logs. */");
        sb.AppendLine("function addressOf(url: string): string {");
        sb.AppendLine("  try {");
        sb.AppendLine("    const address = new URL(url);");
        sb.AppendLine("    return address.origin + address.pathname;");
        sb.AppendLine("  } catch {");
        sb.AppendLine("    return url.split(/[?#]/)[0] ?? url;");
        sb.AppendLine("  }");
        sb.AppendLine("}");
        sb.AppendLine();
    }

    /// <summary>
    /// Appends the Axios ApiClient's module-level <c>answeredUrl</c> function: the address that answered - the last one a
    /// followed redirect went to where the adapter tells it (Node's http adapter, XHR), else the request's.
    /// </summary>
    /// <param name="sb">The string builder of the ApiClient file.</param>
    public static void AppendAxiosAnsweredUrl(StringBuilder sb)
    {
        ArgumentNullException.ThrowIfNull(sb);

        sb.AppendLine("/** The address that answered: the last one a followed redirect went to (Node's http adapter, XHR), else the request's. */");
        sb.AppendLine("function answeredUrl(response: AxiosResponse<unknown>): string | undefined {");
        sb.AppendLine("  return response.request?.res?.responseUrl ?? response.request?.responseURL ?? response.config?.url;");
        sb.AppendLine("}");
        sb.AppendLine();
    }

    /// <summary>
    /// The <c>answersPage</c> request option of an operation that answers a success with a page: the pages it answers
    /// each success status with.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The option's value (<c>{ 200: ['text/html'] }</c>), or <see langword="null"/> when a page is no answer of the operation's.</returns>
    public static string? AnswersPageOption(OpenApiOperation operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        var entries = AnsweredMediaTypeHelper
            .AnsweredPages(operation)
            .Where(s => s.MediaTypes.Count > 0)
            .Select(s => s.StatusCode + ": [" + string.Join(", ", s.MediaTypes.Select(p => "'" + p + "'")) + "]")
            .ToList();

        return entries.Count == 0
            ? null
            : "{ " + string.Join(", ", entries) + " }";
    }
}