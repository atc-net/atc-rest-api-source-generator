namespace Atc.Rest.Api.Generator.Extractors;

/// <summary>
/// Generates the host wiring of a server: <c>Use{Api}ApiMiddleware()</c> adds the middleware the specification calls
/// for, in the recommended order; <c>Map{Api}ApiEndpoints()</c> maps the endpoints and nothing else (ASP.NET's own
/// Use/Map split).
/// <para>
/// The endpoint method is not called <c>Map{Api}Endpoints()</c>: a path segment's own <c>Map{Segment}Endpoints()</c>
/// would clash with it (an API <c>Pets</c> with a <c>/pets</c> path). A segment can still be named like the API
/// (<c>/pets-api</c>), so <c>Map{Api}ApiEndpoints</c> is two overloads instead of one with an optional parameter: a
/// host that imports both namespaces then gets an ambiguous call, a compile error, instead of the segment's method.
/// </para>
/// </summary>
public static class WebApplicationExtensionsExtractor
{
    /// <summary>
    /// Generates the <c>Use{Api}ApiMiddleware()</c> and <c>Map{Api}ApiEndpoints()</c> extension methods.
    /// </summary>
    /// <param name="openApiDoc">The OpenAPI document for auto-detection.</param>
    /// <param name="projectName">The project name for namespace and method naming.</param>
    /// <param name="config">The server configuration.</param>
    /// <returns>Generated code content for the unified WebApplication extension class.</returns>
    public static string ExtractUnified(
        OpenApiDocument openApiDoc,
        string projectName,
        ServerConfig config,
        bool useGlobalErrorHandler = true)
    {
        if (openApiDoc is null)
        {
            throw new ArgumentNullException(nameof(openApiDoc));
        }

        return GenerateUnifiedFileContent(projectName, CasingHelper.GetApiName(projectName, config?.ApiName), ServerFeatures.Of(openApiDoc, config), useGlobalErrorHandler);
    }

    /// <summary>
    /// Generates the complete file content of the WebApplication extension class.
    /// </summary>
    private static string GenerateUnifiedFileContent(
        string projectName,
        string apiName,
        ServerFeatures features,
        bool useGlobalErrorHandler)
    {
        // Generate content first to analyze for required usings
        var contentBuilder = new StringBuilder();
        contentBuilder.AppendLine($"[GeneratedCode(\"{GeneratorInfo.Name}\", \"{GeneratorInfo.Version}\")]");
        contentBuilder.AppendLine("public static class UnifiedWebApplicationExtensions");
        contentBuilder.AppendLine("public static WebApplication UseApi(this WebApplication app, Action<ApiMiddlewareOptions>? configure = null)");
        contentBuilder.AppendLine("var options = new ApiMiddlewareOptions();");

        if (useGlobalErrorHandler)
        {
            contentBuilder.AppendLine("app.UseGlobalErrorHandler(options.ConfigureErrorHandling);");
        }

        contentBuilder.AppendLine("throw new InvalidOperationException(");
        contentBuilder.AppendLine("app.MapEndpoints();");
        var content = contentBuilder.ToString();

        // Build header with only required usings
        var builder = new StringBuilder();
        builder.Append(UsingStatementHelper.BuildHeader(content, NamespaceConstants.SystemCodeDomCompiler));
        builder.AppendLine($"using {projectName}.Generated;");
        builder.AppendLine($"using {projectName}.Generated.Endpoints;");

        builder.AppendLine();
        builder.AppendLine($"namespace {projectName}.Generated.Extensions;");
        builder.AppendLine();
        builder.AppendLine("/// <summary>");
        builder.AppendLine($"/// The host wiring of the {apiName} API: <see cref=\"Use{apiName}ApiMiddleware\"/> adds the middleware,");
        builder.AppendLine($"/// <see cref=\"Map{apiName}ApiEndpoints(WebApplication)\"/> maps the endpoints.");
        builder.AppendLine("/// </summary>");
        builder.AppendLine($"[GeneratedCode(\"{GeneratorInfo.Name}\", \"{GeneratorInfo.Version}\")]");
        builder.AppendLine("public static class UnifiedWebApplicationExtensions");
        builder.AppendLine("{");

        // The mark Use{Api}ApiMiddleware() leaves in the application's properties, for Map{Api}ApiEndpoints() to check
        builder.AppendLine(4, $"private const string UseApiMark = \"{projectName}.Generated.Use{apiName}Api\";");
        builder.AppendLine();

        GenerateUseApiMethod(builder, apiName, features, useGlobalErrorHandler);
        builder.AppendLine();
        GenerateMapApiMethod(builder, apiName);

        builder.AppendLine("}");

        return builder.ToString();
    }

