namespace Atc.Rest.Api.SourceGenerator.Tests.Generators;

/// <summary>
/// The diagnostics only a generator run can report - a package the project lacks (<c>ATC_API_DEP*</c>), a
/// document that does not parse, a generation error, the summary (<c>ATC_API_GEN*</c>), a client option that is
/// ignored (<c>ATC_API_CLT002</c>), a document the OpenAPI parser rejects (<c>ATC_API_VAL001</c>) - each
/// produced by the real generator under a controlled reference set, and each silent when the condition is gone.
/// </summary>
public class GeneratorDiagnosticsTests
{
    private const string ProjectName = "Contoso.Api";

    private const string Yaml = """
        openapi: 3.0.3
        info:
          title: Contoso
          version: 1.0.0
        paths:
          /things:
            get:
              operationId: listThings
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        type: array
                        items:
                          $ref: '#/components/schemas/Thing'
        components:
          schemas:
            Thing:
              type: object
              required: [name]
              properties:
                name: { type: string }
        """;

    private const string MalformedYaml = """
        openapi: 3.0.3
        info:
          title: [unterminated
        paths:
        """;

    /// <summary>
    /// The OpenAPI parser reads it but its rules reject it: a response without the required description
    /// </summary>
    private const string NotOpenApiYaml = """
        openapi: 3.0.3
        info:
          title: Contoso
          version: 1.0.0
        paths:
          /things:
            get:
              operationId: listThings
              responses:
                '200':
                  content:
                    application/json:
                      schema:
                        type: string
        """;

    [Fact]
    public void Server_WithoutAspNetCore_ReportsDEP001()
    {
        var ids = Run(new ApiServerGenerator(), [Spec(Yaml), Marker(".atc-rest-api-server", "{}")], Without("Microsoft.AspNetCore"));
        Assert.Contains("ATC_API_DEP001", ids);

        Assert.DoesNotContain("ATC_API_DEP001", Run(new ApiServerGenerator(), [Spec(Yaml), Marker(".atc-rest-api-server", "{}")], Full()));
    }

    /// <summary>
    /// A project that turns the Request Delegate Generator on (<c>PublishAot</c> does) is told what the build does
    /// not say: that generator does not see the endpoints this one emits, so they are bound by reflection at run
    /// time. Without the setting there is nothing to say.
    /// </summary>
    [Fact]
    public void Server_WithTheRequestDelegateGeneratorOn_ReportsAOT001()
    {
        (string Path, string Content)[] texts = [Spec(Yaml), Marker(".atc-rest-api-server", "{}")];

        var warning = Assert.Single(RunDiagnostics(new ApiServerGenerator(), texts, Full(), requestDelegateGenerator: true), d => d.Id == "ATC_API_AOT001");
        Assert.Equal(DiagnosticSeverity.Warning, warning.Severity);
        Assert.Contains("reflection", warning.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);

        Assert.DoesNotContain("ATC_API_AOT001", Run(new ApiServerGenerator(), texts, Full()));
    }

