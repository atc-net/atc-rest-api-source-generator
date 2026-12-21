namespace Atc.Rest.Api.Generator.Cli.Tests.Services;

public class TypeScriptClientGenerationServiceTests
{
    [Fact]
    public void Generate_Again_RemovesTheFilesOfRemovedSchemas_AndKeepsHandWrittenFiles()
    {
        const string withOwner = """
                                 openapi: 3.0.0
                                 info:
                                   title: Test API
                                   version: 1.0.0
                                 paths:
                                   /pets:
                                     get:
                                       operationId: listPets
                                       responses:
                                         '200':
                                           description: OK
                                           content:
                                             application/json:
                                               schema:
                                                 $ref: '#/components/schemas/Pet'
                                 components:
                                   schemas:
                                     Pet:
                                       type: object
                                       properties:
                                         owner:
                                           $ref: '#/components/schemas/Owner'
                                     Owner:
                                       type: object
                                       properties:
                                         name:
                                           type: string
                                 """;
        const string withoutOwner = """
                                    openapi: 3.0.0
                                    info:
                                      title: Test API
                                      version: 1.0.0
                                    paths:
                                      /pets:
                                        get:
                                          operationId: listPets
                                          responses:
                                            '200':
                                              description: OK
                                              content:
                                                application/json:
                                                  schema:
                                                    $ref: '#/components/schemas/Pet'
                                    components:
                                      schemas:
                                        Pet:
                                          type: object
                                          properties:
                                            name:
                                              type: string
                                    """;
        var output = Path.Combine(Path.GetTempPath(), "atc-ts-prune", Guid.NewGuid().ToString("N"));

        try
        {
            var config = new TypeScriptClientConfig { GenerateFileHeaders = true, Scaffold = false };
            TypeScriptClientGenerationService.Generate(ParseYaml(withOwner)!, output, config);
            Assert.True(File.Exists(Path.Combine(output, "models", "Owner.ts")));
            var handWritten = Path.Combine(output, "models", "extensions.ts");
            File.WriteAllText(handWritten, "export const answer = 42;\n");

            TypeScriptClientGenerationService.Generate(ParseYaml(withoutOwner)!, output, config);

            Assert.False(File.Exists(Path.Combine(output, "models", "Owner.ts")), "the file of a schema that is gone is removed");
            Assert.True(File.Exists(Path.Combine(output, "models", "Pet.ts")));
            Assert.True(File.Exists(handWritten), "a file without the generated header is never removed");
        }
        finally
        {
            if (Directory.Exists(output))
            {
                Directory.Delete(output, recursive: true);
            }
        }
    }

