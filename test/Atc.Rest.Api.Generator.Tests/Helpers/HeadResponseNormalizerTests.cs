namespace Atc.Rest.Api.Generator.Tests.Helpers;

/// <summary>
/// A HEAD answer has no body (RFC 9110 §9.3.2), whatever its operation declares - a specification often gives its
/// HEAD the responses of its GET. Before any generator reads the responses, the content of every response of a HEAD
/// operation is removed, so no generator types a value that is never there (the validator has warned,
/// <c>ATC_API_OPR039</c>). The description and the headers stay; no other operation is touched. What the answer has the
/// headers of is kept: the content the HEAD declared, else the content the GET of its path declares - a server sends a
/// HEAD the header fields it would send the GET (RFC 9110 §9.3.2), and a HEAD often declares no content at all.
/// </summary>
public class HeadResponseNormalizerTests
{
    private const string Yaml = """
        openapi: 3.0.3
        info: { title: Contoso, version: 1.0.0 }
        paths:
          /things/{id}:
            parameters:
              - { name: id, in: path, required: true, schema: { type: string } }
            get:
              operationId: getThing
              responses:
                '200':
                  description: The thing
                  content:
                    application/json:
                      schema: { $ref: '#/components/schemas/Thing' }
                '404': { $ref: '#/components/responses/NotFound' }
            head:
              operationId: headThing
              responses:
                '200':
                  description: The thing exists
                  headers:
                    ETag: { schema: { type: string } }
                  content:
                    application/json:
                      schema: { $ref: '#/components/schemas/Thing' }
                '404': { $ref: '#/components/responses/NotFound' }
        components:
          responses:
            NotFound:
              description: No such thing
              headers:
                X-Reason: { schema: { type: string } }
              content:
                application/problem+json:
                  schema: { type: object }
          schemas:
            Thing:
              type: object
              properties:
                id: { type: string }
        """;

    private const string PagesYaml = """
        openapi: 3.0.3
        info: { title: Contoso, version: 1.0.0 }
        paths:
          /manuals/{id}:
            parameters:
              - { name: id, in: path, required: true, schema: { type: string } }
            get:
              operationId: getManual
              responses:
                '200':
                  description: The manual
                  content:
                    text/html:
                      schema: { type: string }
                '202':
                  description: The manual is being made
                  content:
                    text/plain:
                      schema: { type: string }
                '404':
                  description: No such manual
            head:
              operationId: headManual
              responses:
                '200':
                  description: The manual is there
                '404':
                  description: No such manual
          /leaflets/{id}:
            parameters:
              - { name: id, in: path, required: true, schema: { type: string } }
            head:
              operationId: headLeaflet
              responses:
                '200':
                  description: The leaflet is there
        """;

    [Fact]
    public void WithoutResponseBodies_AHeadResponse_LosesItsContent_AndKeepsItsDescriptionAndHeaders()
    {
        var document = Parse(Yaml);

        HeadResponseNormalizer.WithoutResponseBodies(document);

        var ok = document.Paths["/things/{id}"].Operations![HttpMethod.Head].Responses!["200"];
        Assert.True(ok.Content is null || ok.Content.Count == 0);
        Assert.Equal("The thing exists", ok.Description);
        Assert.True(ok.Headers!.ContainsKey("ETag"));
    }

    [Fact]
    public void WithoutResponseBodies_AHeadResponseThatIsAReference_LosesItsContent_AndTheComponentKeepsIts()
    {
        var document = Parse(Yaml);

        HeadResponseNormalizer.WithoutResponseBodies(document);

        var notFound = document.Paths["/things/{id}"].Operations![HttpMethod.Head].Responses!["404"];
        Assert.True(notFound.Content is null || notFound.Content.Count == 0);
        Assert.Equal("No such thing", notFound.Description);
        Assert.True(notFound.Headers!.ContainsKey("X-Reason"));

        // The GET shares the component: its 404 still has a body
        Assert.True(document.Components!.Responses!["NotFound"].Content!.ContainsKey("application/problem+json"));
        Assert.True(document.Paths["/things/{id}"].Operations![HttpMethod.Get].Responses!["404"].Content!.ContainsKey("application/problem+json"));
    }

