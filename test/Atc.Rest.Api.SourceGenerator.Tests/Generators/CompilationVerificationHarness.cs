namespace Atc.Rest.Api.SourceGenerator.Tests.Generators;

/// <summary>
/// Shared compilation/emit infrastructure for the source-generator tests. Runs a generator
/// over a scenario's YAML + marker file, compiles the generated output as a real assembly, and
/// (optionally) loads it so tests can invoke the emitted types over real wire bytes.
/// </summary>
internal static class CompilationVerificationHarness
{
    /// <summary>
    /// Runs the typed C# client generator for a scenario and returns the generated sources.
    /// </summary>
    public static List<(string HintName, string Source)> RunClient(
        string scenarioName,
        string yamlFileName)
        => RunGenerator(
            new ApiClientGenerator(),
            scenarioName,
            yamlFileName,
            ".atc-rest-api-client",
            "Client-Typed",
            references: GetMinimalClientReferences()).GeneratedSources;

    /// <summary>
    /// Runs the server generator for a scenario (with full references) and returns the generated sources.
    /// </summary>
    public static List<(string HintName, string Source)> RunServer(
        string scenarioName,
        string yamlFileName)
        => RunGenerator(
            new ApiServerGenerator(),
            scenarioName,
            yamlFileName,
            ".atc-rest-api-server",
            "Server",
            useFullReferences: true).GeneratedSources;

