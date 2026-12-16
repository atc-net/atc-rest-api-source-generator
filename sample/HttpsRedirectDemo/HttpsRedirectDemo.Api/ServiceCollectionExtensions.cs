namespace HttpsRedirectDemo.Api;

/// <summary>
/// Extension methods for configuring the demo authentication.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds JWT Bearer authentication configured for demo purposes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// WARNING: This configuration accepts ANY bearer token and should NEVER be used in production!
    /// </para>
    /// <para>
    /// A request with a bearer token is signed in as a demo user. A request without one is not, and the
    /// endpoints - all of them require a signed-in caller - answer it with a 401. That difference is what
    /// this sample makes visible: a token that does not survive a redirect turns into a 401.
    /// </para>
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for method chaining.</returns>
    public static IServiceCollection AddAuthenticationForHttpsRedirectDemo(
        this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(ConfigureDemoJwtBearer);

        return services;
    }

    private static void ConfigureDemoJwtBearer(JwtBearerOptions options)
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
        };
    }
}