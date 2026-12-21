namespace Atc.CodeGeneration.TypeScript.Helpers;

/// <summary>
/// Writes generated TypeScript files to disk.
/// </summary>
public static class FileHelper
{
    /// <summary>
    /// Writes the content as UTF-8 without BOM, with LF line endings and without trailing whitespace, creating the
    /// directory if needed. A file that already holds that content is left untouched, so a watcher or bundler does not
    /// see it change.
    /// </summary>
    /// <param name="filePath">The path of the file to write.</param>
    /// <param name="content">The TypeScript source.</param>
    /// <returns>True when the file was written; false when it already held the content.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="filePath"/> is null or empty.</exception>
    public static bool WriteTsFile(
        string filePath,
        string content)
        => WriteTextFile(filePath, content?.NormalizeForSourceOutput() ?? string.Empty);

    /// <summary>
    /// Whether the file already holds the content as <see cref="WriteTsFile"/> writes it, so that
    /// <see cref="WriteTsFile"/> would leave it untouched: trailing whitespace does not count, and a file in CRLF
    /// throughout (a git checkout with <c>core.autocrlf=true</c>) holds the content; one with mixed line endings does
    /// not. Nothing is written.
    /// </summary>
    /// <param name="filePath">The path of the file.</param>
    /// <param name="content">The TypeScript source.</param>
    /// <returns>True when the file is there and holds the content.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="filePath"/> is null or empty.</exception>
    public static bool HoldsTsContent(
        string filePath,
        string content)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            throw new ArgumentNullException(nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            return false;
        }

        var existing = File.ReadAllText(filePath, Encoding.UTF8);
        var expected = ToLineFeedLineEndings(content?.NormalizeForSourceOutput() ?? string.Empty);

        return HasUniformLineEndings(existing) &&
               string.Equals(ToLineFeedLineEndings(existing), expected, StringComparison.Ordinal);
    }

    /// <summary>
    /// Writes the content as UTF-8 without BOM and with LF line endings, creating the directory if needed. The output
    /// is the same on every platform: content built from <c>\n</c> and from <see cref="Environment.NewLine"/> does not
    /// reach the file as a mix. A file that already holds the content, also with CRLF throughout (a git checkout with
    /// <c>core.autocrlf=true</c>), is left untouched; one with mixed line endings is rewritten.
    /// </summary>
    /// <param name="filePath">The path of the file to write.</param>
    /// <param name="content">The text.</param>
    /// <returns>True when the file was written; false when it already held the content.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="filePath"/> is null or empty.</exception>
    public static bool WriteTextFile(
        string filePath,
        string content)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            throw new ArgumentNullException(nameof(filePath));
        }

        return Atc.Helpers.FileHelper.WriteAllTextIfChanged(
            new FileInfo(filePath),
            content ?? string.Empty,
            useLineFeedLineEndings: true);
    }

    /// <summary>
    /// The text with LF line endings only: the comparison of <c>Atc.Helpers.FileHelper.WriteAllTextIfChanged</c>, which
    /// <see cref="WriteTextFile"/> writes through.
    /// </summary>
    private static string ToLineFeedLineEndings(string text)
        => text
            .Replace("\r\n", "\n")
            .Replace('\r', '\n');

    /// <summary>
    /// Whether the text has LF line endings throughout or CRLF throughout (and no lone CR).
    /// </summary>
    private static bool HasUniformLineEndings(string text)
    {
        var cr = 0;
        var lf = 0;
        var crlf = 0;

        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r')
            {
                cr++;
            }
            else if (text[i] == '\n')
            {
                lf++;

                if (i > 0 && text[i - 1] == '\r')
                {
                    crlf++;
                }
            }
        }

        return cr == crlf && (crlf == 0 || crlf == lf);
    }
}