    /// <summary>
    /// Runs a generator over a scenario and returns both the generator diagnostics and the
    /// generated sources (hint name + source text).
    /// </summary>
    public static (ImmutableArray<Diagnostic> Diagnostics, List<(string HintName, string Source)> GeneratedSources) RunGenerator(
        IIncrementalGenerator generator,
        string scenarioName,
        string yamlFileName,
        string markerFileName,
        string masterFolder,
        bool useFullReferences = false,
        string assemblyName = "TestAssembly",
        string? markerDirectoryOverride = null,
        string? defaultMarkerContent = null,
        Func<string, string>? markerTransform = null,
        IReadOnlyList<(string Path, string Content)>? extraFiles = null,
        Func<string, string>? yamlTransform = null,
        IReadOnlyList<MetadataReference>? references = null)
    {
        var yamlPath = GetScenarioPath(scenarioName, yamlFileName);
        var yamlContent = File.ReadAllText(yamlPath);

        if (yamlTransform is not null)
        {
            yamlContent = yamlTransform(yamlContent.Replace("\r\n", "\n", StringComparison.Ordinal));
        }

        var markerPath = Path.Combine(
            Path.GetDirectoryName(yamlPath),
            masterFolder,
            markerFileName);
        var markerContent = File.Exists(markerPath) ? File.ReadAllText(markerPath) : defaultMarkerContent ?? "{}";

        if (markerTransform is not null)
        {
            markerContent = markerTransform(markerContent);
        }

        // The server-domain generator writes handler scaffolds as physical files next to the marker
        // file rather than emitting them as source. Giving the marker an absolute path lets a caller
        // choose where those land, so they can be read back instead of polluting the test output.
        var markerAdditionalTextPath = markerDirectoryOverride is null
            ? markerFileName
            : Path.Combine(markerDirectoryOverride, markerFileName);

        // A multi-part specification is the base file plus its "{Base}_{Part}.yaml" files, as in a project.
        var partFiles = new DirectoryInfo(Path.GetDirectoryName(yamlPath))
            .EnumerateFiles(Path.GetFileNameWithoutExtension(yamlFileName) + "_*.yaml")
            .OrderBy(f => f.Name, StringComparer.Ordinal)
            .Select(f => (AdditionalText)new InMemoryAdditionalText(f.Name, File.ReadAllText(f.FullName)));

        // A scenario's overlays (*.overlay.yaml next to the specification) are AdditionalFiles like in a project, next to
        // the marker that lists them
        var overlayFiles = new DirectoryInfo(Path.GetDirectoryName(yamlPath))
            .EnumerateFiles("*.overlay.yaml")
            .OrderBy(f => f.Name, StringComparer.Ordinal)
            .Select(f => (AdditionalText)new InMemoryAdditionalText(
                markerDirectoryOverride is null ? f.Name : Path.Combine(markerDirectoryOverride, f.Name),
                File.ReadAllText(f.FullName)));

        var additionalTexts = ImmutableArray.Create<AdditionalText>(
                new InMemoryAdditionalText(yamlFileName, yamlContent),
                new InMemoryAdditionalText(markerAdditionalTextPath, markerContent))
            .AddRange(partFiles)
            .AddRange(overlayFiles)
            .AddRange((extraFiles ?? []).Select(f => (AdditionalText)new InMemoryAdditionalText(f.Path, f.Content)));

        // The server generator gates on ASP.NET Core references being present; supply the
        // full reference set when the caller needs the generator to actually emit output.
        var compilation = CSharpCompilation.Create(
            assemblyName,
            references: references ?? (useFullReferences
                ? GetFullFrameworkReferences(ScenarioReferencesMinimalApi(scenarioName))
                : GetMinimalReferences()),
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var driver = CSharpGeneratorDriver
            .Create(generator)
            .AddAdditionalTexts(additionalTexts);

        driver = (CSharpGeneratorDriver)driver.RunGeneratorsAndUpdateCompilation(
            compilation, out _, out var generatorDiagnostics, CancellationToken.None);

        ThrowOnGeneratorCrash(generatorDiagnostics);

        var result = driver.GetRunResult();
        var generatedSources = result.GeneratedTrees
            .Select(t => (t.FilePath, t.GetText().ToString()))
            .ToList();

        return (generatorDiagnostics, generatedSources);
    }

    /// <summary>
    /// Fails with the generator's own message when a generator caught an exception: it then reports it and stops,
    /// so only part of the files are generated - a test that went on would fail on a missing type or file instead.
    /// </summary>
    /// <param name="diagnostics">The diagnostics of the generator run.</param>
    public static void ThrowOnGeneratorCrash(
        IEnumerable<Diagnostic> diagnostics)
    {
        var crashes = diagnostics
            .Where(d => d.Id is RuleIdentifiers.ServerGenerationError
                or RuleIdentifiers.ClientGenerationError
                or RuleIdentifiers.HandlerScaffoldGenerationError
                or RuleIdentifiers.EndpointInjectionGenerationError)
            .Select(d => $"{d.Id}: {d.GetMessage(CultureInfo.InvariantCulture)}")
            .ToList();

        if (crashes.Count > 0)
        {
            throw new InvalidOperationException(
                "The generator stopped part way:\n  " + string.Join("\n  ", crashes));
        }
    }

    /// <summary>
    /// Compiles the generated sources as a real C# assembly and returns any compile errors.
    /// Supplies the host project's ImplicitUsings (which generated code assumes) and the full
    /// framework + ASP.NET Core + Atc.Rest.Client reference set.
    /// </summary>
    public static List<string> CompileGeneratedSources(
        List<(string HintName, string Source)> generatedSources,
        bool includeMinimalApi = false,
        IReadOnlyList<MetadataReference>? references = null)
    {
        var compilation = CreateCompilation(generatedSources, includeMinimalApi, references: references);

        return compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.ToString())
            .ToList();
    }

