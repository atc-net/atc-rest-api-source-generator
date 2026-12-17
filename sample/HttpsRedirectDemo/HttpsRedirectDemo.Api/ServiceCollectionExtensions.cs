namespace HttpsRedirectDemo.Api;

/// <summary>
/// Extension methods for configuring the demo authentication.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// The path of the demo sign-in page an unauthenticated request is redirected to under
    /// <c>RedirectToLoginPage</c>.
    /// </summary>
    public const string LoginPath = "/login";

    /// <summary>
    /// Adds JWT Bearer authentication configured for demo purposes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// WARNING: This configuration accepts ANY bearer token and should NEVER be used in production!
    /// </para>
    /// <para>
    /// A request with a bearer token is signed in as a demo user. A request without one is not, and the
    /// endpoints - all of them require a signed-in caller - answer it as <c>DemoAuthentication:UnauthenticatedAction</c>
    /// says: <c>Return401</c> (the default) with a 401, or <c>RedirectToLoginPage</c> with a 302 to a sign-in page
    /// that answers 200 with HTML - what a platform sign-in in front of an API does. That difference is what this sample
    /// makes visible: a token that does not survive a redirect turns into a 401, or into a sign-in page.
    /// </para>
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration with the <c>DemoAuthentication</c> section.</param>
    /// <returns>The service collection for method chaining.</returns>
    public static IServiceCollection AddAuthenticationForHttpsRedirectDemo(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redirectToLoginPage = string.Equals(
            configuration["DemoAuthentication:UnauthenticatedAction"],
            "RedirectToLoginPage",
            StringComparison.OrdinalIgnoreCase);

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options => ConfigureDemoJwtBearer(options, redirectToLoginPage));

        return services;
    }

    private static void ConfigureDemoJwtBearer(
        JwtBearerOptions options,
        bool redirectToLoginPage)
    {
        // Disable metadata retrieval (no real authority)
        options.RequireHttpsMetadata = false;
        options.Authority = null;
        options.MetadataAddress = string.Empty;

        // Accept any bearer token for demo purposes: the token is never validated
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
                if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    return Task.CompletedTask;
                }

                var claims = new[]
                {
                    new Claim(ClaimTypes.Name, "demo-user"),
                    new Claim(ClaimTypes.NameIdentifier, "demo-user-id"),
                };

                context.Principal = new ClaimsPrincipal(new ClaimsIdentity(claims, context.Scheme.Name));
                context.Success();
                return Task.CompletedTask;
            },

            // RedirectToLoginPage: a 302 to the sign-in page instead of the 401 - what a platform sign-in in front of
            // an API does with a request that is not signed in
            OnChallenge = context =>
            {
                if (!redirectToLoginPage)
                {
                    return Task.CompletedTask;
                }

                context.HandleResponse();

                var request = context.Request;
                context.Response.Redirect($"{LoginPath}?returnUrl={Uri.EscapeDataString($"{request.Path}{request.QueryString}")}");

                return Task.CompletedTask;
            },
        };
    }
}