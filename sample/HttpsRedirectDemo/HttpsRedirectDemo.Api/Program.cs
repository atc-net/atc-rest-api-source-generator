// An API that redirects every http request to https, ahead of its authentication - the way a host that calls
// UseHttpsRedirection() does. A client given the http address is answered with a redirect, follows it to https,
// and the request it sends there is the one the endpoint sees.
var builder = WebApplication.CreateBuilder(args);

// Configure OpenAPI document generation
builder.Services.AddOpenApi();

// The generated API services: RFC 9457 ProblemDetails for every error and the security policies from the specification
builder.Services.AddHttpsRedirectDemoApiServices();

// ============================================
// AUTHENTICATION - JWT Bearer (Demo Mode)
// ============================================
// WARNING: This accepts ANY bearer token - for demo purposes only! A request without one is answered as the
// "DemoAuthentication:UnauthenticatedAction" setting says: Return401 (the default) with a 401, or RedirectToLoginPage
// with a 302 to a sign-in page that answers 200 with HTML. See ServiceCollectionExtensions.cs for the details.
builder.Services.AddAuthenticationForHttpsRedirectDemo(builder.Configuration);

// ============================================
// HTTPS REDIRECTION
// ============================================
// The redirect status code and the https port come from the "HttpsRedirection" section of appsettings.json. The
// default 307 keeps the method and the body; set 301 or 302 to see a POST turned into a GET, or 308 for a permanent
// redirect that keeps them.
builder.Services.Configure<HttpsRedirectionOptions>(builder.Configuration.GetSection("HttpsRedirection"));

// Register the demo dependencies
builder.Services.AddSingleton<DeviceInMemoryRepository>();
builder.Services.AddApiHandlersFromDomain();

var app = builder.Build();

// First in the pipeline: one log line per request - its scheme, whether it carries a bearer token, the status code
// it got, and where a redirect points
app.UseMiddleware<RequestTraceMiddleware>();

// The generated middleware: the exception handler (outside Development) and status code pages, then the host's own
// middleware - HSTS and the HTTPS redirection - and then authentication and authorization. So an http request is
// redirected before its bearer token is looked at.
app.UseHttpsRedirectDemoApiMiddleware(options =>
{
    options.AfterErrorHandling = pipeline =>
    {
        pipeline.UseHsts();
        pipeline.UseHttpsRedirection();
    };
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Redirect root to Scalar UI
app
    .MapGet("/", () => Results.Redirect("/scalar/v1"))
    .ExcludeFromDescription();

// The demo sign-in page an unauthenticated request is redirected to under RedirectToLoginPage: a 200 with HTML, as a
// real sign-in page answers
app
    .MapGet(ServiceCollectionExtensions.LoginPath, () => Results.Content(
        "<!DOCTYPE html><html><head><title>Sign in</title></head><body><h1>Sign in</h1><p>A demo sign-in page.</p></body></html>",
        "text/html"))
    .AllowAnonymous()
    .ExcludeFromDescription();

app.MapHttpsRedirectDemoApiEndpoints();

await app
    .RunAsync()
    .ConfigureAwait(false);