    /// <summary>
    /// Generates the Use{Api}ApiMiddleware method: the middleware, in the recommended order, each behind its own switch.
    /// </summary>
    private static void GenerateUseApiMethod(
        StringBuilder builder,
        string apiName,
        ServerFeatures features,
        bool useGlobalErrorHandler)
    {
        builder.AppendLine(4, "/// <summary>");
        builder.AppendLine(4, $"/// Adds the middleware the generated endpoints of the {apiName} API rely on, in the order listed below. It maps no");
        builder.AppendLine(4, $"/// endpoint: call <see cref=\"Map{apiName}ApiEndpoints(WebApplication)\"/> after it.");
        builder.AppendLine(4, "/// </summary>");
        builder.AppendLine(4, "/// <param name=\"app\">The web application.</param>");
        builder.AppendLine(4, "/// <param name=\"configure\">");
        builder.AppendLine(4, "/// Turn off a middleware the host adds itself (each has a switch in <see cref=\"ApiMiddlewareOptions\"/>), or add");
        builder.AppendLine(4, "/// the host's own middleware with <c>AfterErrorHandling</c>.");
        builder.AppendLine(4, "/// </param>");
        builder.AppendLine(4, "/// <returns>The web application, for chaining.</returns>");

        // The middleware in the order this method adds it - a list, so a tooltip shows one per line
        var middleware = new List<string>
        {
            useGlobalErrorHandler
                ? "Global error handler - first, so what anything after it throws becomes a ProblemDetails"
                : "Exception handler (outside Development) - a ProblemDetails 500 for an unhandled exception",
            "Status code pages - a ProblemDetails body for an error response that has none",
            "The host's own middleware from <c>AfterErrorHandling</c> (CORS, HSTS, HTTPS redirection)",
        };
        var rateLimiter = features.HasRateLimiting
            ? (features.LimiterNeedsUser
                ? "Rate limiter - after authentication, as a policy partitions by user"
                : "Rate limiter - the specification declares rate limits")
            : null;
        var authentication = features.RequiresAuthentication
            ? "Authentication and authorization - the specification requires a signed-in caller"
            : null;
        middleware.AddRange((features.LimiterNeedsUser ? new[] { authentication, rateLimiter } : new[] { rateLimiter, authentication }).OfType<string>());

        if (features.HasOutputCaching)
        {
            middleware.Add("Output cache - after authentication, so an authenticated caller's answer is not cached");
        }

        builder.AppendLine(4, "/// <remarks>");
        XmlDocCommentHelper.AppendParagraph(builder, 4, "Adds, in this order:");
        XmlDocCommentHelper.AppendBulletList(builder, 4, middleware);
        builder.AppendLine(4, "/// <para>");
        builder.AppendLine(4, "/// Turn off what the host adds itself. A host that orders its whole pipeline itself does not call this method,");
        builder.AppendLine(4, $"/// adds the middleware above itself and calls <c>Map{apiName}ApiEndpoints(requireUse: false)</c>.");
        builder.AppendLine(4, "/// </para>");
        builder.AppendLine(4, "/// </remarks>");
        builder.AppendLine(4, $"public static WebApplication Use{apiName}ApiMiddleware(");
        builder.AppendLine(8, "this WebApplication app,");
        builder.AppendLine(8, "Action<ApiMiddlewareOptions>? configure = null)");
        builder.AppendLine(4, "{");
        builder.AppendLine(8, "var options = new ApiMiddlewareOptions();");
        builder.AppendLine(8, "configure?.Invoke(options);");

        if (useGlobalErrorHandler)
        {
            // Atc.Rest.MinimalApi's error handler, outermost: a middleware only catches what is thrown after it, so it
            // also turns an exception from authentication (an unreachable token authority) or the limiter into a problem
            builder.AppendLine();
            builder.AppendLine(8, "// Global error handling middleware, first: it converts what anything after it throws (authentication, the");
            builder.AppendLine(8, "// rate limiter, the endpoints) to a ProblemDetails");
            builder.AppendLine(8, "if (options.UseGlobalErrorHandler)");
            builder.AppendLine(8, "{");
            builder.AppendLine(12, "app.UseGlobalErrorHandler(options.ConfigureErrorHandling);");
            builder.AppendLine(8, "}");
        }
        else
        {
            // Without Atc.Rest.MinimalApi's error handler: the framework's, outermost, so it sees what anything below
            // throws. Development keeps its developer exception page.
            builder.AppendLine();
            builder.AppendLine(8, "// An unhandled exception as a ProblemDetails 500 (needs AddProblemDetails; not in Development, where the");
            builder.AppendLine(8, "// developer exception page shows it)");
            builder.AppendLine(8, "if (options.UseExceptionHandler &&");
            builder.AppendLine(8, "    !global::Microsoft.Extensions.Hosting.HostEnvironmentEnvExtensions.IsDevelopment(app.Environment) &&");
            builder.AppendLine(8, "    app.Services.GetService(typeof(global::Microsoft.AspNetCore.Http.IProblemDetailsService)) is not null)");
            builder.AppendLine(8, "{");
            builder.AppendLine(12, "app.UseExceptionHandler();");
            builder.AppendLine(8, "}");
        }

        // Status code pages first, so every empty error response below (rate limiter, auth, routing,
        // endpoints) gets a ProblemDetails body. Only with ProblemDetails registered: on its own,
        // UseStatusCodePages() writes text/plain.
        builder.AppendLine();
        builder.AppendLine(8, "// ProblemDetails body for error responses that have none (needs AddProblemDetails)");
        builder.AppendLine(8, "if (options.UseStatusCodePages &&");
        builder.AppendLine(8, "    app.Services.GetService(typeof(global::Microsoft.AspNetCore.Http.IProblemDetailsService)) is not null)");
        builder.AppendLine(8, "{");
        builder.AppendLine(12, "app.UseStatusCodePages();");
        builder.AppendLine(8, "}");

        // The host's own middleware: inside the error handling (what it throws or answers empty is a ProblemDetails),
        // ahead of the limiter, authentication and the output cache (CORS has to run before authentication)
        builder.AppendLine();
        builder.AppendLine(8, "// The host's own middleware (CORS, HSTS, HTTPS redirection): inside the error handling, ahead of the rest");
        builder.AppendLine(8, "options.AfterErrorHandling?.Invoke(app);");

        // The rate limiter runs before authentication, so a rejected request costs no token validation -
        // unless a policy partitions by user: then the limiter needs the authenticated user, and the
        // order is turned around.
        if (features.LimiterNeedsUser)
        {
            AppendAuthentication(builder, features);
            AppendRateLimiter(builder, features, "// Rate limiter middleware (after authentication: a policy partitions by user)");
        }
        else
        {
            AppendRateLimiter(builder, features, "// Rate limiter middleware (before auth to protect against DDoS)");
            AppendAuthentication(builder, features);
        }

        // The output cache after authentication: the default policy never caches an authenticated caller's answer, and
        // it can only tell once the user is known
        if (features.HasOutputCaching)
        {
            builder.AppendLine();
            builder.AppendLine(8, "// Output cache middleware (after authentication: an authenticated caller's answer is not cached). It");
            builder.AppendLine(8, "// stands aside when the host added UseOutputCache() before this method; a host that adds it after turns");
            builder.AppendLine(8, "// UseOutputCache off - a second output cache throws on every request.");
            builder.AppendLine(8, "if (options.UseOutputCache)");
            builder.AppendLine(8, "{");
            builder.AppendLine(12, "app.UseWhen(");
            builder.AppendLine(16, "context => context.Features.Get<global::Microsoft.AspNetCore.OutputCaching.IOutputCacheFeature>() is null,");
            builder.AppendLine(16, "branch => branch.UseOutputCache());");
            builder.AppendLine(8, "}");
        }

        builder.AppendLine();
        builder.AppendLine(8, "((global::Microsoft.AspNetCore.Builder.IApplicationBuilder)app).Properties[UseApiMark] = true;");
        builder.AppendLine();
        builder.AppendLine(8, "return app;");
        builder.AppendLine(4, "}");
    }