    [Theory]
    [InlineData(TypeScriptHttpClient.Fetch, TypeScriptHooksStyle.None, false)]
    [InlineData(TypeScriptHttpClient.Fetch, TypeScriptHooksStyle.ReactQuery, true)]
    [InlineData(TypeScriptHttpClient.Axios, TypeScriptHooksStyle.Swr, true)]
    public void Generate_Again_AfterAToolBump_ChangesOnlyTheRootBarrel(
        TypeScriptHttpClient httpClient,
        TypeScriptHooksStyle hooksStyle,
        bool everyOption)
    {
        // A consumer who commits the output and upgrades the tool sees one changed file: the root index.ts, which names
        // the version of the last run. Every other file keeps the version that last changed it - whichever emitter wrote
        // it: the clients, hooks, Zod schemas, MSW mocks, branded ids, servers, webhooks, hubs and the scaffold.
        const string yaml = """
                            openapi: 3.0.3
                            info:
                              title: Test API
                              version: 1.0.0
                            servers:
                              - url: https://api.contoso.com
                                description: Production
                              - url: https://staging.contoso.com
                                description: Staging
                            x-signalr-hubs:
                              notifications:
                                url: /hubs/notifications
                                events:
                                  - name: PetAdopted
                                    payload: '#/components/schemas/Pet'
                            paths:
                              /pets:
                                get:
                                  operationId: listPets
                                  parameters:
                                    - name: limit
                                      in: query
                                      schema: { type: integer }
                                  responses:
                                    '200':
                                      description: OK
                                      content:
                                        application/json:
                                          schema:
                                            type: array
                                            items: { $ref: '#/components/schemas/Pet' }
                                post:
                                  operationId: createPet
                                  requestBody:
                                    required: true
                                    content:
                                      application/json:
                                        schema: { $ref: '#/components/schemas/Pet' }
                                  responses:
                                    '201':
                                      description: Created
                                      content:
                                        application/json:
                                          schema: { $ref: '#/components/schemas/Pet' }
                                    '400':
                                      description: Bad request
                                      content:
                                        application/problem+json:
                                          schema: { $ref: '#/components/schemas/ProblemDetails' }
                              /pets/{petId}:
                                get:
                                  operationId: getPet
                                  parameters:
                                    - name: petId
                                      in: path
                                      required: true
                                      schema: { type: string, format: uuid }
                                  responses:
                                    '200':
                                      description: OK
                                      content:
                                        application/json:
                                          schema: { $ref: '#/components/schemas/Pet' }
                                    '404':
                                      description: Not found
                              /subscriptions:
                                post:
                                  operationId: subscribe
                                  requestBody:
                                    required: true
                                    content:
                                      application/json:
                                        schema: { $ref: '#/components/schemas/SubscriptionRequest' }
                                  callbacks:
                                    onAdopted:
                                      '{$request.body#/callbackUrl}':
                                        post:
                                          requestBody:
                                            required: true
                                            content:
                                              application/json:
                                                schema: { $ref: '#/components/schemas/Pet' }
                                          responses:
                                            '200': { description: OK }
                                  responses:
                                    '201': { description: Created }
                            components:
                              schemas:
                                Pet:
                                  type: object
                                  required: [id, name]
                                  properties:
                                    id: { type: string, format: uuid }
                                    ownerId: { type: string, format: uuid }
                                    name: { type: string }
                                    born: { type: string, format: date }
                                    status: { $ref: '#/components/schemas/PetStatus' }
                                PetStatus:
                                  type: string
                                  enum: [available, sold]
                                SubscriptionRequest:
                                  type: object
                                  properties:
                                    callbackUrl: { type: string, format: uri }
                                ProblemDetails:
                                  type: object
                                  properties:
                                    title: { type: string }
                                    status: { type: integer }
                            """;
        const string olderVersionLine = "// atc-rest-api-gen 0.0.1-older\n";
        var past = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var output = Path.Combine(Path.GetTempPath(), "atc-ts-bump", Guid.NewGuid().ToString("N"));

        try
        {
            var config = new TypeScriptClientConfig
            {
                GenerateFileHeaders = true,
                HttpClient = httpClient,
                HooksStyle = hooksStyle,
                Scaffold = everyOption,
                GenerateZodSchemas = everyOption,
                ZodRuntimeValidate = everyOption,
                GenerateMswHandlers = everyOption,
                BrandedIds = everyOption,
                ConvertDates = everyOption,
                EnumRuntimeValues = everyOption,
            };
            TypeScriptClientGenerationService.Generate(ParseYaml(yaml)!, output, config);
            var files = Directory.GetFiles(output, "*", SearchOption.AllDirectories);
            var stamped = files.Count(file => File.ReadAllText(file).StartsWith(TypeScriptHeaderBuilder.FileHeader, StringComparison.Ordinal));
            Assert.True(stamped > 10, $"the run writes models, enums, the clients and their runtime ({stamped} files with the version)");

            foreach (var file in files)
            {
                File.WriteAllText(file, File.ReadAllText(file).Replace(TypeScriptHeaderBuilder.VersionLine, olderVersionLine, StringComparison.Ordinal));
                File.SetLastWriteTimeUtc(file, past);
            }

            TypeScriptClientGenerationService.Generate(ParseYaml(yaml)!, output, config);

            var changed = files
                .Where(file => File.GetLastWriteTimeUtc(file) != past)
                .Select(file => Path.GetRelativePath(output, file).Replace('\\', '/'))
                .ToList();
            Assert.Equal(["index.ts"], changed);
            Assert.StartsWith(TypeScriptHeaderBuilder.FileHeader, File.ReadAllText(Path.Combine(output, "index.ts")), StringComparison.Ordinal);
            Assert.Equal(files.Length, Directory.GetFiles(output, "*", SearchOption.AllDirectories).Length);
        }
        finally
        {
            if (Directory.Exists(output))
            {
                Directory.Delete(output, recursive: true);
            }
        }
    }

