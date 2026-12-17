namespace Atc.Rest.Api.Generator.Tests.Extractors;

/// <summary>
/// The check a generated client makes of the answer it got (ApiRequest.Unanswered): with the operation's method, unless
/// the operation declares a redirect of its own, and the media types it answers each success status with. Beside a
/// model (a model
/// or a file), a range of file media types stands for the HTML page it takes: an XHTML page is read as the model there.
/// A file beside a model is read for a 200 only: beside the model of another success, the files are no answer at all.
/// </summary>
public class ApiRequestExtractorUnansweredTests
{
    private const string Yaml = """
        openapi: 3.2.0
        info:
          title: Contoso
          version: 1.0.0
        paths:
          /orders:
            post:
              operationId: createOrder
              responses:
                '201':
                  description: Created
                  content:
                    application/json; charset=utf-8:
                      schema:
                        type: object
                '202':
                  description: Accepted
                  content:
                    application/json:
                      schema:
                        type: object
                    application/xml:
                      schema:
                        type: object
                '400':
                  description: Bad Request
                  content:
                    application/problem+json:
                      schema:
                        type: object
          /orders/{orderId}:
            parameters:
              - name: orderId
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: getOrder
              responses:
                2XX:
                  description: OK
                  content:
                    application/vnd.contoso.order+json:
                      schema:
                        type: object
                '303':
                  description: The order lives elsewhere
            delete:
              operationId: cancelOrder
              responses:
                '204':
                  description: No Content
          /orders/{orderId}/label:
            parameters:
              - name: orderId
                in: path
                required: true
                schema:
                  type: string
            query:
              operationId: findLabel
              responses:
                '200':
                  description: OK
                  content:
                    image/*:
                      schema:
                        type: string
                        format: binary
          /orders/{orderId}/document:
            parameters:
              - name: orderId
                in: path
                required: true
                schema:
                  type: string
            get:
              operationId: getOrderDocument
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        type: object
                    '*/*':
                      schema:
                        type: string
                        format: binary
            put:
              operationId: replaceOrderDocument
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        type: object
                    application/*:
                      schema:
                        type: string
                        format: binary
                    application/pdf:
                      schema:
                        type: string
                        format: binary
            post:
              operationId: createOrderDocument
              responses:
                '201':
                  description: Created
                  content:
                    application/json:
                      schema:
                        type: object
                    '*/*':
                      schema:
                        type: string
                        format: binary
        """;

    [Theory]
    [InlineData("/orders", "post", "global::Contoso.Generated.ApiRequest.Unanswered(response, HttpMethod.Post, (\"201\", \"application/json\"), (\"202\", \"application/json\"), (\"202\", \"application/xml\"))")]
    [InlineData("/orders/{orderId}", "get", "global::Contoso.Generated.ApiRequest.Unanswered(response, null, (\"2XX\", \"application/vnd.contoso.order+json\"))")]
    [InlineData("/orders/{orderId}", "delete", "global::Contoso.Generated.ApiRequest.Unanswered(response, HttpMethod.Delete)")]
    [InlineData("/orders/{orderId}/label", "query", "global::Contoso.Generated.ApiRequest.Unanswered(response, HttpMethod.Query, (\"200\", \"image/*\"))")]
    [InlineData("/orders/{orderId}/document", "get", "global::Contoso.Generated.ApiRequest.Unanswered(response, HttpMethod.Get, (\"200\", \"application/json\"), (\"200\", \"text/html\"))")]
    [InlineData("/orders/{orderId}/document", "put", "global::Contoso.Generated.ApiRequest.Unanswered(response, HttpMethod.Put, (\"200\", \"application/json\"), (\"200\", \"application/pdf\"))")]
    [InlineData("/orders/{orderId}/document", "post", "global::Contoso.Generated.ApiRequest.Unanswered(response, HttpMethod.Post, (\"201\", \"application/json\"))")]
    public void BuildUnansweredExpression_HasTheMethodAndTheMediaTypesOfEachSuccess(
        string path,
        string method,
        string expected)
    {
        // Arrange
        var document = OpenApiDocumentHelper.ParseYaml(Yaml);
        var operation = document.Paths[path].Operations!
            .Single(o => string.Equals(o.Key.Method, method, StringComparison.OrdinalIgnoreCase))
            .Value;

        // Act
        var expression = ApiRequestExtractor.BuildUnansweredExpression(operation, method.ToUpperInvariant(), "Contoso");

        // Assert
        Assert.Equal(expected, expression);
    }

    [Theory]
    [InlineData("200", "(\"200\", \"application/json\"), (\"200\", \"text/html\")")]
    [InlineData("201", "(\"201\", \"application/json\")")]
    [InlineData("202", "(\"202\", \"application/json\")")]
    [InlineData("203", "(\"203\", \"application/json\")")]
    [InlineData("204", "(\"204\", \"application/json\")")]
    [InlineData("205", "(\"205\", \"application/json\")")]
    [InlineData("206", "(\"206\", \"application/json\")")]
    [InlineData("207", "(\"207\", \"application/json\")")]
    [InlineData("208", "(\"208\", \"application/json\")")]
    [InlineData("226", "(\"226\", \"application/json\")")]
    [InlineData("2XX", "(\"2XX\", \"application/json\")")]
    public void BuildUnansweredExpression_BesideAModel_AFileOfAnyMediaTypeIsTheHtmlPageFor200Only(
        string status,
        string expectedMediaTypes)
    {
        // Arrange
        var document = OpenApiDocumentHelper.ParseYaml($$"""
            openapi: 3.2.0
            info:
              title: Contoso
              version: 1.0.0
            paths:
              /documents:
                get:
                  operationId: getOrderDocument
                  responses:
                    '{{status}}':
                      description: OK
                      content:
                        application/json:
                          schema:
                            type: object
                        '*/*':
                          schema:
                            type: string
                            format: binary
            """);
        var operation = document.Paths["/documents"].Operations!.Single().Value;

        // Act
        var expression = ApiRequestExtractor.BuildUnansweredExpression(operation, "GET", "Contoso");

        // Assert
        Assert.Equal($"global::Contoso.Generated.ApiRequest.Unanswered(response, HttpMethod.Get, {expectedMediaTypes})", expression);
    }
}