    /// <summary>
    /// Generates the Map{Api}ApiEndpoints methods: the endpoints, no middleware. They refuse to run without
    /// Use{Api}ApiMiddleware() first -
    /// unless the host orders its own pipeline - so a host never runs its endpoints without their error handling.
    /// </summary>
    private static void GenerateMapApiMethod(
        StringBuilder builder,
        string apiName)
    {
        builder.AppendLine(4, "/// <summary>");
        builder.AppendLine(4, $"/// Maps every endpoint of the {apiName} API. It adds no middleware: call <see cref=\"Use{apiName}ApiMiddleware\"/> before");
        builder.AppendLine(4, "/// it.");
        builder.AppendLine(4, "/// </summary>");
        builder.AppendLine(4, "/// <param name=\"app\">The web application.</param>");
        builder.AppendLine(4, "/// <param name=\"requireUse\">");
        builder.AppendLine(4, $"/// <see langword=\"true\"/>: throw at startup when <see cref=\"Use{apiName}ApiMiddleware\"/> was not called first.");
        builder.AppendLine(4, "/// <see langword=\"false\"/>: the host adds that middleware itself.");
        builder.AppendLine(4, "/// </param>");
        builder.AppendLine(4, "/// <returns>The web application, for chaining.</returns>");
        builder.AppendLine(4, "/// <exception cref=\"InvalidOperationException\">");
        builder.AppendLine(4, $"/// <see cref=\"Use{apiName}ApiMiddleware\"/> was not called first, and <paramref name=\"requireUse\"/> is <see langword=\"true\"/>.");
        builder.AppendLine(4, "/// </exception>");
        builder.AppendLine(4, $"public static WebApplication Map{apiName}ApiEndpoints(");
        builder.AppendLine(8, "this WebApplication app,");
        builder.AppendLine(8, "bool requireUse)");
        builder.AppendLine(4, "{");
        builder.AppendLine(8, "// The endpoints rely on the middleware Use…ApiMiddleware() adds: without it they would run without their error handling");
        builder.AppendLine(8, "if (requireUse && !((global::Microsoft.AspNetCore.Builder.IApplicationBuilder)app).Properties.ContainsKey(UseApiMark))");
        builder.AppendLine(8, "{");
        builder.AppendLine(12, "throw new InvalidOperationException(");
        builder.AppendLine(16, $"\"Call app.Use{apiName}ApiMiddleware() before app.Map{apiName}ApiEndpoints(): it adds the error handling, the status code pages \" +");
        builder.AppendLine(16, "\"and the rest of the middleware the endpoints rely on. \" +");
        builder.AppendLine(16, $"\"A host that adds that middleware itself calls app.Map{apiName}ApiEndpoints(requireUse: false).\");");
        builder.AppendLine(8, "}");
        builder.AppendLine();
        builder.AppendLine(8, "app.MapEndpoints();");
        builder.AppendLine();
        builder.AppendLine(8, "return app;");
        builder.AppendLine(4, "}");

        builder.AppendLine();
        builder.AppendLine(4, "/// <summary>");
        builder.AppendLine(4, $"/// Maps every endpoint of the {apiName} API. It adds no middleware: call <see cref=\"Use{apiName}ApiMiddleware\"/> before");
        builder.AppendLine(4, "/// it, or this method throws at startup.");
        builder.AppendLine(4, "/// </summary>");
        builder.AppendLine(4, "/// <param name=\"app\">The web application.</param>");
        builder.AppendLine(4, "/// <returns>The web application, for chaining.</returns>");
        builder.AppendLine(4, "/// <exception cref=\"InvalidOperationException\">");
        builder.AppendLine(4, $"/// <see cref=\"Use{apiName}ApiMiddleware\"/> was not called first.");
        builder.AppendLine(4, "/// </exception>");
        builder.AppendLine(4, $"public static WebApplication Map{apiName}ApiEndpoints(");
        builder.AppendLine(8, "this WebApplication app)");
        builder.AppendLine(8, $"=> Map{apiName}ApiEndpoints(app, requireUse: true);");
    }

