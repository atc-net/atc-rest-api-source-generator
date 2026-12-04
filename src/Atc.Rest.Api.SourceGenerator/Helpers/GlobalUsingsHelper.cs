namespace Atc.Rest.Api.SourceGenerator.Helpers;

/// <summary>
/// Helpers for managing GlobalUsings.cs files in domain projects.
/// </summary>
[SuppressMessage("", "RS1035:The symbol 'File' is banned for use by analyzers: Do not do file IO in analyzers", Justification = "OK.")]
internal static class DomainGlobalUsingsHelper
{
    /// <summary>
    /// Ensures GlobalUsings.cs at the project root contains proper usings for handlers.
    /// Updates the file by adding missing usings while preserving existing content.
    /// </summary>
    public static void EnsureUpdated(
        string projectRootDirectory,
        HashSet<string> discoveredInterfaceNamespaces,
        string rootNamespace,
        List<string> pathSegments,
        OpenApiDocument openApiDoc,
        ServerDomainConfig config,
        List<string>? staleDetectionPathSegments = null)
    {
        var globalUsingsPath = Path.Combine(projectRootDirectory, "GlobalUsings.cs");
        var requiredUsings = BuildRequiredUsings(discoveredInterfaceNamespaces, rootNamespace, pathSegments, openApiDoc, config.InjectLogger, config.InjectTracing);
        var existingContent = File.Exists(globalUsingsPath)
            ? File.ReadAllText(globalUsingsPath)
            : string.Empty;

        // Write file using helper (ensures proper newline handling)
        if (Merge(existingContent, requiredUsings, rootNamespace, staleDetectionPathSegments ?? pathSegments, openApiDoc, config.RemoveNamespaceGroupSeparatorInGlobalUsings) is { } content)
        {
            ScaffoldFileWriter.Write(globalUsingsPath, content);
        }
    }

    /// <summary>
    /// The GlobalUsings.cs content with the required usings added and this generator's stale ones removed - a pure
    /// function of the file's current content.
    /// </summary>
    /// <param name="existingContent">The file's content, empty when there is none.</param>
    /// <param name="requiredUsings">The global usings the handlers need.</param>
    /// <param name="rootNamespace">The root namespace of the generated code.</param>
    /// <param name="stalePathSegments">The path segments whose generated namespaces are this project's.</param>
    /// <param name="openApiDoc">The OpenAPI document.</param>
    /// <param name="removeNamespaceGroupSeparator">Whether no blank line separates the namespace groups.</param>
    /// <returns>The content to write, or <see langword="null"/> when the file is as it should be.</returns>
    public static string? Merge(
        string existingContent,
        HashSet<string> requiredUsings,
        string rootNamespace,
        IReadOnlyCollection<string> stalePathSegments,
        OpenApiDocument openApiDoc,
        bool removeNamespaceGroupSeparator)
    {
        // Parse existing global usings, separating stale generator-owned entries from
        // anything else (hand-written usings stay untouched). Stale-detection is keyed
        // to the current OpenAPI path segments — a namespace whose middle segment isn't
        // in this project's spec cannot be stale output from this project's generator.
        // The raw (unresolved) segments are used here so entries written before a segment
        // collapsed away are still recognized as this generator's output and pruned.
        var currentPathSegments = new HashSet<string>(stalePathSegments, StringComparer.OrdinalIgnoreCase);
        var existingUsings = new HashSet<string>(StringComparer.Ordinal);
        var staleGeneratedUsings = new HashSet<string>(StringComparer.Ordinal);

        foreach (var line in existingContent.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = line.Trim();
            if (!trimmed.StartsWith("global using ", StringComparison.Ordinal))
            {
                continue;
            }

            if (IsStaleGeneratedUsing(trimmed, rootNamespace, currentPathSegments, openApiDoc, out var replacement))
            {
                staleGeneratedUsings.Add(trimmed);

                // A collapsed path segment yields a corrected namespace that still needs to be
                // imported (notably `.Models`, which `BuildRequiredUsings` never emits for domain
                // projects). Carrying it over keeps the user's model types resolvable.
                if (replacement is not null)
                {
                    existingUsings.Add(replacement);
                }
            }
            else
            {
                existingUsings.Add(trimmed);
            }
        }

        // Find missing usings
        var missingUsings = requiredUsings
            .Except(existingUsings, StringComparer.Ordinal)
            .ToList();

        // Check if file ends with newline
        var endsWithNewline = existingContent.Length > 0 &&
            (existingContent.EndsWith("\n", StringComparison.Ordinal) ||
             existingContent.EndsWith("\r", StringComparison.Ordinal));

        // If nothing to add, no stale entries to remove, and file ends with newline, skip
        if (missingUsings.Count == 0 && staleGeneratedUsings.Count == 0 && endsWithNewline)
        {
            return null;
        }

        // If nothing to add and no stale entries, just fix newline
        if (missingUsings.Count == 0 && staleGeneratedUsings.Count == 0)
        {
            return existingContent;
        }

        // Merge all usings (existing + required, excluding stale) and re-sort the entire file
        var allUsings = new HashSet<string>(existingUsings, StringComparer.Ordinal);

        foreach (var required in requiredUsings)
        {
            allUsings.Add(required);
        }

        // Sort and format global usings with namespace grouping
        return UsingStatementHelper.SortGlobalUsings(
            allUsings,
            removeNamespaceGroupSeparator);
    }

