namespace Atc.Rest.Api.Generator.Helpers;

/// <summary>
/// A success status an operation declares and the media types it answers it with.
/// </summary>
/// <param name="StatusCode">The status (<c>200</c>).</param>
/// <param name="MediaTypes">The media types, without parameters; none for a status answered without content.</param>
public sealed record AnsweredStatus(
    string StatusCode,
    IReadOnlyList<string> MediaTypes);