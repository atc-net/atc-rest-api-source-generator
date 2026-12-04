namespace Atc.Rest.Api.Generator.Tests.Extractors;

public class EndpointDefinitionExtractorTests
{
    // ========== GetCommonPathPrefix - Empty input ==========
    [Fact]
    public void GetCommonPathPrefix_EmptyList_ReturnsEmpty()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix([]);
        Assert.Equal(string.Empty, result);
    }

    // ========== GetCommonPathPrefix - Single path ==========
    [Theory]
    [InlineData("/pets", "/pets")]
    [InlineData("/pets/{petId}", "/pets")]
    [InlineData("/users", "/users")]
    [InlineData("/users/{userId}", "/users")]
    [InlineData("/health", "/health")]
    [InlineData("/accounts", "/accounts")]
    [InlineData("/admin", "/admin")]
    [InlineData("/orders", "/orders")]
    [InlineData("/reports", "/reports")]
    [InlineData("/notifications", "/notifications")]
    [InlineData("/categories", "/categories")]
    [InlineData("/products", "/products")]
    [InlineData("/webhooks", "/webhooks")]
    [InlineData("/exports", "/exports")]
    [InlineData("/colors", "/colors")]
    [InlineData("/coordinates", "/coordinates")]
    [InlineData("/documents", "/documents")]
    public void GetCommonPathPrefix_SingleSimplePath_ReturnsFirstSegment(
        string path,
        string expected)
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix([path]);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("/pet/findByStatus", "/pet")]
    [InlineData("/pet/findByTags", "/pet")]
    [InlineData("/pet/{petId}/uploadImage", "/pet")]
    [InlineData("/store/inventory", "/store")]
    [InlineData("/store/order", "/store")]
    [InlineData("/store/order/{orderId}", "/store")]
    [InlineData("/user/createWithList", "/user")]
    [InlineData("/user/login", "/user")]
    [InlineData("/user/logout", "/user")]
    [InlineData("/admin/settings", "/admin")]
    [InlineData("/me/profile", "/me")]
    [InlineData("/public/health", "/public")]
    [InlineData("/external/payment", "/external")]
    [InlineData("/reports/generate", "/reports")]
    [InlineData("/accounts/paginated", "/accounts")]
    [InlineData("/accounts/async-enumerable", "/accounts")]
    [InlineData("/coordinates/list", "/coordinates")]
    [InlineData("/orders/{orderId}/tracking", "/orders")]
    public void GetCommonPathPrefix_SingleMultiSegmentPath_ReturnsFirstSegmentOnly(
        string path,
        string expected)
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix([path]);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("/edge-provider/devices/{providerDeviceId}/opc-ua/command/scan", "/edge-provider")]
    [InlineData("/device-management/devices", "/device-management")]
    [InlineData("/insights/devices", "/insights")]
    public void GetCommonPathPrefix_SingleDeepPath_ReturnsFirstSegmentOnly(
        string path,
        string expected)
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix([path]);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("/files/form-data/multiFile", "/files")]
    [InlineData("/files/form-data/singleFile", "/files")]
    [InlineData("/tests/create/create-empty", "/tests")]
    [InlineData("/tests/create/create-location-body", "/tests")]
    public void GetCommonPathPrefix_SingleThreeSegmentPath_ReturnsFirstSegmentOnly(
        string path,
        string expected)
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix([path]);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void GetCommonPathPrefix_SinglePathParameterOnly_ReturnsSlash()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(["/{id}"]);
        Assert.Equal("/", result);
    }

    [Fact]
    public void GetCommonPathPrefix_SingleSlash_ReturnsSlash()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(["/"]);
        Assert.Equal("/", result);
    }

    // ========== GetCommonPathPrefix - Multiple paths with common root ==========
    [Fact]
    public void GetCommonPathPrefix_PetsGroup_ReturnsPets()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/pets",
            "/pets/{petId}",
        ]);

        Assert.Equal("/pets", result);
    }

    [Fact]
    public void GetCommonPathPrefix_UsersGroupWithSubpaths_ReturnsUsers()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/users",
            "/users/{userId}",
        ]);

        Assert.Equal("/users", result);
    }

    [Fact]
    public void GetCommonPathPrefix_AccountsGroupMultipleVariants_ReturnsAccounts()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/accounts",
            "/accounts/{accountId}",
            "/accounts/paginated",
            "/accounts/async-enumerable",
        ]);

        Assert.Equal("/accounts", result);
    }

    [Fact]
    public void GetCommonPathPrefix_PetStoreFullPetGroup_ReturnsPet()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/pet",
            "/pet/{petId}",
            "/pet/findByStatus",
            "/pet/findByTags",
            "/pet/{petId}/uploadImage",
        ]);

        Assert.Equal("/pet", result);
    }

    [Fact]
    public void GetCommonPathPrefix_StoreGroup_ReturnsStore()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/store/inventory",
            "/store/order",
            "/store/order/{orderId}",
        ]);

        Assert.Equal("/store", result);
    }

    [Fact]
    public void GetCommonPathPrefix_UserGroup_ReturnsUser()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/user",
            "/user/{username}",
            "/user/createWithList",
            "/user/login",
            "/user/logout",
        ]);

        Assert.Equal("/user", result);
    }

    [Fact]
    public void GetCommonPathPrefix_FilesGroup_ReturnsCommonPrefix()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/files/form-data/multiFile",
            "/files/form-data/singleFile",
        ]);

        Assert.Equal("/files/form-data", result);
    }

    [Fact]
    public void GetCommonPathPrefix_NotificationsSubscriptionsGroup_ReturnsFullCommon()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/notifications/subscriptions",
            "/notifications/subscriptions/{subscriptionId}",
        ]);

        Assert.Equal("/notifications/subscriptions", result);
    }

    // ========== GetCommonPathPrefix - Multiple paths with param breaking ==========
    [Fact]
    public void GetCommonPathPrefix_MultiplePathsStopsAtParam()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/orders/{orderId}/tracking",
            "/orders/{orderId}/items",
        ]);

        Assert.Equal("/orders", result);
    }

    // ========== GetCommonPathPrefix - Multiple paths no common prefix ==========
    [Fact]
    public void GetCommonPathPrefix_NoCommonPrefix_ReturnsSlash()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/devices",
            "/insights",
        ]);

        Assert.Equal("/", result);
    }

    [Fact]
    public void GetCommonPathPrefix_MixedGroupNoCommon_ReturnsSlash()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/admin/settings",
            "/orders",
            "/reports",
        ]);

        Assert.Equal("/", result);
    }

    // ========== GetCommonPathPrefix - API-versioned paths ==========
    [Fact]
    public void GetCommonPathPrefix_ApiVersionedPaths_ReturnsFullCommonPrefix()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/api/v1/charge-points",
            "/api/v1/charge-points/{chargePointId}",
        ]);

        Assert.Equal("/api/v1/charge-points", result);
    }

    [Fact]
    public void GetCommonPathPrefix_ApiVersionedPathsStopsAtParam()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/api/v1/charge-points/{chargePointId}/logs",
            "/api/v1/charge-points/{chargePointId}/reboot",
        ]);

        Assert.Equal("/api/v1/charge-points", result);
    }

    [Fact]
    public void GetCommonPathPrefix_ApiVersionedWithMapSuffix()
    {
        var result = EndpointDefinitionExtractor.GetCommonPathPrefix(
        [
            "/api/v1/charge-points",
            "/api/v1/charge-points/{chargePointId}",
            "/api/v1/charge-points/map",
        ]);

        Assert.Equal("/api/v1/charge-points", result);
    }

    // ========== Validation: cookie names, the JSON-only body reader ==========
    private const string ValidationYaml = """
                                          openapi: 3.0.3
                                          info: { title: Shop, version: 1.0.0 }
                                          paths:
                                            /carts:
                                              get:
                                                operationId: getCart
                                                parameters:
                                                  - { name: session, in: cookie, schema: { type: string, minLength: 8 } }
                                                responses: { '204': { description: OK } }
                                            /products:
                                              get:
                                                operationId: listProducts
                                                parameters:
                                                  - { name: code, in: query, schema: { $ref: '#/components/schemas/ProductCode' } }
                                                responses: { '204': { description: OK } }
                                            /orders:
                                              post:
                                                operationId: createOrder
                                                requestBody: { required: true, content: { application/json: { schema: { $ref: '#/components/schemas/Order' } } } }
                                                responses: { '204': { description: OK } }
                                          components:
                                            schemas:
                                              ProductCode: { type: string, pattern: '^[A-Z]{2}\d{4}$' }
                                              Order:
                                                type: object
                                                properties:
                                                  productCode: { $ref: '#/components/schemas/ProductCode' }
                                          """;

    [Fact]
    public void Extract_ACookieParameter_NamesTheCookieInTheValidationProblem()
    {
        var bodies = EndpointBodies(ValidationYaml);

        Assert.Contains(".WithCookieValidationNames()\n    .AddEndpointFilter<ValidationFilter<GetCartParameters>>()", bodies["GetCart"], StringComparison.Ordinal);
        Assert.DoesNotContain("WithCookieValidationNames", bodies["ListProducts"], StringComparison.Ordinal);
        Assert.DoesNotContain("WithCookieValidationNames", bodies["CreateOrder"], StringComparison.Ordinal);
    }

    [Fact]
    public void Extract_AJsonOnlyModelBody_IsReadByTheGeneratedReader()
    {
        var bodies = EndpointBodies(ValidationYaml);

        Assert.Contains(".WithRequestBodyProblems()", bodies["CreateOrder"], StringComparison.Ordinal);
        Assert.Contains(".Accepts<Order>(\"application/json\")", bodies["CreateOrder"], StringComparison.Ordinal);
        Assert.DoesNotContain("WithRequestBodyProblems", bodies["ListProducts"], StringComparison.Ordinal);
    }

    // ========== Namespace Segment Conflict Tests ==========
    [Fact]
    public void Extract_SchemaNameMatchingNamespaceSegment_ProducesFullyQualifiedType()
    {
        // Arrange: Schema "Device" conflicts with namespace segment "Device" in "Contoso.Data.Device.Management"
        const string yaml = """
                            openapi: "3.1.1"
                            info:
                              title: Test API
                              version: "1.0.0"
                            paths:
                              /devices/{id}:
                                get:
                                  operationId: getDeviceById
                                  parameters:
                                    - name: id
                                      in: path
                                      required: true
                                      schema:
                                        type: string
                                  responses:
                                    '200':
                                      description: OK
                                      content:
                                        application/json:
                                          schema:
                                            $ref: '#/components/schemas/Device'
                                    '404':
                                      description: Not Found
                            components:
                              schemas:
                                Device:
                                  type: object
                                  properties:
                                    id:
                                      type: string
                            """;

        var document = OpenApiDocumentHelper.ParseYaml(yaml);
        var registry = TypeConflictRegistry.Build(document, "Contoso.Data.Device.Management", "Devices");
        var modelNames = document.Components?.Schemas?.Keys ?? [];
        var systemTypeResolver = new SystemTypeConflictResolver(modelNames);

        // Act
        var (_, classes) = EndpointDefinitionExtractor.Extract(
            document,
            "Contoso.Data.Device.Management",
            "Devices",
            registry,
            systemTypeResolver);

        // Assert: generated endpoint code should use FQN for Device in .Produces<>()
        Assert.NotNull(classes);
        Assert.NotEmpty(classes);

        var allMethodBodies = classes
            .SelectMany(c => c.Methods ?? [])
            .Select(m => m.Content ?? string.Empty)
            .Aggregate(string.Empty, (a, b) => a + b);

        // Should contain the FQN, not just "Device"
        Assert.Contains("Contoso.Data.Device.Management.Generated.Devices.Models.Device", allMethodBodies, StringComparison.Ordinal);
    }

    // ========== Tag.Summary in namespace doc comment ==========
    [Fact]
    public void Extract_WithOpenApiTagStrategy_AndTagSummary_UsesTagSummaryAsDocComment()
    {
        // Arrange — A7: OpenApiTag.Summary surfaces in the generated endpoint class doc comment
        const string yaml = """
                            openapi: "3.2.0"
                            info:
                              title: Test
                              version: 1.0.0
                            tags:
                              - name: Pets
                                summary: Everything about your Pets
                            paths:
                              /pets:
                                get:
                                  operationId: listPets
                                  tags:
                                    - Pets
                                  responses:
                                    '200':
                                      description: OK
                            """;

        var document = OpenApiDocumentHelper.ParseYaml(yaml);
        var resolver = new SystemTypeConflictResolver(Array.Empty<string>());

        // Act
        var (_, classes) = EndpointDefinitionExtractor.Extract(
            document,
            "TestApi",
            registry: null,
            systemTypeResolver: resolver,
            subFolderStrategy: SubFolderStrategyType.OpenApiTag);

        // Assert
        Assert.NotNull(classes);
        Assert.NotEmpty(classes);
        var petsClass = classes.FirstOrDefault(c => c.ClassTypeName == "PetsEndpointDefinition");
        Assert.NotNull(petsClass);
        Assert.Equal("Everything about your Pets", petsClass.DocumentationTags?.Summary);
    }

    [Fact]
    public void Extract_WithOpenApiTagStrategy_AndNoTagSummary_UsesFallbackDocComment()
    {
        // Arrange — without Summary, fallback to "Endpoint definitions for {segment}."
        const string yaml = """
                            openapi: "3.2.0"
                            info:
                              title: Test
                              version: 1.0.0
                            paths:
                              /pets:
                                get:
                                  operationId: listPets
                                  tags:
                                    - Pets
                                  responses:
                                    '200':
                                      description: OK
                            """;

        var document = OpenApiDocumentHelper.ParseYaml(yaml);
        var resolver = new SystemTypeConflictResolver(Array.Empty<string>());

        // Act
        var (_, classes) = EndpointDefinitionExtractor.Extract(
            document,
            "TestApi",
            registry: null,
            systemTypeResolver: resolver,
            subFolderStrategy: SubFolderStrategyType.OpenApiTag);

        // Assert
        Assert.NotNull(classes);
        Assert.NotEmpty(classes);
        var petsClass = classes.FirstOrDefault(c => c.ClassTypeName == "PetsEndpointDefinition");
        Assert.NotNull(petsClass);
        Assert.Equal("Endpoint definitions for Pets.", petsClass.DocumentationTags?.Summary);
    }

    // ========== Rate limiting: reuse RateLimitPolicies const instead of a raw string literal ==========
    [Fact]
    public void Extract_WithGroupLevelRateLimitPolicy_ReferencesRateLimitPoliciesConstant()
    {
        // Arrange - path-level policy shared by every operation in the segment, so it is
        // applied once on the route group chain (GetGroupLevelRateLimiting).
        const string yaml = """
                            openapi: 3.0.0
                            info:
                              title: Test
                              version: 1.0.0
                            paths:
                              /orders:
                                x-ratelimit-policy: orders-standard
                                x-ratelimit-permit-limit: 100
                                get:
                                  operationId: listOrders
                                  responses:
                                    '200':
                                      description: OK
                            """;

        var document = OpenApiDocumentHelper.ParseYaml(yaml);
        var resolver = new SystemTypeConflictResolver([]);

        // Act
        var (_, classes) = EndpointDefinitionExtractor.Extract(
            document,
            "TestApi",
            registry: null,
            systemTypeResolver: resolver);

        // Assert
        Assert.NotNull(classes);
        var defineEndpoints = classes
            .SelectMany(c => c.Methods ?? [])
            .FirstOrDefault(m => m.Name == "DefineEndpoints");

        Assert.NotNull(defineEndpoints);
        Assert.Contains(".RequireRateLimiting(RateLimitPolicies.OrdersStandard)", defineEndpoints.Content, StringComparison.Ordinal);
        Assert.DoesNotContain("\"orders-standard\"", defineEndpoints.Content, StringComparison.Ordinal);
    }

    [Fact]
    public void Extract_WithOperationLevelRateLimitOverride_ReferencesRateLimitPoliciesConstant()
    {
        // Arrange - the group shares "orders-standard", but deleteOrder overrides with
        // "orders-strict", so it must get its own operation-level RequireRateLimiting call.
        const string yaml = """
                            openapi: 3.0.0
                            info:
                              title: Test
                              version: 1.0.0
                            paths:
                              /orders/{orderId}:
                                x-ratelimit-policy: orders-standard
                                parameters:
                                  - name: orderId
                                    in: path
                                    required: true
                                    schema:
                                      type: string
                                get:
                                  operationId: getOrderById
                                  responses:
                                    '200':
                                      description: OK
                                delete:
                                  operationId: deleteOrder
                                  x-ratelimit-policy: orders-strict
                                  x-ratelimit-permit-limit: 10
                                  responses:
                                    '204':
                                      description: No Content
                            """;

        var document = OpenApiDocumentHelper.ParseYaml(yaml);
        var resolver = new SystemTypeConflictResolver(Array.Empty<string>());

        // Act
        var (_, classes) = EndpointDefinitionExtractor.Extract(
            document,
            "TestApi",
            registry: null,
            systemTypeResolver: resolver);

        // Assert
        Assert.NotNull(classes);
        var defineEndpoints = classes
            .SelectMany(c => c.Methods ?? [])
            .FirstOrDefault(m => m.Name == "DefineEndpoints");

        Assert.NotNull(defineEndpoints);
        Assert.Contains(".RequireRateLimiting(RateLimitPolicies.OrdersStandard)", defineEndpoints.Content, StringComparison.Ordinal);
        Assert.Contains(".RequireRateLimiting(RateLimitPolicies.OrdersStrict)", defineEndpoints.Content, StringComparison.Ordinal);
        Assert.DoesNotContain("\"orders-strict\"", defineEndpoints.Content, StringComparison.Ordinal);
    }

    private const string ScopedSecurityYaml = """
                                             openapi: 3.0.0
                                             info:
                                               title: Test
                                               version: 1.0.0
                                             paths:
                                               /orders:
                                                 get:
                                                   operationId: listOrders
                                                   security:
                                                     - oauth2: ["orders:read"]
                                                   responses:
                                                     '200':
                                                       description: OK
                                               /orders/{orderId}:
                                                 get:
                                                   operationId: getOrderById
                                                   parameters:
                                                     - { name: orderId, in: path, required: true, schema: { type: string } }
                                                   security:
                                                     - api_key: []
                                                     - oauth2: ["orders:read"]
                                                   responses:
                                                     '200':
                                                       description: OK
                                                 delete:
                                                   operationId: deleteOrder
                                                   parameters:
                                                     - { name: orderId, in: path, required: true, schema: { type: string } }
                                                   security:
                                                     - api_key: []
                                                   responses:
                                                     '204':
                                                       description: No Content
                                             components:
                                               securitySchemes:
                                                 api_key:
                                                   type: apiKey
                                                   in: header
                                                   name: X-API-Key
                                                 oauth2:
                                                   type: oauth2
                                                   flows:
                                                     clientCredentials:
                                                       tokenUrl: https://auth.example.com/token
                                                       scopes:
                                                         "orders:read": Read orders
                                             """;

    /// <summary>
    /// A requirement with scopes is enforced: next to the authentication policy, the endpoint requires the generated
    /// scope policy (registered by AddApiSecurityPolicies). A requirement without scopes requires authentication only.
    /// </summary>
    [Fact]
    public void Extract_WithScopedSecurity_RequiresTheScopePolicy()
    {
        // Arrange
        var document = OpenApiDocumentHelper.ParseYaml(ScopedSecurityYaml);
        var resolver = new SystemTypeConflictResolver([]);

        // Act
        var (_, classes) = EndpointDefinitionExtractor.Extract(
            document,
            "TestApi",
            registry: null,
            systemTypeResolver: resolver);

        // Assert
        var defineEndpoints = Assert.Single(classes!.SelectMany(c => c.Methods ?? []), m => m.Name == "DefineEndpoints");
        var listOrders = Registration(defineEndpoints.Content, "ListOrders");
        Assert.Contains(".AddAuthenticationSchemes(\"oauth2\")", listOrders, StringComparison.Ordinal);
        Assert.Contains(".RequireAuthorization(SecurityPolicies.Oauth2OrdersRead)", listOrders, StringComparison.Ordinal);

        // Alternatives: the key alone, or a token with the scope - one any-of policy
        var getOrderById = Registration(defineEndpoints.Content, "GetOrderById");
        Assert.Contains(".AddAuthenticationSchemes(\"api_key\", \"oauth2\")", getOrderById, StringComparison.Ordinal);
        Assert.Contains(".RequireAuthorization(SecurityPolicies.ApiKeyOrOauth2OrdersRead)", getOrderById, StringComparison.Ordinal);

        var deleteOrder = Registration(defineEndpoints.Content, "DeleteOrder");
        Assert.DoesNotContain("SecurityPolicies.", deleteOrder, StringComparison.Ordinal);
    }

    [Fact]
    public void Extract_UrlEncodedFormBody_BindsTheFieldsAndAcceptsTheForm()
    {
        // A URL-encoded form is bound field by field like a multipart one: the handler takes [FromForm] parameters,
        // builds the model, and the route accepts the form's media type (form binding opts the endpoint into
        // antiforgery validation, so it is disabled as for a file upload)
        var document = OpenApiDocumentHelper.ParseYaml("""
            openapi: 3.0.0
            info: { title: T, version: 1.0.0 }
            paths:
              /login:
                post:
                  operationId: login
                  requestBody:
                    required: true
                    content:
                      application/x-www-form-urlencoded:
                        schema: { $ref: '#/components/schemas/Credentials' }
                  responses:
                    '204': { description: ok }
            components:
              schemas:
                Credentials:
                  type: object
                  required: [user]
                  properties:
                    user: { type: string }
                    remember: { type: boolean }
            """);

        var (_, classes) = EndpointDefinitionExtractor.Extract(document, "TestApi", registry: null, systemTypeResolver: new SystemTypeConflictResolver([]));

        var methods = classes!.SelectMany(c => c.Methods ?? []).ToList();
        var login = Registration(Assert.Single(methods, m => m.Name == "DefineEndpoints").Content, "Login");
        Assert.Contains(".Accepts<Credentials>(\"application/x-www-form-urlencoded\")", login, StringComparison.Ordinal);
        Assert.Contains(".DisableAntiforgery()", login, StringComparison.Ordinal);

        var handler = Assert.Single(methods, m => m.Name == "Login");
        var user = Assert.Single(handler.Parameters!, p => p.Name == "user");
        Assert.Equal("FromForm", Assert.Single(user.Attributes!).Name);
        Assert.Contains("new Credentials(User: user ?? string.Empty, Remember: remember)", handler.Content, StringComparison.Ordinal);
    }

    [Fact]
    public void Extract_InlineResponsesOfAnOperationWithoutOperationId_ProducesTheResultClassTypes()
    {
        // Arrange: no operationId, so both name the inline records after method + path
        const string yaml = """
                            openapi: 3.1.0
                            info:
                              title: Reports
                              version: 1.0.0
                            paths:
                              /reports:
                                get:
                                  responses:
                                    '200':
                                      description: OK
                                      content:
                                        application/json:
                                          schema:
                                            type: array
                                            items:
                                              type: object
                                              properties:
                                                name:
                                                  type: string
                                post:
                                  responses:
                                    '201':
                                      description: Created
                                      content:
                                        application/json:
                                          schema:
                                            type: object
                                            properties:
                                              id:
                                                type: string
                            """;

        var document = OpenApiDocumentHelper.ParseYaml(yaml);
        var registry = TypeConflictRegistry.Build(document, "Contoso", "Reports");
        var systemTypeResolver = new SystemTypeConflictResolver([]);

        // Act
        var (_, inlineSchemas) = ResultClassExtractor.ExtractWithInlineSchemas(document, "Contoso", "Reports", registry, systemTypeResolver);
        var (_, classes) = EndpointDefinitionExtractor.Extract(document, "Contoso", "Reports", registry, systemTypeResolver);

        // Assert
        Assert.NotNull(classes);
        var content = string.Join("\n", classes.SelectMany(c => c.Methods ?? []).Select(m => m.Content ?? string.Empty));
        Assert.Equal(2, inlineSchemas.Count);

        foreach (var typeName in inlineSchemas.Keys)
        {
            Assert.Contains(typeName, content, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("Unknown", content, StringComparison.Ordinal);
    }

    /// <summary>
    /// A success body declared only under another JSON media type (<c>application/hal+json</c>, a vendor
    /// <c>+json</c>) is advertised with it - <c>Produces&lt;T&gt;()</c> alone means <c>application/json</c> - for every
    /// success status with a body; one under <c>application/json</c> keeps the default.
    /// </summary>
    [Theory]
    [InlineData("200")]
    [InlineData("201")]
    [InlineData("202")]
    [InlineData("203")]
    [InlineData("206")]
    [InlineData("207")]
    [InlineData("208")]
    [InlineData("226")]
    public void Extract_ASuccessBodyUnderAnotherJsonMediaType_IsAdvertisedWithIt(
        string statusCode)
    {
        foreach (var (mediaType, expected) in new[] { ("application/hal+json", ", \"application/hal+json\")"), ("application/vnd.contoso.v1+json", ", \"application/vnd.contoso.v1+json\")"), ("application/json", null) })
        {
            var (_, classes) = EndpointDefinitionExtractor.Extract(SuccessBodyUnder(statusCode, mediaType), "TestApi", "Pets", registry: null, new SystemTypeConflictResolver(["Pet"]));
            var produces = classes!
                .SelectMany(c => c.Methods ?? [])
                .Select(m => m.Content ?? string.Empty)
                .SelectMany(c => c.Split('\n'))
                .Single(line => line.Contains(".Produces<", StringComparison.Ordinal)).Trim();

            if (expected is null)
            {
                Assert.DoesNotContain("+json", produces, StringComparison.Ordinal);
            }
            else
            {
                Assert.EndsWith(expected, produces, StringComparison.Ordinal);
            }
        }
    }

    /// <summary>
    /// The wire binding step answers a required query or header parameter that was not sent on every endpoint - with
    /// the ValidationFilter too: the step runs before the framework binds, which in Development throws before any
    /// filter runs, and the filter cannot tell a missing value type from its default.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Extract_TheWireBindingStep_RequiresTheParameters_WithOrWithoutTheValidationFilter(
        bool useValidationFilter)
    {
        var document = OpenApiDocumentHelper.ParseYaml("""
            openapi: 3.0.3
            info: { title: T, version: 1.0.0 }
            paths:
              /meters:
                get:
                  operationId: listMeters
                  parameters:
                    - { name: limit, in: query, required: true, schema: { type: integer, format: int32 } }
                    - { name: X-Tenant, in: header, required: true, schema: { type: string } }
                  responses:
                    '200': { description: OK }
            """);
        var (_, classes) = EndpointDefinitionExtractor.Extract(
            document,
            "Shop",
            TypeConflictRegistry.Build(document, "Shop", "Shop"),
            new SystemTypeConflictResolver([]),
            useMinimalApiPackage: true,
            useValidationFilter: useValidationFilter);

        var content = string.Join("\n", classes!.SelectMany(c => c.Methods ?? []).Select(m => m.Content ?? string.Empty));

        Assert.Contains(".WithWireBinding(ListMetersParametersWire.Parameters, requireParameters: true)", content, StringComparison.Ordinal);
        Assert.Equal(useValidationFilter, content.Contains("ValidationFilter<ListMetersParameters>", StringComparison.Ordinal));
    }

    /// <summary>
    /// The chained calls of one endpoint registration: from its MapX up to the next blank line.
    /// </summary>
    private static string Registration(
        string content,
        string methodName)
    {
        var start = content.IndexOf($", {methodName})", StringComparison.Ordinal);
        Assert.True(start >= 0, $"no registration for {methodName}");
        var end = content.IndexOf("\n\n", start, StringComparison.Ordinal);
        return end < 0 ? content[start..] : content[start..end];
    }

    private static Dictionary<string, string> EndpointBodies(string yaml)
    {
        var document = OpenApiDocumentHelper.ParseYaml(yaml);
        var registry = TypeConflictRegistry.Build(document, "Shop", "Shop");
        var (_, classes) = EndpointDefinitionExtractor.Extract(
            document,
            "Shop",
            registry,
            new SystemTypeConflictResolver(document.Components?.Schemas?.Keys ?? []),
            useMinimalApiPackage: true,
            useValidationFilter: true);

        Assert.NotNull(classes);
        var content = string.Join("\n", classes.SelectMany(c => c.Methods ?? []).Select(m => (m.Content ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal)));

        // Each operation's registration, from its Map call to the next one
        return new[] { "GetCart", "ListProducts", "CreateOrder" }.ToDictionary(
            name => name,
            name =>
            {
                var start = content.IndexOf($"{name}Parameters", StringComparison.Ordinal);
                Assert.True(start >= 0, $"{name} is not mapped:\n{content}");
                var mapStart = content.LastIndexOf(".Map", start, StringComparison.Ordinal);
                var next = content.IndexOf(".Map", start, StringComparison.Ordinal);
                return content[mapStart..(next < 0 ? content.Length : next)];
            },
            StringComparer.Ordinal);
    }

    private static OpenApiDocument SuccessBodyUnder(
        string statusCode,
        string mediaType)
        => OpenApiDocumentHelper.ParseYaml($$"""
            openapi: 3.0.0
            info: { title: T, version: 1.0.0 }
            paths:
              /pets/{petId}:
                get:
                  operationId: getPet
                  parameters:
                    - { name: petId, in: path, required: true, schema: { type: string } }
                  responses:
                    '{{statusCode}}':
                      description: The pet
                      content:
                        '{{mediaType}}':
                          schema: { $ref: '#/components/schemas/Pet' }
            components:
              schemas:
                Pet:
                  type: object
                  properties:
                    name: { type: string }
            """);
}