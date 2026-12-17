namespace Atc.Rest.Api.Generator.Helpers;

/// <summary>
/// The media types an operation answers each success status with, as the generated clients read the answer, and the
/// pages among them - what a client goes by to tell the operation's answer from a page where a followed redirect landed
/// (a sign-in's, a gateway's): the C# clients' check (<c>ApiRequest.Unanswered</c>) and the TypeScript clients'
/// <c>answersPage</c>. An answer is judged by the media types of its own status: a success status the operation does
/// not declare is answered with none. A range (<c>2XX</c>) is no status: the specification pipeline makes it one
/// (<see cref="ResponseRangeNormalizer"/>) before a generator reads the responses. The answer to a HEAD has the headers
/// of the answer it stands for, without its body: it is judged by the content the pipeline kept for it
/// (<see cref="HeadResponseNormalizer.AnsweredContent"/>) - the HEAD's own, else its GET's.
/// </summary>
public static class AnsweredMediaTypeHelper
{
    /// <summary>
    /// The media types of a page.
    /// </summary>
    public static readonly IReadOnlyList<string> PageMediaTypes = ["text/html", "application/xhtml+xml"];

    /// <summary>
    /// The media types the operation answers each success status with, each once: as declared, but beside a model (a
    /// model or a file) a range of file media types stands for the HTML page it takes - the client reads the answer as
    /// the file only when it is no JSON or XML, so an XHTML page is read as the model there - and a file beside a model
    /// is read for a 200 only: beside the model of another success the files are no answer.
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <returns>Every success status the operation declares, in the order it declares them, with the media types without
    /// parameters - none for a status answered without content.</returns>
    public static IReadOnlyList<AnsweredStatus> SuccessMediaTypes(
        OpenApiOperation operation)
    {
        if (operation is null)
        {
            throw new ArgumentNullException(nameof(operation));
        }

        // A HEAD has no content of its own left: the content its answer has the headers of
        var headers = HeadResponseNormalizer.AnsweredContent(operation);
        return (operation.Responses?.ToList() ?? [])
            .Where(r => r.Key.StartsWith("2", StringComparison.Ordinal))
            .Select(r => new AnsweredStatus(
                r.Key,
                SuccessMediaTypes(r.Key, headers.TryGetValue(r.Key, out var content) ? content : r.Value?.Content)
                    .Where(m => m.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList()))
            .ToList();
    }

    /// <summary>
    /// The pages (<c>text/html</c>, <c>application/xhtml+xml</c>) the operation answers each success status with:
    /// declared, or in a range it declares (<c>text/*</c> takes HTML, <c>application/*</c> XHTML, <c>*/*</c> both).
    /// </summary>
    /// <param name="operation">The operation.</param>
    /// <returns>Every success status the operation declares, with its pages; none for a status a page is no answer of.</returns>
    public static IReadOnlyList<AnsweredStatus> AnsweredPages(
        OpenApiOperation operation)
        => SuccessMediaTypes(operation)
            .Select(status => new AnsweredStatus(
                status.StatusCode,
                PageMediaTypes
                    .Where(page => status.MediaTypes.Any(m => Takes(m, page)))
                    .ToList()))
            .ToList();

    private static IEnumerable<string> SuccessMediaTypes(
        string statusCode,
        IDictionary<string, IOpenApiMediaType>? content)
    {
        var declared = (content?.Keys ?? Enumerable.Empty<string>())
            .Select(m => m.Split(';')[0].Trim())
            .ToList();
        var files = ResponseBodyClassifier
            .FileAlternatives(content)
            .Select(m => m.Split(';')[0].Trim().ToLowerInvariant())
            .ToList();
        if (files.Count == 0)
        {
            return declared;
        }

        if (!string.Equals(statusCode, "200", StringComparison.Ordinal))
        {
            return declared.Where(m => !files.Contains(m.ToLowerInvariant(), StringComparer.Ordinal));
        }

        return declared.SelectMany(m =>
        {
            var type = m.ToLowerInvariant();
            if (!type.EndsWith("/*", StringComparison.Ordinal) || !files.Contains(type, StringComparer.Ordinal))
            {
                return new[] { m };
            }

            return string.Equals(type, "*/*", StringComparison.Ordinal) || string.Equals(type, "text/*", StringComparison.Ordinal)
                ? new[] { "text/html" }
                : Array.Empty<string>();
        });
    }

    /// <summary>
    /// Whether an answered media type takes a media type: the same, or a range it is in.
    /// </summary>
    private static bool Takes(
        string answered,
        string mediaType)
        => string.Equals(answered, mediaType, StringComparison.OrdinalIgnoreCase) ||
           string.Equals(answered, "*/*", StringComparison.Ordinal) ||
           (answered.EndsWith("/*", StringComparison.Ordinal) &&
            mediaType.StartsWith(answered.Substring(0, answered.Length - 1), StringComparison.OrdinalIgnoreCase));
}