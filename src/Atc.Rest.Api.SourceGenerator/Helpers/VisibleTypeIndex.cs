namespace Atc.Rest.Api.SourceGenerator.Helpers;

/// <summary>
/// The names a generated file can see by simple name before, or beside, its own models: the types of the project's
/// global using namespaces, its global using aliases, and the types of the namespaces that enclose the generated
/// code. A schema named like one of them is written fully qualified (see
/// <see cref="TypeConflictRegistry.ScanForConflicts"/>), so a library update that adds a type of the same name does not
/// break the generated code or silently rebind it.
/// </summary>
/// <remarks>
/// The root namespace is resolved only once the specification is read, so <see cref="Collect"/> indexes the namespaces
/// that can enclose any root the project can get (<see cref="CandidateRoots"/>: the marker's namespace, a namespace
/// title, a specification file name - with their parents) and the top-level namespaces, and
/// <see cref="NamesVisibleFrom"/> picks the root's. The index is text, so the pipeline step compares by value: a new
/// type elsewhere in the project leaves it, and the generated code, as it is.
/// </remarks>
internal static class VisibleTypeIndex
{
    private const string UsingLine = "using";
    private const string AliasLine = "alias";
    private const string TypeLine = "type";

    /// <summary>
    /// Indexes the project's global usings and aliases, and the simple names of the non-generic types each imported
    /// or possibly enclosing namespace has.
    /// </summary>
    /// <param name="compilation">The project's compilation.</param>
    /// <param name="candidateRoots">The root namespaces the generated code can get, one per line (<see cref="CandidateRoots"/>).</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The index, one entry per line, sorted.</returns>
    public static string Collect(
        Compilation compilation,
        string candidateRoots,
        CancellationToken cancellationToken)
    {
        var lines = new SortedSet<string>(StringComparer.Ordinal);
        var namespaces = new HashSet<string>(StringComparer.Ordinal);

        foreach (var tree in compilation.SyntaxTrees)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (tree.GetRoot(cancellationToken) is not CompilationUnitSyntax unit)
            {
                continue;
            }

            foreach (var directive in unit.Usings)
            {
                if (directive.GlobalKeyword.IsKind(SyntaxKind.None) ||
                    !directive.StaticKeyword.IsKind(SyntaxKind.None))
                {
                    continue;
                }

                // An alias can name any type (a tuple, an array); a using directive names a namespace
                var name = WithoutGlobalPrefix(directive.NamespaceOrType.ToString());

                if (directive.Alias is { } alias)
                {
                    lines.Add($"{AliasLine}\t{alias.Name.Identifier.ValueText}\t{name}");
                }
                else
                {
                    lines.Add($"{UsingLine}\t{name}");
                    namespaces.Add(name);
                }
            }
        }

        foreach (var topLevel in compilation.GlobalNamespace.GetNamespaceMembers())
        {
            namespaces.Add(topLevel.Name);
        }

        foreach (var root in candidateRoots.Split(['\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            namespaces.UnionWith(EnclosingNamespaces(root));
        }

        foreach (var namespaceName in namespaces)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (FindNamespace(compilation, namespaceName) is not { } namespaceSymbol)
            {
                continue;
            }

            foreach (var type in namespaceSymbol.GetTypeMembers())
            {
                if (type.Arity == 0 && compilation.IsSymbolAccessibleWithin(type, compilation.Assembly))
                {
                    lines.Add($"{TypeLine}\t{namespaceName}\t{type.Name}");
                }
            }
        }

        return string.Join("\n", lines);
    }