    private static void AppendRateLimiter(
        StringBuilder builder,
        ServerFeatures features,
        string comment)
    {
        if (!features.HasRateLimiting)
        {
            return;
        }

        builder.AppendLine();
        builder.AppendLine(8, comment);
        builder.AppendLine(8, "if (options.UseRateLimiter)");
        builder.AppendLine(8, "{");
        builder.AppendLine(12, "app.UseRateLimiter();");
        builder.AppendLine(8, "}");
    }

    private static void AppendAuthentication(
        StringBuilder builder,
        ServerFeatures features)
    {
        if (!features.RequiresAuthentication)
        {
            return;
        }

        builder.AppendLine();
        builder.AppendLine(8, "// Authentication and authorization middleware");
        builder.AppendLine(8, "if (options.UseAuthentication)");
        builder.AppendLine(8, "{");
        builder.AppendLine(12, "app.UseAuthentication();");
        builder.AppendLine(12, "if (options.UseAuthorization)");
        builder.AppendLine(12, "{");
        builder.AppendLine(16, "app.UseAuthorization();");
        builder.AppendLine(12, "}");
        builder.AppendLine(8, "}");
        builder.AppendLine(8, "else if (options.UseAuthorization)");
        builder.AppendLine(8, "{");
        builder.AppendLine(12, "app.UseAuthorization();");
        builder.AppendLine(8, "}");
    }
}