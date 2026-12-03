namespace Atc.Rest.Api.SourceGenerator.Tests.Helpers;

public sealed class VisibleTypeIndexTests
{
    [Fact]
    public void NamesVisibleFrom_TakesGlobalUsingTypesAliasesAndEnclosingNamespaceTypes()
    {
        var names = NamesVisibleFrom(
            "Contoso.Api",
            """
            global using Lib.Search;
            global using Shape = Lib.Other.Thing;
            global using Pair = (int Left, int Right);

            namespace Lib.Search
            {
                public sealed class SearchFilter { }
                public enum Period { Day }
            }

            namespace Lib.Other
            {
                public sealed class Thing { }
                public sealed class NotImported { }
            }

            namespace Contoso
            {
                public sealed class Tenant { }
            }

            namespace Contoso.Api
            {
                internal sealed class Device { }
            }

            namespace Contoso.Api.Domain
            {
                public sealed class Handler { }
            }
            """);

        Assert.Equal(["Device", "Pair", "Period", "SearchFilter", "Shape", "Tenant"], names.Order(StringComparer.Ordinal), StringComparer.Ordinal);
    }

    [Fact]
    public void NamesVisibleFrom_SkipsGenericTypesAndUsingsThatAreNotGlobalOrAreStatic()
    {
        var names = NamesVisibleFrom(
            "Contoso",
            """
            global using Lib.Paging;
            global using static Lib.Statics.Holder;
            using Lib.Local;

            namespace Lib.Paging
            {
                public sealed class Page<T> { }
            }

            namespace Lib.Statics
            {
                public static class Holder { }
                public sealed class Nested { }
            }

            namespace Lib.Local
            {
                public sealed class SearchFilter { }
            }
            """);

        Assert.Empty(names);
    }

    [Fact]
    public void NamesVisibleFrom_SkipsUsingsAndAliasesThatPointIntoTheGeneratedCode()
    {
        // A consumer's own usings of the generated models, and the alias workaround for an earlier clash
        var names = NamesVisibleFrom(
            "Contoso",
            """
            global using Contoso.Generated.Models;
            global using global::Contoso.Generated.Pets.Models;
            global using SearchFilter = Contoso.Generated.Models.SearchFilter;

            namespace Contoso.Generated.Models
            {
                public sealed partial class Pet { }
            }
            """);

        Assert.Empty(names);
    }

    [Fact]
    public void Collect_IndexesOnlyTheNamespacesThatCanEncloseACandidateRoot()
    {
        // A type added elsewhere in the project must leave the index - and so the generated code - as it is
        var compilation = CSharpCompilation.Create(
            "Host",
            [CSharpSyntaxTree.ParseText("namespace Contoso.Unrelated { public class Nothing { } }", cancellationToken: TestContext.Current.CancellationToken)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var withoutTheType = CSharpCompilation.Create(
            "Host",
            [],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        Assert.Equal(
            VisibleTypeIndex.Collect(withoutTheType, "Contoso.Api", TestContext.Current.CancellationToken),
            VisibleTypeIndex.Collect(compilation, "Contoso.Api", TestContext.Current.CancellationToken));
    }

    [Fact]
    public void CandidateRoots_AreTheMarkerNamespacesTheFileNamesAndTheNamespaceTitles()
    {
        var roots = VisibleTypeIndex.CandidateRoots(
            [
                new YamlFileInfo("/specs/pet-store.yaml", "openapi: 3.0.3\ninfo:\n  title: Swagger Petstore\n  version: 1.0.0\n"),
                new YamlFileInfo("/specs/Billing.json", """{ "info": { "title": "Contoso.Billing", "version": "1.0.0" } }"""),
            ],
            [
                new MarkerFileInfo("/project/.atc-rest-api-server", "{ // the root\n \"namespace\": \"Contoso.Api\" }"),
                new MarkerFileInfo("/project/.atc-rest-api-client", "not json"),
            ]);

        Assert.Equal("Billing\nContoso.Api\nContoso.Billing\nPetStore", roots);
    }

    [Fact]
    public void NamesVisibleFrom_EmptyIndex_ReturnsNoNames()
        => Assert.Empty(VisibleTypeIndex.NamesVisibleFrom(string.Empty, "Contoso"));

    private static ISet<string> NamesVisibleFrom(
        string rootNamespace,
        string source)
    {
        var compilation = CSharpCompilation.Create(
            "Host",
            [CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        return VisibleTypeIndex.NamesVisibleFrom(VisibleTypeIndex.Collect(compilation, rootNamespace, TestContext.Current.CancellationToken), rootNamespace);
    }
}