    /// <summary>
    /// Compiles the generated sources the way a strict consumer does - nullable enabled and XML documentation
    /// checked - and returns the compiler warnings. A consumer that builds with <c>TreatWarningsAsErrors</c>
    /// cannot build at all when generated code warns.
    /// </summary>
    public static List<string> CompileGeneratedSourcesForWarnings(
        List<(string HintName, string Source)> generatedSources,
        bool includeMinimalApi = false)
    {
        var compilation = CreateCompilation(generatedSources, includeMinimalApi, DocumentationMode.Diagnose);

        return compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Warning)
            .Select(d => d.ToString())
            .ToList();
    }

    /// <summary>
    /// Compiles the generated sources to an in-memory assembly and loads it, asserting the
    /// emit succeeded. Used by wire-byte round-trip tests that invoke emitted types via reflection.
    /// </summary>
    public static Assembly EmitAndLoad(
        List<(string HintName, string Source)> generatedSources,
        bool includeMinimalApi = false)
    {
        var compilation = CreateCompilation(generatedSources, includeMinimalApi);

        using var ms = new MemoryStream();
        var emitResult = compilation.Emit(ms, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(
            emitResult.Success,
            "Emit failed:\n" + string.Join(
                "\n",
                emitResult.Diagnostics
                    .Where(d => d.Severity == DiagnosticSeverity.Error)
                    .Select(d => d.ToString())));

        return Assembly.Load(ms.ToArray());
    }

    /// <summary>
    /// The minimal reference set plus Atc.Rest.Client: a client project as the samples have it, so a client that uploads
    /// a file or uses the Result style is generated (without the package that is ATC_API_DEP014).
    /// </summary>
    public static List<MetadataReference> GetMinimalClientReferences()
        => [.. GetMinimalReferences(), .. GetFullFrameworkReferences().Where(r => r is PortableExecutableReference pe && string.Equals(Path.GetFileName(pe.FilePath), "Atc.Rest.Client.dll", StringComparison.OrdinalIgnoreCase))];

    public static List<MetadataReference> GetMinimalReferences()
    {
        var references = new List<MetadataReference>();
        var assemblyPath = Path.GetDirectoryName(typeof(object).Assembly.Location);

        references.Add(MetadataReference.CreateFromFile(typeof(object).Assembly.Location));
        references.Add(MetadataReference.CreateFromFile(Path.Combine(assemblyPath, "System.Runtime.dll")));
        references.Add(MetadataReference.CreateFromFile(Path.Combine(assemblyPath, "System.Collections.dll")));
        references.Add(MetadataReference.CreateFromFile(Path.Combine(assemblyPath, "System.Linq.dll")));
        references.Add(MetadataReference.CreateFromFile(Path.Combine(assemblyPath, "netstandard.dll")));

        return references;
    }

    /// <summary>
    /// Full reference set: every assembly the test host can see (the trusted-platform-assemblies
    /// list), which includes the BCL, the ASP.NET Core shared framework, and Atc.Rest.Client —
    /// so generated code compiles for real.
    /// <para>
    /// <c>Atc.Rest.MinimalApi</c> is left out unless <paramref name="includeMinimalApi"/> is set:
    /// the server generator switches every <c>"Auto"</c> MinimalApi mode on when it sees that
    /// assembly, so exposing it to all scenarios would change their output wholesale.
    /// </para>
    /// </summary>
    public static List<MetadataReference> GetFullFrameworkReferences(
        bool includeMinimalApi = false)
        => [.. FullFrameworkReferences.Value.Where(r => includeMinimalApi || !IsMinimalApiAssembly(r))];

    /// <summary>
    /// The full reference set without the assemblies whose file name starts with one of the prefixes - a project that
    /// does not reference a package.
    /// </summary>
    public static List<MetadataReference> GetFullFrameworkReferencesWithout(
        params string[] assemblyNamePrefixes)
        => [
            .. GetFullFrameworkReferences()
            .Where(r => r is not PortableExecutableReference pe ||
                        !assemblyNamePrefixes.Any(p => Path.GetFileNameWithoutExtension(pe.FilePath ?? string.Empty).StartsWith(p, StringComparison.OrdinalIgnoreCase))),
        ];

    /// <summary>
    /// Whether a scenario stands for a project that references <c>Atc.Rest.MinimalApi</c>, which
    /// it declares by setting any MinimalApi mode in its Server marker to <c>"Enabled"</c> - the
    /// same promise a consumer makes with that value.
    /// </summary>
    public static bool ScenarioReferencesMinimalApi(string scenarioName)
    {
        var markerPath = GetScenarioPath(scenarioName, Path.Combine("Server", ".atc-rest-api-server"));
        if (!File.Exists(markerPath))
        {
            return false;
        }

        using var document = JsonDocument.Parse(File.ReadAllText(markerPath));

        return MinimalApiModeProperties.Any(name =>
            document.RootElement.TryGetProperty(name, out var value) &&
            value.ValueKind == JsonValueKind.String &&
            string.Equals(value.GetString(), "Enabled", StringComparison.OrdinalIgnoreCase));
    }

    public static string GetScenarioPath(
        string scenarioName,
        string fileName)
    {
        var testDir = AppContext.BaseDirectory;
        return Path.GetFullPath(
            Path.Combine(testDir, "..", "..", "..", "..", "Scenarios", scenarioName, fileName));
    }

    private const string MinimalApiAssemblyFileName = "Atc.Rest.MinimalApi.dll";

    /// <summary>
    /// One reference per assembly for the whole run: a reference carries its parsed metadata, so every compilation
    /// after the first reuses it instead of reading two hundred assemblies again
    /// </summary>
    private static readonly Lazy<List<MetadataReference>> FullFrameworkReferences = new(
        () => ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))
            .Split(Path.PathSeparator)
            .Where(p => p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToList(),
        LazyThreadSafetyMode.ExecutionAndPublication);

    private static readonly string[] MinimalApiModeProperties =
    [
        "useMinimalApiPackage",
        "useValidationFilter",
        "useGlobalErrorHandler",
    ];

    internal static CSharpCompilation CreateCompilation(
        List<(string HintName, string Source)> generatedSources,
        bool includeMinimalApi = false,
        DocumentationMode documentationMode = DocumentationMode.Parse,
        IReadOnlyList<MetadataReference>? references = null)
    {
        var parseOptions = CSharpParseOptions.Default.WithDocumentationMode(documentationMode);

        // No implicit usings: a generated file (*.g.cs) compiles in a project with ImplicitUsings off too. A test's own
        // code beside it (a probe standing in for the consumer's) gets them in its own file only - never global, so
        // they cannot cover for a generated file
        var trees = generatedSources
            .Select(s => CSharpSyntaxTree.ParseText(
                SourceText.From(
                    s.HintName.EndsWith(".g.cs", StringComparison.Ordinal) ? s.Source : ImplicitUsingsHelper.AddImplicitUsings(s.Source),
                    Encoding.UTF8),
                parseOptions,
                path: s.HintName,
                TestContext.Current.CancellationToken))
            .ToList();

        trees.AddRange(CreateFrameworkRootDecoys(trees, parseOptions));

        return CSharpCompilation.Create(
            "GeneratedCodeCompileTest",
            trees,
            references ?? GetFullFrameworkReferences(includeMinimalApi),
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
    }

    /// <summary>
    /// The root namespaces generated code names types under. A path segment can carry the same name (<c>/system</c>
    /// gives <c>{Root}.Generated.System</c>), and inside <c>{Root}.Generated</c> that namespace hides the framework's,
    /// so generated code must write them <c>global::</c>-qualified.
    /// </summary>
    private static readonly string[] FrameworkRootNamespaces = ["System", "Microsoft", "Atc"];

    private static bool IsMinimalApiAssembly(MetadataReference reference)
        => string.Equals(Path.GetFileName(reference.Display), MinimalApiAssemblyFileName, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Declares <c>N.System</c>, <c>N.Microsoft</c> and <c>N.Atc</c> for every namespace <c>N</c> the generated files
    /// declare, the way a path segment named like one does. Every scenario then fails to compile on a framework type
    /// the generated code names without <c>global::</c>, whatever its own path segments are.
    /// </summary>
    private static IEnumerable<SyntaxTree> CreateFrameworkRootDecoys(
        IEnumerable<SyntaxTree> trees,
        CSharpParseOptions parseOptions)
    {
        var namespaces = trees
            .Where(t => t.FilePath.EndsWith(".g.cs", StringComparison.Ordinal))
            .SelectMany(t => t.GetRoot().DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>())
            .Select(n => n.Name.ToString())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();

        if (namespaces.Count == 0)
        {
            yield break;
        }

        var source = new StringBuilder();

        foreach (var ns in namespaces)
        {
            foreach (var root in FrameworkRootNamespaces)
            {
                source.Append("namespace ").Append(ns).Append('.').Append(root)
                    .AppendLine(" { internal static class FrameworkRootDecoy { } }");
            }
        }

        yield return CSharpSyntaxTree.ParseText(
            SourceText.From(source.ToString(), Encoding.UTF8),
            parseOptions,
            path: "FrameworkRootDecoys.cs");
    }

    /// <summary>
    /// In-memory AdditionalText for generator driver tests.
    /// </summary>
    public sealed class InMemoryAdditionalText(
        string path,
        string content) : AdditionalText
    {
        private readonly SourceText sourceText = SourceText.From(content, Encoding.UTF8);

        public override string Path { get; } = path;

        public override SourceText GetText(
            CancellationToken cancellationToken = default)
            => sourceText;
    }
}