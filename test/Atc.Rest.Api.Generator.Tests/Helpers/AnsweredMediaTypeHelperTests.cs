namespace Atc.Rest.Api.Generator.Tests.Helpers;

/// <summary>
/// The media types an operation answers each success status with, as the generated clients read the answer, and the
/// pages (HTML, XHTML) among them - what the C# check (ApiRequest.Unanswered) and the TypeScript answersPage option go
/// by, for the status of the answer. A range takes the pages in it (text/* HTML, application/* XHTML, */* both). Beside
/// a 200's model a file of any media type takes only the HTML page - XHTML is read as the model - and beside the model
/// of any other success the files are no answer at all.
/// </summary>
public class AnsweredMediaTypeHelperTests
{
    public static TheoryData<string> SuccessStatuses()
        => new() { "200", "201", "202", "203", "204", "205", "206", "207", "208", "226", "2XX" };

    [Theory]
    [InlineData("text/html", "text/html")]
    [InlineData("application/xhtml+xml", "application/xhtml+xml")]
    [InlineData("text/*", "text/html")]
    [InlineData("application/*", "application/xhtml+xml")]
    [InlineData("*/*", "text/html,application/xhtml+xml")]
    [InlineData("TEXT/HTML; charset=utf-8", "text/html")]
    [InlineData("application/json", "")]
    [InlineData("text/plain", "")]
    [InlineData("image/*", "")]
    public void AnsweredPages_AreThePagesInWhatAStringAnswerDeclares(
        string mediaType,
        string expected)
    {
        foreach (var status in SuccessStatuses())
        {
            // Arrange
            var operation = Operation(status, (mediaType, "type: string"));

            // Act
            var pages = AnsweredMediaTypeHelper.AnsweredPages(operation);

            // Assert
            var answer = Assert.Single(pages);
            Assert.Equal(status, answer.StatusCode);
            Assert.Equal(expected, string.Join(",", answer.MediaTypes));
        }
    }

    [Theory]
    [MemberData(nameof(SuccessStatuses))]
    public void SuccessMediaTypes_BesideAModel_AFileOfAnyMediaTypeIsTheHtmlPageFor200Only(
        string status)
    {
        // Arrange
        var operation = Operation(status, ("application/json", "type: object"), ("*/*", "type: string\nformat: binary"));

        // Act
        var mediaTypes = AnsweredMediaTypeHelper.SuccessMediaTypes(operation);
        var pages = AnsweredMediaTypeHelper.AnsweredPages(operation);

        // Assert
        string[] expectedMediaTypes = status == "200" ? ["application/json", "text/html"] : ["application/json"];
        string[] expectedPages = status == "200" ? ["text/html"] : [];
        Assert.Equal(expectedMediaTypes, Assert.Single(mediaTypes).MediaTypes);
        Assert.Equal(expectedPages, Assert.Single(pages).MediaTypes);
    }

    [Theory]
    [MemberData(nameof(SuccessStatuses))]
    public void SuccessMediaTypes_BesideAModel_AFileRangeWithoutPagesIsNoAnswer(
        string status)
    {
        // Arrange
        var operation = Operation(status, ("application/json", "type: object"), ("application/*", "type: string\nformat: binary"), ("application/pdf", "type: string\nformat: binary"));

        // Act
        var mediaTypes = AnsweredMediaTypeHelper.SuccessMediaTypes(operation);
        var pages = AnsweredMediaTypeHelper.AnsweredPages(operation);

        // Assert
        string[] expected = status == "200" ? ["application/json", "application/pdf"] : ["application/json"];
        Assert.Equal(expected, Assert.Single(mediaTypes).MediaTypes);
        Assert.Empty(Assert.Single(pages).MediaTypes);
    }