    [Fact]
    public void Generate_OperationWithCookieParameter_EmitsWarningNamingParamAndOperation()
    {
        const string yaml = """
                            openapi: 3.0.0
                            info:
                              title: Test API
                              version: 1.0.0
                            paths:
                              /users/{userId}:
                                get:
                                  operationId: getUser
                                  parameters:
                                    - name: userId
                                      in: path
                                      required: true
                                      schema: { type: string }
                                    - name: sessionId
                                      in: cookie
                                      schema: { type: string }
                                  responses:
                                    '200': { description: OK }
                            """;
        var document = ParseYaml(yaml);
        Assert.NotNull(document);

        var config = new TypeScriptClientConfig { DryRun = true };

        var result = TypeScriptClientGenerationService.Generate(document, outputPath: "n/a", config);

        // Cookie params are deliberately not emitted in the TS client, but silent skipping
        // is bad DX — the warning surfaces the skip so spec authors know what to expect.
        var warning = Assert.Single(result.Warnings);
        Assert.Contains("GET /users/{userId}", warning, StringComparison.Ordinal);
        Assert.Contains("sessionId", warning, StringComparison.Ordinal);
        Assert.Contains("credentials: 'include'", warning, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_PathItemLevelCookieParameter_IncludedInWarning()
    {
        // Cookie params can be declared at the path-item level so every operation under
        // that path inherits them; the warning needs to surface those too, not just the
        // operation-level ones.
        const string yaml = """
                            openapi: 3.0.0
                            info:
                              title: Test API
                              version: 1.0.0
                            paths:
                              /items:
                                parameters:
                                  - name: tenantId
                                    in: cookie
                                    schema: { type: string }
                                get:
                                  operationId: listItems
                                  responses:
                                    '200': { description: OK }
                            """;
        var document = ParseYaml(yaml);
        Assert.NotNull(document);

        var config = new TypeScriptClientConfig { DryRun = true };

        var result = TypeScriptClientGenerationService.Generate(document, outputPath: "n/a", config);

        var warning = Assert.Single(result.Warnings);
        Assert.Contains("tenantId", warning, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_NoCookieParameters_WarningsListEmpty()
    {
        const string yaml = """
                            openapi: 3.0.0
                            info:
                              title: Test API
                              version: 1.0.0
                            paths:
                              /items:
                                get:
                                  operationId: listItems
                                  responses:
                                    '200': { description: OK }
                            """;
        var document = ParseYaml(yaml);
        Assert.NotNull(document);

        var config = new TypeScriptClientConfig { DryRun = true };

        var result = TypeScriptClientGenerationService.Generate(document, outputPath: "n/a", config);

        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Generate_MultipleCookieParametersOnOneOperation_SingleWarningListsAll()
    {
        // One warning per operation keeps the report from blowing up on ops that declare
        // several cookie params (e.g. session + tenant + locale).
        const string yaml = """
                            openapi: 3.0.0
                            info:
                              title: Test API
                              version: 1.0.0
                            paths:
                              /dashboard:
                                get:
                                  operationId: getDashboard
                                  parameters:
                                    - name: sessionId
                                      in: cookie
                                      schema: { type: string }
                                    - name: tenantId
                                      in: cookie
                                      schema: { type: string }
                                    - name: locale
                                      in: cookie
                                      schema: { type: string }
                                  responses:
                                    '200': { description: OK }
                            """;
        var document = ParseYaml(yaml);
        Assert.NotNull(document);

        var config = new TypeScriptClientConfig { DryRun = true };

        var result = TypeScriptClientGenerationService.Generate(document, outputPath: "n/a", config);

        var warning = Assert.Single(result.Warnings);
        Assert.Contains("sessionId", warning, StringComparison.Ordinal);
        Assert.Contains("tenantId", warning, StringComparison.Ordinal);
        Assert.Contains("locale", warning, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_WithMswEnabled_EmitsMocksIndexBarrel()
    {
        // The root api/index.ts re-exports './mocks' when
        // any MSW handler files are written, but the generator never emitted a
        // mocks/index.ts barrel — strict tsc -b failed with TS2307.
        const string yaml = """
                            openapi: 3.0.0
                            info: { title: t, version: '1' }
                            paths:
                              /items:
                                get:
                                  operationId: listItems
                                  responses:
                                    '200': { description: OK }
                            """;
        var document = ParseYaml(yaml);
        Assert.NotNull(document);

        using var output = new TempDirectory();
        var config = new TypeScriptClientConfig
        {
            DryRun = false,
            GenerateMswHandlers = true,
        };

        TypeScriptClientGenerationService.Generate(document, output.Path, config);

        var mocksIndex = Path.Combine(output.Path, "mocks", "index.ts");
        Assert.True(File.Exists(mocksIndex), $"Expected mocks/index.ts to be emitted at {mocksIndex}");

        var content = File.ReadAllText(mocksIndex);

        // The barrel must re-export './handlers' so consumers picking up the root
        // `export * from './mocks'` still see the combined handlers array.
        Assert.Contains("from './handlers'", content, StringComparison.Ordinal);
    }

    [Fact]
    public void Generate_WithMswEnabled_HandlersMatchAnApiWithABasePath()
    {
        // AsyncEnumerableHooks declares `servers: - url: /api/v1`, so the client requests /api/v1/items; a handler
        // for '/items' never matches. The handlers match any origin and base path (an MSW `*` prefix), so the mocks
        // answer whatever base URL the ApiClient is given.
        var document = ParseYaml(File.ReadAllText(CliTestHelper.GetScenarioYamlPath("AsyncEnumerableHooks")));
        Assert.NotNull(document);

        using var output = new TempDirectory();
        TypeScriptClientGenerationService.Generate(
            document,
            output.Path,
            new TypeScriptClientConfig { DryRun = false, GenerateMswHandlers = true });

        var content = File.ReadAllText(Path.Combine(output.Path, "mocks", "items.ts"));

        Assert.Contains("http.get('*/items', () => {", content, StringComparison.Ordinal);
        Assert.Contains("http.get('*/items/:itemId/logs', () => {", content, StringComparison.Ordinal);
        Assert.DoesNotContain("http.get('/items'", content, StringComparison.Ordinal);
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "atc-msw-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, recursive: true);
                }
            }
            catch (IOException)
            {
                // Best effort cleanup.
            }
        }
    }

    private static OpenApiDocument? ParseYaml(string yaml)
        => OpenApiDocumentHelper.TryParseYaml(yaml, "test.yaml", out var document)
            ? document
            : null;
}