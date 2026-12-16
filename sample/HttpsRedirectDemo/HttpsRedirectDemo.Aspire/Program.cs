var builder = DistributedApplication.CreateBuilder(args);

// The API: http on 5070 and https on 7070 (its launch profile). It redirects every http request to https.
var api = builder
    .AddDotnetProject("api", "../HttpsRedirectDemo.Api/HttpsRedirectDemo.Api.csproj");

// The client given the http address: each call is answered with a redirect to https, which the client follows
builder
    .AddDotnetProject("client-http", "../HttpsRedirectDemo.ClientApp/HttpsRedirectDemo.ClientApp.csproj")
    .WithReference(api.GetEndpoint("http"))
    .WaitFor(api);

// The client given the https address: no redirect - the run to compare with
builder
    .AddDotnetProject("client-https", "../HttpsRedirectDemo.ClientApp/HttpsRedirectDemo.ClientApp.csproj")
    .WithReference(api.GetEndpoint("https"))
    .WithArgs("--https")
    .WaitFor(api);

await builder
    .Build()
    .RunAsync()
    .ConfigureAwait(false);