    [Fact]
    public void WithoutResponseBodies_OtherOperations_KeepTheirContent()
    {
        var document = Parse(Yaml);

        HeadResponseNormalizer.WithoutResponseBodies(document);

        Assert.True(document.Paths["/things/{id}"].Operations![HttpMethod.Get].Responses!["200"].Content!.ContainsKey("application/json"));
    }

    [Fact]
    public void ResponsesWithContent_NamesTheStatusesOfAHeadOperationThatDeclareContent()
    {
        var document = Parse(Yaml);
        var operations = document.Paths["/things/{id}"].Operations!;

        Assert.Equal(["200", "404"], HeadResponseNormalizer.ResponsesWithContent(HttpMethod.Head, operations[HttpMethod.Head]));
        Assert.Empty(HeadResponseNormalizer.ResponsesWithContent(HttpMethod.Get, operations[HttpMethod.Get]));
    }

    [Fact]
    public void AnsweredContent_OfAHead_IsTheContentItDeclared()
    {
        var document = Parse(Yaml);

        HeadResponseNormalizer.WithoutResponseBodies(document);

        var content = HeadResponseNormalizer.AnsweredContent(document.Paths["/things/{id}"].Operations![HttpMethod.Head]);
        Assert.Equal(["200", "404"], content.Keys.ToArray());
        Assert.Equal(["application/json"], content["200"].Keys.ToArray());
        Assert.Equal(["application/problem+json"], content["404"].Keys.ToArray());
    }

    [Fact]
    public void AnsweredContent_OfAHeadThatDeclaresNone_IsTheContentTheGetOfItsPathDeclaresForTheStatus()
    {
        var document = Parse(PagesYaml);

        HeadResponseNormalizer.WithoutResponseBodies(document);

        // The GET's 202 is no status of the HEAD's, and the HEAD's 404 is none the GET declares content for
        var content = HeadResponseNormalizer.AnsweredContent(document.Paths["/manuals/{id}"].Operations![HttpMethod.Head]);
        Assert.Equal(["200"], content.Keys.ToArray());
        Assert.Equal(["text/html"], content["200"].Keys.ToArray());
    }

    [Fact]
    public void AnsweredContent_OfAHeadWithoutContentOrAGet_IsNone()
    {
        var document = Parse(PagesYaml);

        HeadResponseNormalizer.WithoutResponseBodies(document);

        Assert.Empty(HeadResponseNormalizer.AnsweredContent(document.Paths["/leaflets/{id}"].Operations![HttpMethod.Head]));
    }

    [Fact]
    public void AnsweredContent_OfAnotherOperation_IsNone()
    {
        var document = Parse(Yaml);

        HeadResponseNormalizer.WithoutResponseBodies(document);

        Assert.Empty(HeadResponseNormalizer.AnsweredContent(document.Paths["/things/{id}"].Operations![HttpMethod.Get]));
    }

    [Fact]
    public void AnsweredContent_IsKept_WhenTheSameDocumentIsNormalizedAgain()
    {
        // The parsed document is cached, so a later build pass normalizes the one it already rewrote
        var document = Parse(Yaml);

        HeadResponseNormalizer.WithoutResponseBodies(document);
        HeadResponseNormalizer.WithoutResponseBodies(document);

        var content = HeadResponseNormalizer.AnsweredContent(document.Paths["/things/{id}"].Operations![HttpMethod.Head]);
        Assert.Equal(["application/json"], content["200"].Keys.ToArray());
    }

    private static OpenApiDocument Parse(string yaml)
    {
        // A path of its own: the parser caches a document per path, and these tests rewrite theirs
        var (document, _) = OpenApiDocumentHelper.TryParseYamlWithDiagnostic(yaml, $"head-{Guid.NewGuid():N}.yaml");
        Assert.NotNull(document);
        return document;
    }
}