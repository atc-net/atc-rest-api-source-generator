namespace Atc.Rest.Api.SourceGenerator.Tests.Generators;

/// <summary>
/// A schema named like a type the project can already see - through a global using, a global using alias or a
/// namespace that encloses the generated code - is written fully qualified, so the generated code compiles and binds
/// to the model, whatever library types the project imports (a library update that adds a type of the same name
/// included).
/// </summary>
public sealed class ConsumerTypeNameClashTests
{
    /// <summary>
    /// SearchFilter is a request body and a response, Period an enum query parameter: the parameters, results and
    /// client code name both from outside the models namespace
    /// </summary>
    private const string Yaml = """
        openapi: 3.0.3
        info:
          title: Contoso
          version: 1.0.0
        paths:
          /filters:
            post:
              operationId: searchItems
              parameters:
                - name: period
                  in: query
                  required: false
                  schema:
                    $ref: '#/components/schemas/Period'
              requestBody:
                required: true
                content:
                  application/json:
                    schema:
                      $ref: '#/components/schemas/SearchFilter'
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/SearchFilter'
        components:
          schemas:
            SearchFilter:
              type: object
              properties:
                name: { type: string }
            Period:
              type: string
              enum: [day, week]
        """;

    /// <summary>
    /// A library namespace the project imports globally, with types named like the schemas
    /// </summary>
    private const string GlobalUsingOfALibrary = """
        global using Lib.Search;

        namespace Lib.Search
        {
            public sealed class SearchFilter
            {
            }

            public enum Period
            {
                Hour,
            }
        }
        """;

    /// <summary>
    /// A global alias: it is looked up before the types of any using directive, so it would win silently
    /// </summary>
    private const string GlobalUsingAlias = """
        global using SearchFilter = Lib.Other.Thing;
        global using Period = Lib.Other.Kind;

        namespace Lib.Other
        {
            public sealed class Thing
            {
            }

            public enum Kind
            {
                Hour,
            }
        }
        """;

    /// <summary>
    /// Types in a namespace that encloses the generated code (root namespace Contoso.Api): found before any using
    /// </summary>
    private const string EnclosingNamespaceTypes = """
        namespace Contoso
        {
            public sealed class SearchFilter
            {
            }

            public enum Period
            {
                Hour,
            }
        }
        """;

    public static TheoryData<string, string, string, string> Scenarios()
    {
        var data = new TheoryData<string, string, string, string>();

        foreach (var (name, host, rootNamespace) in new[]
                 {
                     ("global using", GlobalUsingOfALibrary, string.Empty),
                     ("global using alias", GlobalUsingAlias, string.Empty),
                     ("enclosing namespace", EnclosingNamespaceTypes, "Contoso.Api"),
                 })
        {
            var namespaceSetting = rootNamespace.Length == 0 ? string.Empty : $"\"namespace\": \"{rootNamespace}\"";
            data.Add(name, host, ".atc-rest-api-server", $"{{ {namespaceSetting} }}");
            data.Add(name, host, ".atc-rest-api-client", $"{{ \"generationMode\": \"EndpointPerOperation\"{(namespaceSetting.Length == 0 ? string.Empty : ", " + namespaceSetting)} }}");
            data.Add(name, host, ".atc-rest-api-client", $"{{ \"generationMode\": \"TypedClient\"{(namespaceSetting.Length == 0 ? string.Empty : ", " + namespaceSetting)} }}");
        }

        return data;
    }

    /// <summary>
    /// Nothing here is named like a schema as the generated code sees it: a generic library type, an unrelated type,
    /// the project's own usings of the generated models and the alias workaround for an earlier clash
    /// </summary>
    private const string NothingClashes = """
        global using Lib.Paging;
        global using Contoso.Generated.Models;
        global using SearchFilter = Contoso.Generated.Models.SearchFilter;

        namespace Lib.Paging
        {
            public sealed class SearchFilter<T>
            {
            }

            public sealed class Cursor
            {
            }
        }
        """;

    [Theory]
    [InlineData(".atc-rest-api-server", "{}")]
    [InlineData(".atc-rest-api-client", """{ "generationMode": "EndpointPerOperation" }""")]
    [InlineData(".atc-rest-api-client", """{ "generationMode": "TypedClient" }""")]
    public void GeneratedCode_IsUnchanged_WhenNoProjectTypeIsNamedLikeASchema(
        string markerFile,
        string marker)
    {
        var withoutHostCode = Generate(markerFile, marker, hostSources: null);
        var withHostCode = Generate(markerFile, marker, [NothingClashes]);

        Assert.Equal(withoutHostCode, withHostCode);

        static List<(string HintName, string Source)> Generate(
            string markerFile,
            string marker,
            IReadOnlyList<string>? hostSources)
            => ErrorResponseBodyRuntimeTests.Generate(
                markerFile == ".atc-rest-api-server" ? new ApiServerGenerator() : new ApiClientGenerator(),
                markerFile,
                marker,
                includeMinimalApi: true,
                Yaml,
                hostSources);
    }

    [Theory]
    [MemberData(nameof(Scenarios))]
    public void GeneratedCode_CompilesBesideProjectTypesNamedLikeItsSchemas(
        string scenario,
        string hostSource,
        string markerFile,
        string marker)
    {
        IIncrementalGenerator generator = markerFile == ".atc-rest-api-server" ? new ApiServerGenerator() : new ApiClientGenerator();
        var sources = ErrorResponseBodyRuntimeTests.Generate(generator, markerFile, marker, includeMinimalApi: true, Yaml, [hostSource]);
        Assert.Contains(sources, s => s.Source.Contains("SearchFilter", StringComparison.Ordinal));
        sources.Add(("Host.cs", hostSource));

        var compilation = CompilationVerificationHarness.CreateCompilation(sources, includeMinimalApi: true);
        var errors = compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => $"{d.Id} {d.Location.SourceTree?.FilePath}: {d.GetMessage(CultureInfo.InvariantCulture)}")
            .ToList();

        Assert.True(errors.Count == 0, $"{scenario}, {markerFile} {marker}:\n" + string.Join("\n", errors));

        // Compiling is not enough: an alias or a type of an enclosing namespace is found first and binds silently
        var misbound = new List<string>();

        foreach (var tree in compilation.SyntaxTrees.Where(t => t.FilePath.EndsWith(".g.cs", StringComparison.Ordinal)))
        {
            var semanticModel = compilation.GetSemanticModel(tree);

            foreach (var name in tree.GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<SimpleNameSyntax>())
            {
                if (name.Identifier.ValueText is "SearchFilter" or "Period" &&
                    semanticModel.GetSymbolInfo(name, TestContext.Current.CancellationToken).Symbol is ITypeSymbol type &&
                    !type.ContainingNamespace.ToDisplayString().Contains(".Generated", StringComparison.Ordinal))
                {
                    misbound.Add($"{Path.GetFileName(tree.FilePath)}: {name.Parent} binds to {type.ToDisplayString()}");
                }
            }
        }

        Assert.True(misbound.Count == 0, $"{scenario}, {markerFile} {marker}:\n" + string.Join("\n", misbound));
    }
}