    /// <summary>
    /// Suffixes this helper emits via <see cref="PathSegmentHelper.GetSegmentUsings"/>.
    /// Stale-detection is restricted to entries that match one of these shapes; any other
    /// `.Generated.*` namespace (e.g. third-party API client packages whose namespace
    /// contains `.Generated.` — `Contoso.Data.Insights.ApiClient.Generated.Endpoints.Accounts`)
    /// is treated as hand-written and left alone.
    /// </summary>
    private static readonly string[] GeneratedSuffixes =
    [
        ".Handlers",
        ".Parameters",
        ".Results",
        ".Models",
    ];

    /// <summary>
    /// Builds the set of required global using directives based on discovered namespaces,
    /// path segments, and the OpenAPI document. This is a pure function with no filesystem access.
    /// </summary>
    public static HashSet<string> BuildRequiredUsings(
        HashSet<string> discoveredInterfaceNamespaces,
        string rootNamespace,
        List<string> pathSegments,
        OpenApiDocument openApiDoc,
        bool injectLogger = false,
        bool injectTracing = false)
    {
        var requiredUsings = new HashSet<string>(StringComparer.Ordinal)
        {
            "global using System;",
            "global using System.Threading;",
            "global using System.Threading.Tasks;",
        };

        if (injectTracing)
        {
            requiredUsings.Add("global using System.Diagnostics;");
        }

        if (injectLogger)
        {
            requiredUsings.Add("global using Microsoft.Extensions.Logging;");
        }

        // Beside other segments, a segment that resolved away has "{root}.Generated" to itself; it is the empty one
        var hasNamedSegments = pathSegments.Exists(s => !string.IsNullOrEmpty(s));
        var generatedRoot = $"{rootNamespace}.Generated";

        // Use discovered interface namespaces if available
        if (discoveredInterfaceNamespaces.Count > 0)
        {
            // Add discovered namespaces and their related Parameters/Results namespaces
            foreach (var ns in discoveredInterfaceNamespaces.OrderBy(s => s, StringComparer.Ordinal))
            {
                requiredUsings.Add($"global using {ns};");

                // Derive Parameters and Results namespaces from Handlers namespace
                if (ns.EndsWith(".Handlers", StringComparison.Ordinal))
                {
                    var baseNs = ns.Substring(0, ns.Length - ".Handlers".Length);

                    // Extract segment name from namespace to check if it has parameters/results
                    var segments = baseNs.Split('.');
                    var segmentName = string.Equals(baseNs, generatedRoot, StringComparison.Ordinal) || segments.Length == 0
                        ? string.Empty
                        : segments[segments.Length - 1];
                    var namespaces = NamespacesOf(openApiDoc, rootNamespace, segmentName, hasNamedSegments);

                    if (namespaces.HasParameters)
                    {
                        requiredUsings.Add($"global using {baseNs}.Parameters;");
                    }

                    if (namespaces.HasResults)
                    {
                        requiredUsings.Add($"global using {baseNs}.Results;");
                    }
                }
            }
        }
        else
        {
            // Fall back to path segment usings (sorted), conditionally based on OpenAPI spec
            var sortedSegments = pathSegments
                .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var segment in sortedSegments)
            {
                var namespaces = NamespacesOf(openApiDoc, rootNamespace, segment, hasNamedSegments);

                // Add conditional segment usings (exclude Models for domain handlers)
                foreach (var usingDirective in PathSegmentHelper.GetSegmentUsings(
                    rootNamespace, segment, namespaces, includeModels: false, isGlobalUsing: true))
                {
                    requiredUsings.Add(usingDirective);
                }
            }
        }