    [Fact]
    public void SuccessMediaTypes_AreEachSuccessStatusOwn_EachOnce_AndNoError()
    {
        // Arrange
        var document = OpenApiDocumentHelper.ParseYaml("""
            openapi: 3.2.0
            info:
              title: Contoso
              version: 1.0.0
            paths:
              /orders:
                post:
                  operationId: createOrder
                  responses:
                    '200':
                      description: OK
                      content:
                        application/json:
                          schema:
                            type: object
                    '201':
                      description: Created
                      content:
                        Application/Json:
                          schema:
                            type: object
                        application/json; charset=utf-8:
                          schema:
                            type: object
                        text/html:
                          schema:
                            type: string
                    '202':
                      description: Accepted
                      content:
                        application/xhtml+xml:
                          schema:
                            type: string
                    '204':
                      description: No Content
                    '400':
                      description: Bad Request
                      content:
                        application/problem+json:
                          schema:
                            type: object
                    default:
                      description: Error
                      content:
                        text/plain:
                          schema:
                            type: string
            """);
        var operation = document.Paths["/orders"].Operations!.Single().Value;

        // Act
        var mediaTypes = AnsweredMediaTypeHelper.SuccessMediaTypes(operation);
        var pages = AnsweredMediaTypeHelper.AnsweredPages(operation);

        // Assert
        Assert.Equal(
            ["200: application/json", "201: Application/Json, text/html", "202: application/xhtml+xml", "204: "],
            mediaTypes.Select(a => a.StatusCode + ": " + string.Join(", ", a.MediaTypes)).ToArray());
        Assert.Equal(
            ["200: ", "201: text/html", "202: application/xhtml+xml", "204: "],
            pages.Select(a => a.StatusCode + ": " + string.Join(", ", a.MediaTypes)).ToArray());
    }

    [Fact]
    public void AnsweredPages_WithoutContent_AreNone()
    {
        // Arrange
        var operation = Operation("204");

        // Act
        var mediaTypes = AnsweredMediaTypeHelper.SuccessMediaTypes(operation);
        var pages = AnsweredMediaTypeHelper.AnsweredPages(operation);

        // Assert
        Assert.Equal("204", Assert.Single(mediaTypes).StatusCode);
        Assert.Empty(Assert.Single(mediaTypes).MediaTypes);
        Assert.Empty(Assert.Single(pages).MediaTypes);
    }

    /// <summary>
    /// The answer to a HEAD has the headers of the answer it stands for, without its body: the media types are those the
    /// HEAD declared before the pipeline removed its content, else those of the GET of its path
    /// </summary>
    [Fact]
    public void SuccessMediaTypes_OfAHead_AreThoseOfTheAnswerItHasTheHeadersOf()
    {
        // Arrange
        var (document, _) = OpenApiDocumentHelper.TryParseYamlWithDiagnostic(
            """
            openapi: 3.2.0
            info:
              title: Contoso
              version: 1.0.0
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
                          schema:
                            type: string
                head:
                  operationId: headManual
                  responses:
                    '200':
                      description: The manual is there
              /leaflets/{id}:
                parameters:
                  - { name: id, in: path, required: true, schema: { type: string } }
                head:
                  operationId: headLeaflet
                  responses:
                    '200':
                      description: The leaflet is there
                      content:
                        application/xhtml+xml:
                          schema:
                            type: string
              /notes/{id}:
                parameters:
                  - { name: id, in: path, required: true, schema: { type: string } }
                head:
                  operationId: headNote
                  responses:
                    '200':
                      description: The note is there
            """,
            $"answered-head-{Guid.NewGuid():N}.yaml");
        Assert.NotNull(document);
        HeadResponseNormalizer.WithoutResponseBodies(document);

        // Act
        string Describe(string path)
        {
            var head = document.Paths[path].Operations![HttpMethod.Head];
            var mediaTypes = AnsweredMediaTypeHelper.SuccessMediaTypes(head).Select(a => a.StatusCode + ": " + string.Join(", ", a.MediaTypes));
            var pages = AnsweredMediaTypeHelper.AnsweredPages(head).Select(a => a.StatusCode + ": " + string.Join(", ", a.MediaTypes));
            return string.Join("; ", mediaTypes) + " | " + string.Join("; ", pages);
        }

        // Assert
        Assert.Equal("200: text/html | 200: text/html", Describe("/manuals/{id}"));
        Assert.Equal("200: application/xhtml+xml | 200: application/xhtml+xml", Describe("/leaflets/{id}"));
        Assert.Equal("200:  | 200: ", Describe("/notes/{id}"));
    }

    private static OpenApiOperation Operation(
        string status,
        params (string MediaType, string Schema)[] content)
    {
        var body = content.Length == 0
            ? string.Empty
            : "\n          content:" + string.Concat(content.Select(c =>
                $"\n            '{c.MediaType}':\n              schema:\n                " +
                c.Schema.Replace("\n", "\n                ", StringComparison.Ordinal)));
        var document = OpenApiDocumentHelper.ParseYaml($"""
            openapi: 3.2.0
            info:
              title: Contoso
              version: 1.0.0
            paths:
              /orders:
                get:
                  operationId: getOrder
                  responses:
                    '{status}':
                      description: OK{body}
            """);

        return document.Paths["/orders"].Operations!.Single().Value;
    }
}