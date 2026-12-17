namespace Atc.Rest.Api.Generator.Helpers;

/// <summary>
/// Removes the content of every response of a HEAD operation, in the document itself, before any generator reads
/// the responses: a HEAD answer has no body (RFC 9110 §9.3.2), whatever the operation declares - a specification
/// often gives its HEAD the responses of its GET. Without this a client would type a value that is never there. The
/// description and the headers of a response stay; a response that is a reference is replaced by its own copy, so the
/// component other operations share keeps its content. The validator warns about every such operation
/// (<c>ATC_API_OPR039</c>). What the answer has the headers of is kept on the operation (<see cref="AnsweredContent"/>):
/// a server sends a HEAD the header fields it would send the GET, its Content-Type included.
/// </summary>
public static class HeadResponseNormalizer
{
    /// <summary>
    /// What was removed, kept on the operation: the parsed document is cached and rewritten in place, so a later
    /// validation of the same specification sees no content - and must still warn
    /// </summary>
    private const string RemovedKey = "atc:head-response-content-removed";

    /// <summary>
    /// The content each response of a HEAD has the headers of, kept on the operation before its content is removed
    /// </summary>
    private const string AnsweredKey = "atc:head-response-answered-content";

    /// <summary>
    /// Removes the response content of every HEAD operation (the paths' and the webhooks').
    /// </summary>
    /// <param name="document">The parsed document; it is changed in place.</param>
    /// <returns>The same document.</returns>
    public static OpenApiDocument WithoutResponseBodies(
        OpenApiDocument document)
    {
        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        var pathItems = (document.Paths?.Values ?? Enumerable.Empty<IOpenApiPathItem>())
            .Concat(document.Webhooks?.Values ?? Enumerable.Empty<IOpenApiPathItem>());
        foreach (var pathItem in pathItems)
        {
            var operations = pathItem?.Operations ?? new Dictionary<HttpMethod, OpenApiOperation>();
            operations.TryGetValue(HttpMethod.Get, out var get);

            foreach (var operation in operations)
            {
                if (operation.Key == HttpMethod.Head && operation.Value is { } head)
                {
                    KeepAnsweredContent(head, get);
                    Rewrite(head);
                }
            }
        }

        return document;
    }

    /// <summary>
    /// The response keys of a HEAD operation that declare content, in the order declared; none for any other method.
    /// </summary>
    /// <param name="method">The operation's method.</param>
    /// <param name="operation">The operation.</param>
    /// <returns>The keys (<c>200</c>, <c>404</c>, <c>default</c>) whose content is not generated.</returns>
    public static IReadOnlyList<string> ResponsesWithContent(
        HttpMethod method,
        OpenApiOperation? operation)
    {
        if (method != HttpMethod.Head || operation?.Responses is not { } responses)
        {
            return [];
        }

        var removed = operation.Metadata is { } metadata && metadata.TryGetValue(RemovedKey, out var recorded) && recorded is List<string> keys
            ? keys
            : [];
        return [.. removed, .. responses.Where(r => r.Value?.Content is { Count: > 0 } && !removed.Contains(r.Key, StringComparer.Ordinal)).Select(r => r.Key)];
    }

    /// <summary>
    /// The content each response of a HEAD operation has the headers of, by response key: the content the HEAD declared
    /// before <see cref="WithoutResponseBodies"/> removed it, else the content the GET of its path declares for the same
    /// key - a HEAD often declares no content, as its answer has none. A key with neither is not among them.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The content by response key; empty for any other operation, or a HEAD the document was not normalized for.</returns>
    public static IReadOnlyDictionary<string, IDictionary<string, IOpenApiMediaType>> AnsweredContent(
        OpenApiOperation? operation)
        => operation?.Metadata is { } metadata &&
           metadata.TryGetValue(AnsweredKey, out var kept) &&
           kept is Dictionary<string, IDictionary<string, IOpenApiMediaType>> content
            ? content
            : new Dictionary<string, IDictionary<string, IOpenApiMediaType>>(StringComparer.Ordinal);

    private static void KeepAnsweredContent(
        OpenApiOperation head,
        OpenApiOperation? get)
    {
        // Once: a document normalized again has none of the HEAD's own content left to keep
        if ((head.Metadata is { } metadata && metadata.ContainsKey(AnsweredKey)) ||
            head.Responses is not { } responses)
        {
            return;
        }

        var kept = new Dictionary<string, IDictionary<string, IOpenApiMediaType>>(StringComparer.Ordinal);

        foreach (var entry in responses)
        {
            if (entry.Value?.Content is { Count: > 0 } own)
            {
                kept[entry.Key] = new Dictionary<string, IOpenApiMediaType>(own, StringComparer.Ordinal);
            }
            else if (get?.Responses is { } getResponses &&
                     getResponses.TryGetValue(entry.Key, out var getResponse) &&
                     getResponse?.Content is { Count: > 0 } its)
            {
                kept[entry.Key] = new Dictionary<string, IOpenApiMediaType>(its, StringComparer.Ordinal);
            }
        }

        head.Metadata ??= new Dictionary<string, object>(StringComparer.Ordinal);
        head.Metadata[AnsweredKey] = kept;
    }

    private static void Rewrite(OpenApiOperation operation)
    {
        var withContent = ResponsesWithContent(HttpMethod.Head, operation);
        if (operation.Responses is not { } responses || withContent.Count == 0)
        {
            return;
        }

        operation.Metadata ??= new Dictionary<string, object>(StringComparer.Ordinal);
        operation.Metadata[RemovedKey] = withContent.ToList();

        foreach (var entry in responses.ToList())
        {
            if (entry.Value?.Content is not { Count: > 0 })
            {
                continue;
            }

            if (entry.Value is OpenApiResponse own)
            {
                own.Content = null;
                continue;
            }

            // A reference: the component is another operation's too
            responses[entry.Key] = new OpenApiResponse
            {
                Description = entry.Value.Description,
                Headers = entry.Value.Headers,
                Links = entry.Value.Links,
                Extensions = entry.Value.Extensions,
            };
        }
    }
}