    /// <summary>
    /// Inside <c>Microsoft.AspNetCore.Http.Generated</c> the Request Delegate Generator writes an
    /// <c>[AsParameters]</c> type without <c>global::</c>: a root namespace whose first segment is a name found from
    /// there - a type of <c>Microsoft.AspNetCore.Http</c>, a namespace of <c>Microsoft.AspNetCore</c> or
    /// <c>Microsoft</c> - does not compile (CS0426). A warning names the segment, when that generator is on.
    /// </summary>
    [Theory]
    [InlineData("HttpMethods", true)]
    [InlineData("Results.Api", true)]
    [InlineData("Routing.Demo", true)]
    [InlineData("Extensions", true)]
    [InlineData("Contoso.HttpMethods", false)]
    [InlineData("Contoso.Api", false)]
    public void Server_WithARootNamespaceTheRequestDelegateGeneratorBindsElsewhere_ReportsAOT002(
        string rootNamespace,
        bool collides)
    {
        (string Path, string Content)[] texts = [Spec(Yaml), Marker(".atc-rest-api-server", $$"""{ "namespace": "{{rootNamespace}}" }""")];

        var warnings = RunDiagnostics(new ApiServerGenerator(), texts, Full(), requestDelegateGenerator: true).Where(d => d.Id == "ATC_API_AOT002").ToList();

        if (collides)
        {
            var warning = Assert.Single(warnings);
            Assert.Equal(DiagnosticSeverity.Warning, warning.Severity);
            Assert.Contains($"'{rootNamespace.Split('.')[0]}'", warning.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        }
        else
        {
            Assert.Empty(warnings);
        }

        // Without that generator the name is as good as any
        Assert.DoesNotContain("ATC_API_AOT002", Run(new ApiServerGenerator(), texts, Full()));
    }

    [Fact]
    public void Domain_WithoutAspNetCore_ReportsDEP002()
    {
        var ids = Run(new ApiServerDomainGenerator(), [Spec(Yaml), Marker(".atc-rest-api-server-handlers", "{}")], Without("Microsoft.AspNetCore"));
        Assert.Contains("ATC_API_DEP002", ids);
    }

    [Fact]
    public void Client_WithoutAtcRestClient_ReportsDEP003()
    {
        var ids = Run(new ApiClientGenerator(), [Spec(Yaml), Marker(".atc-rest-api-client", """{ "generationMode": "EndpointPerOperation" }""")], Without("Atc.Rest.Client"));
        Assert.Contains("ATC_API_DEP003", ids);

        Assert.DoesNotContain("ATC_API_DEP003", Run(new ApiClientGenerator(), [Spec(Yaml), Marker(".atc-rest-api-client", """{ "generationMode": "EndpointPerOperation" }""")], Full()));
    }

    /// <summary>
    /// The generated clients call members Atc.Rest.Client added up to 2.8.0 (the default error response without a
    /// type, ServerSentEventReader, WithStreamedBody, a success registered for a media type), and need 2.8.1, which
    /// judges the answer to a HEAD by its media type - the EndpointPerOperation client and the typed client's Result
    /// style; an older package is an error naming the version, not a compile error in generated code or a sign-in page
    /// read as a HEAD's answer.
    /// </summary>
    [Fact]
    public void Client_WithAnAtcRestClientOlderThanTheMinimum_ReportsDEP011()
    {
        var marker = Marker(".atc-rest-api-client", """{ "generationMode": "EndpointPerOperation" }""");
        var diagnostics = RunDiagnostics(new ApiClientGenerator(), [Spec(Yaml), marker], Plus(Without("Atc.Rest.Client"), "Atc.Rest.Client", "2.8.0.0"));
        var error = Assert.Single(diagnostics, d => d.Id == "ATC_API_DEP011");
        Assert.Equal(DiagnosticSeverity.Error, error.Severity);
        Assert.Contains("2.8.0", error.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("2.8.1", error.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);

        Assert.DoesNotContain("ATC_API_DEP011", Run(new ApiClientGenerator(), [Spec(Yaml), marker], Full()));
        Assert.DoesNotContain("ATC_API_DEP011", Run(new ApiClientGenerator(), [Spec(Yaml), Marker(".atc-rest-api-client", """{ "generationMode": "TypedClient" }""")], Plus(Without("Atc.Rest.Client"), "Atc.Rest.Client", "2.2.0.0")));
    }

    [Fact]
    public void Client_WithRetryPoliciesButWithoutResilience_ReportsDEP005()
    {
        var withRetry = Yaml.Replace("paths:", "x-retry-policy: standard\nx-retry-max-attempts: 3\npaths:", StringComparison.Ordinal);
        var ids = Run(new ApiClientGenerator(), [Spec(withRetry), Marker(".atc-rest-api-client", "{}")], Without("Microsoft.Extensions.Http.Resilience"));
        Assert.Contains("ATC_API_DEP005", ids);

        Assert.DoesNotContain("ATC_API_DEP005", Run(new ApiClientGenerator(), [Spec(withRetry), Marker(".atc-rest-api-client", "{}")], Full()));
        Assert.DoesNotContain("ATC_API_DEP005", Run(new ApiClientGenerator(), [Spec(Yaml), Marker(".atc-rest-api-client", "{}")], Without("Microsoft.Extensions.Http.Resilience")));
    }

    /// <summary>
    /// A bearer scheme asks the host for a handler registered as <c>"Bearer"</c>; without a package that
    /// provides one (JwtBearer, Microsoft.Identity.Web) the generator says so - as information, since a
    /// hand-written handler is a valid choice.
    /// </summary>
    [Fact]
    public void Server_WithBearerSchemeButNoBearerHandlerPackage_ReportsDEP006()
    {
        var withBearer = Yaml.Replace("components:", "security:\n  - bearer_auth: []\ncomponents:\n  securitySchemes:\n    bearer_auth:\n      type: http\n      scheme: bearer", StringComparison.Ordinal);
        var diagnostics = RunDiagnostics(new ApiServerGenerator(), [Spec(withBearer), Marker(".atc-rest-api-server", "{}")], Without("Microsoft.AspNetCore.Authentication.JwtBearer", "Microsoft.Identity.Web"));
        var info = Assert.Single(diagnostics, d => d.Id == "ATC_API_DEP006");
        Assert.Equal(DiagnosticSeverity.Info, info.Severity);

        Assert.DoesNotContain("ATC_API_DEP006", Run(new ApiServerGenerator(), [Spec(withBearer), Marker(".atc-rest-api-server", "{}")], Plus(Full(), "Microsoft.AspNetCore.Authentication.JwtBearer")));
        Assert.DoesNotContain("ATC_API_DEP006", Run(new ApiServerGenerator(), [Spec(withBearer), Marker(".atc-rest-api-server", "{}")], Plus(Full(), "Microsoft.Identity.Web")));
        Assert.DoesNotContain("ATC_API_DEP006", Run(new ApiServerGenerator(), [Spec(Yaml), Marker(".atc-rest-api-server", "{}")], Without("Microsoft.AspNetCore.Authentication.JwtBearer")));
    }

    /// <summary>
    /// The handler scaffolds merge a multi-part specification the way the server does: with the server marker's merge
    /// settings, not the defaults - a part that redeclares a path the server lets win was an MPT001 error for the
    /// handlers alone.
    /// </summary>
    [Fact]
    public void Domain_MergesAMultiPartSpecificationWithTheServerMarkersSettings()
    {
        const string part = """
            openapi: 3.0.3
            info:
              title: Contoso
              version: 1.0.0
            paths:
              /things:
                get:
                  operationId: listThings
                  summary: The part's own description of the list
                  responses:
                    '200':
                      description: OK
            """;
        var server = Marker(".atc-rest-api-server", """{ "multiPartConfiguration": { "pathsMergeStrategy": "LastWins" } }""");
        var handlers = Marker(".atc-rest-api-server-handlers", "{}");
        var files = new[] { Spec(Yaml), Spec(part, ProjectName + "_Things.yaml"), server, handlers };

        Assert.DoesNotContain(RuleIdentifiers.DuplicatePathInPart, Run(new ApiServerGenerator(), [Spec(Yaml), Spec(part, ProjectName + "_Things.yaml"), server], Full()));
        Assert.DoesNotContain(RuleIdentifiers.DuplicatePathInPart, Run(new ApiServerDomainGenerator(), files, Full()));
    }

    [Theory]
    [InlineData("useMinimalApiPackage")]
    [InlineData("useValidationFilter")]
    [InlineData("useGlobalErrorHandler")]
    public void Server_MinimalApiModeEnabledWithoutPackage_ReportsDEP007(
        string setting)
    {
        // The diagnostic names the setting that asks for the package; without it the server would not build
        var marker = Marker(".atc-rest-api-server", $$$"""{ "{{{setting}}}": "Enabled" }""");
        Assert.Contains("ATC_API_DEP007", Run(new ApiServerGenerator(), [Spec(Yaml), marker], Full()));
        var dep007 = Assert.Single(RunDiagnostics(new ApiServerGenerator(), [Spec(Yaml), marker], Full()), d => d.Id == "ATC_API_DEP007");
        Assert.Contains(setting, dep007.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("ATC_API_DEP007", Run(new ApiServerGenerator(), [Spec(Yaml), marker], Full(includeMinimalApi: true)));
    }

    /// <summary>
    /// A server that builds on Atc.Rest.MinimalApi needs the 3.1.1 package: its validation keys, a handler's
    /// ValidationException with its field errors and its problem bodies are what the generated server is written for, a
    /// form endpoint validates its request with the package's RequestValidation (3.1), and the items of a list body are
    /// validated by the model's validator (3.1.1). An older package would compile differently or answer differently on the
    /// wire, so it is an error naming both versions - unless the marker turns every use of the package off.
    /// </summary>
    [Theory]
    [InlineData("2.0.41.0", "2.0.41")]
    [InlineData("3.0.1.0", "3.0.1")]
    [InlineData("3.1.0.0", "3.1.0")]
    public void Server_WithAnAtcRestMinimalApiOlderThan3_1_1_ReportsDEP013(
        string assemblyVersion,
        string shownVersion)
    {
        var old = Plus(Without("Atc.Rest.MinimalApi"), "Atc.Rest.MinimalApi", assemblyVersion);
        var diagnostics = RunDiagnostics(new ApiServerGenerator(), [Spec(Yaml), Marker(".atc-rest-api-server", "{}")], old);
        var error = Assert.Single(diagnostics, d => d.Id == "ATC_API_DEP013");
        Assert.Equal(DiagnosticSeverity.Error, error.Severity);
        Assert.Contains(shownVersion, error.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("3.1.1", error.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);

        Assert.DoesNotContain("ATC_API_DEP013", Run(new ApiServerGenerator(), [Spec(Yaml), Marker(".atc-rest-api-server", "{}")], Full(includeMinimalApi: true)));
        Assert.DoesNotContain("ATC_API_DEP013", Run(new ApiServerGenerator(), [Spec(Yaml), Marker(".atc-rest-api-server", "{}")], Full()));
        var none = Marker(".atc-rest-api-server", """{ "useMinimalApiPackage": "Disabled", "useValidationFilter": "Disabled", "useGlobalErrorHandler": "Disabled" }""");
        Assert.DoesNotContain("ATC_API_DEP013", Run(new ApiServerGenerator(), [Spec(Yaml), none], old));
    }

    /// <summary>
    /// The ValidationFilter answers an invalid request with a ValidationProblemDetails (application/problem+json); an
    /// operation that declares its 400 as a string cannot carry its field errors, so the client reads only the title
    /// as the string. A warning: the specification is valid and a hand-written 400 may be the string, but the wire
    /// contract of an invalid request is one the specification does not describe - and Info is not shown by a build.
    /// </summary>
    [Theory]
    [InlineData("text/plain", "type: string", true)]
    [InlineData("application/json", "type: string", true)]
    [InlineData("application/json", "$ref: '#/components/schemas/Thing'", false)]
    [InlineData("application/problem+json", "type: object", false)]
    public void Server_DeclaredStringBadRequestWhileValidating_ReportsSRV002(
        string mediaType,
        string schema,
        bool reported)
    {
        var withPost = Yaml.Replace(
            "components:",
            $$"""
                post:
                  operationId: createThing
                  requestBody:
                    required: true
                    content:
                      application/json:
                        schema:
                          $ref: '#/components/schemas/Thing'
                  responses:
                    '201':
                      description: Created
                    '400':
                      description: Bad Request
                      content:
                        {{mediaType}}:
                          schema:
                            {{schema}}
            components:
            """,
            StringComparison.Ordinal);

        var validating = RunDiagnostics(new ApiServerGenerator(), [Spec(withPost), Marker(".atc-rest-api-server", "{}")], Full(includeMinimalApi: true));
        var notValidating = RunDiagnostics(new ApiServerGenerator(), [Spec(withPost), Marker(".atc-rest-api-server", "{}")], Full());

        if (reported)
        {
            var warning = Assert.Single(validating, d => d.Id == "ATC_API_SRV002");
            Assert.Equal(DiagnosticSeverity.Warning, warning.Severity);
            Assert.Contains("createThing", warning.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);

            // The recommended fix first - no content, so the 400 is the problem and a handler's text its detail - then
            // what it does to a published client, then the way to keep the string; on the operation's line
            var message = warning.GetMessage(CultureInfo.InvariantCulture);
            var fix = message.IndexOf("Recommended fix: remove the 400 response's content", StringComparison.Ordinal);
            Assert.InRange(fix, 0, message.IndexOf('.', StringComparison.Ordinal) + 2);
            Assert.Contains("BadRequest(\"...\") puts its text in 'detail'", message, StringComparison.Ordinal);
            Assert.Contains("changes the client's 400 content type", message, StringComparison.Ordinal);
            Assert.Contains("BadRequestContent", message, StringComparison.Ordinal);
            Assert.True(
                message.IndexOf("x-atc-suppress: [ATC_API_SRV002]", StringComparison.Ordinal) > fix,
                "The suppression is the escape hatch, after the fix");
            Assert.Contains("keep the string body", message, StringComparison.Ordinal);
            Assert.EndsWith(".yaml", warning.Location.GetLineSpan().Path, StringComparison.Ordinal);
            Assert.True(warning.Location.GetLineSpan().StartLinePosition.Line > 0, "SRV002 is on the operation's line");
        }
        else
        {
            Assert.DoesNotContain(validating, d => d.Id == "ATC_API_SRV002");
        }

        Assert.DoesNotContain(notValidating, d => d.Id == "ATC_API_SRV002");
    }

    /// <summary>
    /// SRV002 is a rule about the specification like the others: x-atc-suppress on the operation, and the marker's
    /// ruleSeverities, switch it off there.
    /// </summary>
    [Theory]
    [InlineData("      x-atc-suppress: [ATC_API_SRV002]\n", "{}")]
    [InlineData("", """{ "ruleSeverities": { "ATC_API_SRV002": "none" } }""")]
    public void Server_SRV002_IsSwitchedOffLikeASpecificationRule(
        string suppress,
        string marker)
    {
        var withPost = Yaml.Replace(
            "components:",
            $$"""
                post:
                  operationId: createThing
            {{suppress}}      requestBody:
                    required: true
                    content:
                      application/json:
                        schema:
                          $ref: '#/components/schemas/Thing'
                  responses:
                    '201':
                      description: Created
                    '400':
                      description: Bad Request
                      content:
                        text/plain:
                          schema:
                            type: string
            components:
            """,
            StringComparison.Ordinal);

        var diagnostics = RunDiagnostics(new ApiServerGenerator(), [Spec(withPost), Marker(".atc-rest-api-server", marker)], Full(includeMinimalApi: true));

        Assert.DoesNotContain(diagnostics, d => d.Id == "ATC_API_SRV002");
    }

    /// <summary>
    /// A client's summary counts its client methods: a client has no handlers.
    /// </summary>
    [Fact]
    public void Client_GenerationSummary_CountsClientMethods()
    {
        var diagnostics = RunDiagnostics(new ApiClientGenerator(), [Spec(Yaml), Marker(".atc-rest-api-client", """{ "generationMode": "TypedClient" }""")], Full());

        var summary = Assert.Single(diagnostics, d => d.Id == Generator.RuleIdentifiers.GenerationSummary).GetMessage(CultureInfo.InvariantCulture);
        Assert.Contains(" client methods, ", summary, StringComparison.Ordinal);
        Assert.DoesNotContain("handlers", summary, StringComparison.Ordinal);
    }

    [Fact]
    public void Domain_InjectLoggerWithoutLoggingAbstractions_ReportsDEP008()
    {
        var marker = Marker(".atc-rest-api-server-handlers", """{ "injectLogger": true }""");
        Assert.Contains("ATC_API_DEP008", Run(new ApiServerDomainGenerator(), [Spec(Yaml), marker], Without("Microsoft.Extensions.Logging")));
        Assert.DoesNotContain("ATC_API_DEP008", Run(new ApiServerDomainGenerator(), [Spec(Yaml), marker], Full()));
    }

    [Fact]
    public void Server_HealthChecksConfiguredAndAHealthPathInTheSpec_ReportsDEP009()
    {
        var withHealthPath = Yaml.Replace("paths:", "paths:\n  /health:\n    get:\n      operationId: getHealth\n      responses:\n        '200':\n          description: OK", StringComparison.Ordinal);
        var marker = Marker(".atc-rest-api-server", """{ "healthChecks": { "enabled": true, "path": "/health" } }""");
        Assert.Contains("ATC_API_DEP009", Run(new ApiServerGenerator(), [Spec(withHealthPath), marker], Full()));
        Assert.DoesNotContain("ATC_API_DEP009", Run(new ApiServerGenerator(), [Spec(Yaml), marker], Full()));
    }

    [Fact]
    public void Server_HealthChecksConfiguredWithoutThePackage_ReportsDEP010()
    {
        var marker = Marker(".atc-rest-api-server", """{ "healthChecks": { "enabled": true } }""");
        Assert.Contains("ATC_API_DEP010", Run(new ApiServerGenerator(), [Spec(Yaml), marker], Without("Atc.Rest.HealthChecks")));
        Assert.DoesNotContain("ATC_API_DEP010", Run(new ApiServerGenerator(), [Spec(Yaml), marker], Plus(Full(), "Atc.Rest.HealthChecks")));
    }

    [Fact]
    public void Server_DocumentThatDoesNotParse_ReportsGEN002()
        => Assert.Contains("ATC_API_GEN002", Run(new ApiServerGenerator(), [Spec(MalformedYaml), Marker(".atc-rest-api-server", "{}")], Full()));

    [Fact]
    public void Client_DocumentThatDoesNotParse_ReportsGEN004()
        => Assert.Contains("ATC_API_GEN004", Run(new ApiClientGenerator(), [Spec(MalformedYaml), Marker(".atc-rest-api-client", "{}")], Full()));

    /// <summary>
    /// A document the parser cannot read says why, not only that: the parser's error (here an openapi version it
    /// does not know) is reported with the parse error.
    /// </summary>
    [Fact]
    public void Server_DocumentThatDoesNotParse_SaysWhy_ReportsGEN002AndVAL001()
    {
        var unknownVersion = Yaml.Replace("openapi: 3.0.3", "openapi: '#/not/a/version'", StringComparison.Ordinal);

        var diagnostics = RunDiagnostics(new ApiServerGenerator(), [Spec(unknownVersion), Marker(".atc-rest-api-server", "{}")], Full());

        Assert.Contains(diagnostics, d => d.Id == "ATC_API_GEN002");
        var why = Assert.Single(diagnostics, d => d.Id == "ATC_API_VAL001");
        Assert.Contains("#/not/a/version", why.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Domain_DocumentThatDoesNotParse_ReportsGEN006()
        => Assert.Contains("ATC_API_GEN006", Run(new ApiServerDomainGenerator(), [Spec(MalformedYaml), Marker(".atc-rest-api-server-handlers", "{}")], Full()));

    [Fact]
    public void Domain_WithoutAnOutputDirectory_ReportsGEN007()
    {
        var ids = Run(new ApiServerDomainGenerator(), [Spec(Yaml), Marker(".atc-rest-api-server-handlers", """{ "generateHandlersOutput": "" }""")], Full());
        Assert.Contains("ATC_API_GEN007", ids);
    }

    /// <summary>
    /// A handler scaffold the generator cannot write (the output folder is a file, a path too long, no access) is a
    /// warning naming the file - the scaffold is still in this build's compilation - not a failed generation.
    /// </summary>
    [Fact]
    public void Domain_ScaffoldThatCannotBeWritten_ReportsGEN019()
    {
        using var project = new IsolatedProjectFolder("atc-gen019");
        var folder = project.Path;

        // The output folder is taken by a file: no scaffold can be written there
        File.WriteAllText(Path.Combine(folder, "Handlers"), "a file, not a folder");
        var marker = Marker(Path.Combine(folder, ".atc-rest-api-server-handlers"), """{ "generateHandlersOutput": "Handlers" }""");

        var diagnostics = RunDiagnostics(new ApiServerDomainGenerator(), [Spec(Yaml, Path.Combine(folder, ProjectName + ".yaml")), marker], Full());

        var warning = Assert.Single(diagnostics, d => d.Id == "ATC_API_GEN019");
        Assert.Equal(DiagnosticSeverity.Warning, warning.Severity);
        Assert.Contains("ListThingsHandler", warning.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain(diagnostics, d => d.Id == "ATC_API_GEN005");
    }

    [Fact]
    public void EndpointInjection_WithoutADocumentForTheProject_ReportsGEN009()
    {
        const string source = """
            namespace Contoso.Host;

            [Atc.Rest.Api.SourceGenerator.EndpointRegistration("Contoso.Api")]
            public static partial class Endpoints
            {
            }
            """;
        Assert.Contains("ATC_API_GEN009", Run(new ApiEndpointInjectionGenerator(), [Spec(Yaml, "Other.yaml")], Full(), source));
        Assert.DoesNotContain("ATC_API_GEN009", Run(new ApiEndpointInjectionGenerator(), [Spec(Yaml)], Full(), source));
    }

    [Fact]
    public void EndpointInjection_AnotherAttributeWithTheSameName_IsIgnored()
    {
        // Only the generator's own attribute (by its full name) triggers the injection, not a namesake
        const string source = """
            namespace Contoso.Other
            {
                [System.AttributeUsage(System.AttributeTargets.Class)]
                public sealed class EndpointRegistrationAttribute(string name) : System.Attribute
                {
                    public string Name { get; } = name;
                }
            }

            namespace Contoso.Host
            {
                [Contoso.Other.EndpointRegistration("Contoso.Api")]
                public static partial class Endpoints
                {
                }
            }
            """;
        Assert.DoesNotContain("ATC_API_GEN009", Run(new ApiEndpointInjectionGenerator(), [Spec(Yaml, "Other.yaml")], Full(), source));
    }

    [Theory]
    [InlineData("server")]
    [InlineData("client")]
    public void Generator_ThatSucceeds_ReportsGEN010(string generator)
    {
        var diagnostics = generator == "server"
            ? RunDiagnostics(new ApiServerGenerator(), [Spec(Yaml), Marker(".atc-rest-api-server", "{}")], Full())
            : RunDiagnostics(new ApiClientGenerator(), [Spec(Yaml), Marker(".atc-rest-api-client", "{}")], Full());
        var summary = Assert.Single(diagnostics, d => d.Id == "ATC_API_GEN010");
        Assert.Equal(DiagnosticSeverity.Info, summary.Severity);
        Assert.Contains("Generated from", summary.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Client_ClientNameUnderPerArea_ReportsCLT002()
    {
        var marker = Marker(".atc-rest-api-client", """{ "generationMode": "TypedClient", "clientGranularity": "PerArea", "clientName": "ContosoClient" }""");
        Assert.Contains("ATC_API_CLT002", Run(new ApiClientGenerator(), [Spec(Yaml), marker], Full()));
        Assert.DoesNotContain("ATC_API_CLT002", Run(new ApiClientGenerator(), [Spec(Yaml), Marker(".atc-rest-api-client", """{ "generationMode": "TypedClient", "clientGranularity": "Single", "clientName": "ContosoClient" }""")], Full()));
    }

    /// <summary>
    /// A schema that inherits itself is reported as the cycle it is (<c>ATC_API_SCH023</c>) by every generator, and
    /// generation stops there: the extractors would inline the cycle without end, which no catch can report.
    /// </summary>
    [Theory]
    [InlineData("server", ".atc-rest-api-server")]
    [InlineData("client", ".atc-rest-api-client")]
    [InlineData("handlers", ".atc-rest-api-server-handlers")]
    public void SchemaCycle_ReportsSCH023_NeverACrash(
        string kind,
        string marker)
    {
        const string cycle = """
            openapi: 3.0.3
            info:
              title: Contoso
              version: 1.0.0
            paths:
              /things:
                get:
                  operationId: listThings
                  responses:
                    '200':
                      description: OK
                      content:
                        application/json:
                          schema:
                            $ref: '#/components/schemas/Thing'
            components:
              schemas:
                Thing:
                  allOf:
                    - $ref: '#/components/schemas/Thing'
                    - type: object
                      properties:
                        name: { type: string }
            """;

        IIncrementalGenerator generator = kind switch
        {
            "server" => new ApiServerGenerator(),
            "client" => new ApiClientGenerator(),
            _ => new ApiServerDomainGenerator(),
        };

        var ids = Run(generator, [Spec(cycle), Marker(marker, "{}")], Full(includeMinimalApi: true));

        Assert.Contains("ATC_API_SCH023", ids);
        Assert.DoesNotContain(ids, id => id is "ATC_API_GEN001" or "ATC_API_GEN003" or "ATC_API_GEN005");
    }

    /// <summary>
    /// A document the OpenAPI parser reads but rejects (a <c>$ref</c> to nothing) is reported with the parser's
    /// own message, not as a generation error.
    /// </summary>
    [Fact]
    public void Server_DocumentTheOpenApiParserRejects_ReportsVAL001()
    {
        var ids = Run(new ApiServerGenerator(), [Spec(NotOpenApiYaml), Marker(".atc-rest-api-server", "{}")], Full());
        Assert.Contains("ATC_API_VAL001", ids);
        Assert.DoesNotContain("ATC_API_GEN001", ids);
    }

    private static (string Path, string Content) Spec(
        string yaml,
        string path = ProjectName + ".yaml")
        => (path, yaml);

    private static (string Path, string Content) Marker(
        string fileName,
        string content)
        => (fileName, content);

    private static HashSet<string> Run(
        IIncrementalGenerator generator,
        (string Path, string Content)[] texts,
        IEnumerable<MetadataReference> references,
        string? source = null)
        => RunDiagnostics(generator, texts, references, source).Select(d => d.Id).ToHashSet(StringComparer.Ordinal);

    private static List<Diagnostic> RunDiagnostics(
        IIncrementalGenerator generator,
        (string Path, string Content)[] texts,
        IEnumerable<MetadataReference> references,
        string? source = null,
        bool requestDelegateGenerator = false)
    {
        var compilation = CSharpCompilation.Create(
            ProjectName,
            source is null ? [] : [CSharpSyntaxTree.ParseText(source)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var driver = CSharpGeneratorDriver
            .Create([generator.AsSourceGenerator()], optionsProvider: new BuildProperties(requestDelegateGenerator))
            .AddAdditionalTexts([.. texts.Select(t => (AdditionalText)new CompilationVerificationHarness.InMemoryAdditionalText(t.Path, t.Content))]);

        driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics, CancellationToken.None);
        return [.. diagnostics];
    }

    /// <summary>
    /// The build properties a generator reads: EnableRequestDelegateGenerator, as the SDK sets it for PublishAot
    /// </summary>
    private sealed class BuildProperties(bool requestDelegateGenerator) : Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptionsProvider
    {
        private readonly Properties options = new(requestDelegateGenerator);

        public override Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions GlobalOptions
            => options;

        public override Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions GetOptions(
            SyntaxTree tree)
            => options;

        public override Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions GetOptions(
            AdditionalText textFile)
            => options;

        private sealed class Properties(bool requestDelegateGenerator) : Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions
        {
            public override bool TryGetValue(
                string key,
                [NotNullWhen(true)] out string? value)
            {
                value = requestDelegateGenerator && key == "build_property.EnableRequestDelegateGenerator" ? "true" : null;
                return value is not null;
            }
        }
    }

    private static List<MetadataReference> Full(bool includeMinimalApi = false)
        => CompilationVerificationHarness.GetFullFrameworkReferences(includeMinimalApi);

    /// <summary>
    /// The full reference set without the assemblies whose name starts with any of the prefixes.
    /// </summary>
    private static List<MetadataReference> Without(
        params string[] assemblyNamePrefixes)
        => Full()
            .Where(r => r is not PortableExecutableReference pe ||
                        !assemblyNamePrefixes.Any(p => Path.GetFileNameWithoutExtension(pe.FilePath ?? string.Empty).StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            .ToList();

    /// <summary>
    /// A reference set plus an empty assembly under the given name (and version), standing in for a package the test
    /// host does not reference itself.
    /// </summary>
    private static List<MetadataReference> Plus(
        List<MetadataReference> references,
        string assemblyName,
        string assemblyVersion = "1.0.0.0")
    {
        var stub = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText($$"""[assembly: System.Reflection.AssemblyVersion("{{assemblyVersion}}")] namespace Stub { internal static class Marker { } }""")],
            CompilationVerificationHarness.GetMinimalReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        return [.. references, stub.ToMetadataReference()];
    }
}