        return requiredUsings;
    }

    /// <summary>
    /// The namespaces a segment's operations have. The empty segment is "{root}.Generated": the whole document when it
    /// is the only one, and otherwise the segments that resolved away into it (one named like the API) - not the
    /// other segments, whose parameters live in their own namespaces.
    /// </summary>
    private static PathSegmentNamespaces NamespacesOf(
        OpenApiDocument openApiDoc,
        string rootNamespace,
        string segment,
        bool hasNamedSegments)
    {
        if (!string.IsNullOrEmpty(segment) || !hasNamedSegments)
        {
            return PathSegmentHelper.GetPathSegmentNamespaces(openApiDoc, segment);
        }

        var resolvedAway = PathSegmentHelper
            .GetUniquePathSegments(openApiDoc)
            .Where(s => PathSegmentHelper.ResolveEffectivePathSegment(openApiDoc, rootNamespace, s) is null)
            .Select(s => PathSegmentHelper.GetPathSegmentNamespaces(openApiDoc, s))
            .ToList();

        return new PathSegmentNamespaces(
            HasHandlers: resolvedAway.Exists(n => n.HasHandlers),
            HasResults: resolvedAway.Exists(n => n.HasResults),
            HasParameters: resolvedAway.Exists(n => n.HasParameters),
            HasModels: resolvedAway.Exists(n => n.HasModels));
    }

    /// <summary>
    /// Returns true for `global using {someRoot}.Generated.{Segment}.{Handlers|Parameters|Results|Models};`
    /// lines whose `{someRoot}` differs from the current <paramref name="rootNamespace"/>
    /// AND whose `{Segment}` matches a path segment in the current OpenAPI spec.
    /// Such entries originated from a previous (buggy or reconfigured) generator run and now
    /// point at a namespace that no longer exists in the contracts assembly. Hand-written
    /// usings, alias usings (`global using X = Y;`), `static` usings, third-party
    /// namespaces that merely contain `.Generated.` in their path, and entries whose
    /// middle segment is not owned by this project's spec are not pruned.
    /// </summary>
    private static bool IsStaleGeneratedUsing(
        string globalUsingLine,
        string rootNamespace,
        HashSet<string> currentPathSegments,
        OpenApiDocument openApiDoc,
        out string? replacement)
    {
        replacement = null;

        if (string.IsNullOrEmpty(rootNamespace))
        {
            return false;
        }

        const string prefix = "global using ";
        if (!globalUsingLine.StartsWith(prefix, StringComparison.Ordinal) ||
            !globalUsingLine.EndsWith(";", StringComparison.Ordinal))
        {
            return false;
        }

        var ns = globalUsingLine
            .Substring(prefix.Length, globalUsingLine.Length - prefix.Length - 1)
            .Trim();

        // Skip alias usings (`X = Y.Z`) and static usings (`static Y.Z`) — those are
        // intentional user constructs. Only plain namespace imports are candidates.
        if (ns.IndexOf('=') >= 0 ||
            ns.StartsWith("static ", StringComparison.Ordinal))
        {
            return false;
        }

        // Only consider entries shaped *exactly* like `{someRoot}.Generated.{Segment}.{Suffix}`
        // — that is the shape `PathSegmentHelper.GetSegmentUsings` emits. Both the `.Generated.`
        // infix AND a known terminal suffix must match, AND the part between them must be a
        // single dot-free segment. Anything deeper (e.g. `Vendor.Pkg.Generated.Foo.Bar.Handlers`)
        // is third-party and must survive even if the suffix happens to match.
        const string generatedInfix = ".Generated.";
        var generatedIndex = ns.IndexOf(generatedInfix, StringComparison.Ordinal);
        if (generatedIndex < 0)
        {
            return false;
        }

        string? matchedSuffix = null;

        foreach (var suffix in GeneratedSuffixes)
        {
            if (ns.EndsWith(suffix, StringComparison.Ordinal))
            {
                matchedSuffix = suffix;
                break;
            }
        }

        if (matchedSuffix is null)
        {
            return false;
        }

        var middleStart = generatedIndex + generatedInfix.Length;
        var middleLength = ns.Length - middleStart - matchedSuffix.Length;
        if (middleLength <= 0)
        {
            return false;
        }

        var middle = ns.Substring(middleStart, middleLength);
        if (middle.IndexOf('.') >= 0)
        {
            return false;
        }

        // Only prune when {Segment} corresponds to a path segment in this project's
        // current OpenAPI spec. Without this check, third-party API clients (themselves
        // produced by this same generator and consumed via NuGet) — e.g.
        // `Vendor.ApiClient.Generated.Foo.Models` — would be incorrectly pruned because
        // they share the exact `{root}.Generated.{Single}.{Suffix}` shape.
        // The realistic stale scenario (user renamed their contracts namespace) keeps
        // the same OpenAPI segments, so this narrowing preserves the intended behavior.
        if (!currentPathSegments.Contains(middle))
        {
            return false;
        }

        var existingRoot = ns.Substring(0, generatedIndex);
        if (!string.Equals(existingRoot, rootNamespace, StringComparison.Ordinal))
        {
            return true;
        }

        // Same root, so the entry is this project's own output. It is still stale when the
        // segment has since collapsed away (a lone, redundant path segment is dropped from the
        // emitted namespace), leaving `{root}.Generated.{Segment}.{Suffix}` pointing at a
        // namespace the contracts assembly no longer declares.
        var effectiveSegment = PathSegmentHelper.ResolveEffectivePathSegment(openApiDoc, rootNamespace, middle);
        if (string.Equals(effectiveSegment, middle, StringComparison.Ordinal))
        {
            return false;
        }

        replacement = string.IsNullOrEmpty(effectiveSegment)
            ? $"global using {rootNamespace}.Generated{matchedSuffix};"
            : $"global using {rootNamespace}.Generated.{effectiveSegment}{matchedSuffix};";

        return true;
    }
}