    /// <summary>
    /// The simple names the code generated under <paramref name="rootNamespace"/> can see besides its own: the types
    /// of the global using namespaces and the alias names - except those that point into the generated code itself
    /// (a consumer's own <c>global using Root.Generated.Models;</c>) - and the types of the namespaces that enclose
    /// <c>{rootNamespace}.Generated</c>.
    /// </summary>
    /// <param name="index">The index <see cref="Collect"/> made.</param>
    /// <param name="rootNamespace">The root namespace of the generated code.</param>
    /// <returns>The names.</returns>
    public static ISet<string> NamesVisibleFrom(
        string index,
        string rootNamespace)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);

        if (string.IsNullOrEmpty(index))
        {
            return names;
        }

        var generatedNamespace = rootNamespace + ".Generated";
        var visibleNamespaces = new HashSet<string>(StringComparer.Ordinal);

        visibleNamespaces.UnionWith(EnclosingNamespaces(rootNamespace));

        var entries = index.Split('\n').Select(line => line.Split('\t')).ToList();
        foreach (var entry in entries)
        {
            if (entry[0] == UsingLine && !IsGenerated(entry[1], generatedNamespace))
            {
                visibleNamespaces.Add(entry[1]);
            }
            else if (entry[0] == AliasLine && !IsGenerated(entry[2], generatedNamespace))
            {
                names.Add(entry[1]);
            }
        }

        foreach (var entry in entries)
        {
            if (entry[0] == TypeLine && visibleNamespaces.Contains(entry[1]))
            {
                names.Add(entry[2]);
            }
        }

        return names;
    }

    /// <summary>
    /// The root namespaces the generated code can get, as <see cref="NamespaceResolver"/> resolves them: each marker's
    /// <c>namespace</c>, each specification file's name and each title that is a namespace. Read from the text alone,
    /// so it is cheap, and more than one is fine - each only widens the index.
    /// </summary>
    /// <param name="specifications">The specification files.</param>
    /// <param name="markers">The marker files.</param>
    /// <returns>The candidates, one per line, sorted.</returns>
    public static string CandidateRoots(
        IEnumerable<YamlFileInfo> specifications,
        IEnumerable<MarkerFileInfo> markers)
    {
        var roots = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var marker in markers)
        {
            if (MarkerNamespaceOf(marker.Content) is { } markerNamespace)
            {
                roots.Add(NamespaceResolver.ToValidNamespace(markerNamespace));
            }
        }

        foreach (var specification in specifications)
        {
            roots.Add(NamespaceResolver.ToValidNamespace(Path.GetFileNameWithoutExtension(specification.Path)));

            foreach (var title in TitlesOf(specification.Content))
            {
                if (NamespaceResolver.TryGetNamespaceFromTitle(title) is { } fromTitle)
                {
                    roots.Add(fromTitle);
                }
            }
        }

        return string.Join("\n", roots);
    }

    private static bool IsGenerated(
        string name,
        string generatedNamespace)
        => name.Equals(generatedNamespace, StringComparison.Ordinal) ||
           name.StartsWith(generatedNamespace + ".", StringComparison.Ordinal);

    private static string WithoutGlobalPrefix(string name)
        => name.StartsWith("global::", StringComparison.Ordinal)
            ? name.Substring("global::".Length)
            : name;

    /// <summary>
    /// Contoso and Contoso.Api for Contoso.Api: the namespaces that enclose Contoso.Api.Generated.*
    /// </summary>
    private static IEnumerable<string> EnclosingNamespaces(string rootNamespace)
    {
        var parts = rootNamespace.Split('.');
        for (var i = 1; i <= parts.Length; i++)
        {
            yield return string.Join(".", parts, 0, i);
        }
    }

    private static string? MarkerNamespaceOf(string content)
    {
        try
        {
            using var document = JsonDocument.Parse(content, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("namespace", out var value) ||
                value.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(value.GetString()))
            {
                return null;
            }

            return value.GetString()!.Trim();
        }
        catch (JsonException)
        {
            // The generation reports a marker that is no JSON
            return null;
        }
    }

    /// <summary>
    /// Every "title: X" (YAML) or "title": "X" (JSON, one line or many) value: the document's and the schemas' - any
    /// extra one only widens the index. The value ends at its quote, the line's end or the next JSON member; a title that
    /// is no namespace ("Swagger Petstore") is left out by NamespaceResolver.TryGetNamespaceFromTitle
    /// </summary>
    private static IEnumerable<string> TitlesOf(string content)
    {
        const string Key = "title";
        for (var at = content.IndexOf(Key, StringComparison.Ordinal); at >= 0; at = content.IndexOf(Key, at + Key.Length, StringComparison.Ordinal))
        {
            var position = SkipWhile(content, at + Key.Length, c => c is '"' or '\'' or ' ' or '\t');
            if (position >= content.Length || content[position] != ':')
            {
                continue;
            }

            var start = SkipWhile(content, position + 1, c => c is '"' or '\'' or ' ' or '\t');
            var end = SkipWhile(content, start, c => c is not ('"' or '\'' or ',' or '}' or '\r' or '\n'));
            if (end > start)
            {
                yield return content.Substring(start, end - start).Trim();
            }
        }
    }

    private static int SkipWhile(
        string text,
        int position,
        Func<char, bool> predicate)
    {
        while (position < text.Length && predicate(text[position]))
        {
            position++;
        }

        return position;
    }

    private static INamespaceSymbol? FindNamespace(
        Compilation compilation,
        string namespaceName)
    {
        INamespaceSymbol? current = compilation.GlobalNamespace;

        foreach (var part in namespaceName.Split('.'))
        {
            current = current?.GetNamespaceMembers().FirstOrDefault(n => string.Equals(n.Name, part, StringComparison.Ordinal));
            if (current is null)
            {
                return null;
            }
        }

        return current;
    }
}