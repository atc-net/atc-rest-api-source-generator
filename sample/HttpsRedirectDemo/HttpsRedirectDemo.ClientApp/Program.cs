#pragma warning disable CA1031, CA1303

// Calls the HttpsRedirectDemo API on its http address by default, the way a client that is given an http address
// does. The API redirects http to https; the run shows what each call gets back.
//
//   dotnet run                -> the http address (redirected to https by the API)
//   dotnet run -- --https     -> the https address (no redirect)
var useHttps = args.Contains("--https", StringComparer.OrdinalIgnoreCase);

// The addresses from Aspire (services__api__http__0 / services__api__https__0), else the API's launch profile
var httpAddress = Environment.GetEnvironmentVariable("services__api__http__0") ?? "http://localhost:5070";
var httpsAddress = Environment.GetEnvironmentVariable("services__api__https__0") ?? "https://localhost:7070";

var options = new DeviceApiClientOptions
{
    BaseAddress = new Uri(useHttps ? httpsAddress : httpAddress),
    Timeout = TimeSpan.FromSeconds(30),
};

Console.WriteLine("HttpsRedirectDemo client (EndpointPerOperation)");
Console.WriteLine("===============================================");
Console.WriteLine($"Base address: {options.BaseAddress}{(useHttps ? string.Empty : " - the API redirects http to https")}");
Console.WriteLine();

// The client wiring: the named HttpClient from Atc.Rest.Client, with the bearer token added by a DelegatingHandler,
// and the generated endpoints
var services = new ServiceCollection();
services.AddTransient<BearerTokenHandler>();
services.AddAtcRestClient(
    options.ApiClientName,
    options,
    clientBuilder => clientBuilder.AddHttpMessageHandler<BearerTokenHandler>());
services.AddHttpsRedirectDemoEndpoints();

await using var serviceProvider = services.BuildServiceProvider();

var failures = 0;

// 1. A streamed GET
Console.WriteLine("1. GET /api/v1/devices (streamed)");
try
{
    var getDevicesEndpoint = serviceProvider.GetRequiredService<IGetDevicesEndpoint>();
    using var result = await getDevicesEndpoint
        .ExecuteAsync(options.ApiClientName, CancellationToken.None)
        .ConfigureAwait(false);

    if (result is { IsOk: true, Content: not null })
    {
        await foreach (var device in result.Content.ConfigureAwait(false))
        {
            Console.WriteLine($"   - {device?.Name} ({device?.Id})");
        }
    }
    else
    {
        failures++;
        Console.WriteLine($"   FAILED: {(int)result.StatusCode} {result.StatusCode} (IsSuccess: {result.IsSuccess})");
        WriteProblem(result.Problem);
    }
}
catch (Exception ex)
{
    failures++;
    Console.WriteLine($"   FAILED: {ex.GetType().Name}: {ex.Message}");
}

Console.WriteLine();

// 2. A GET with a path parameter
var deviceId = Guid.Parse("8f2a6a1e-3c1b-4c7a-9a52-0a1f3e4b5c01");
Console.WriteLine($"2. GET /api/v1/devices/{deviceId}");
try
{
    var getDeviceByIdEndpoint = serviceProvider.GetRequiredService<IGetDeviceByIdEndpoint>();
    var result = await getDeviceByIdEndpoint
        .ExecuteAsync(new GetDeviceByIdParameters(deviceId), options.ApiClientName, CancellationToken.None)
        .ConfigureAwait(false);

    if (result.IsOk)
    {
        Console.WriteLine($"   - {result.OkContent.Name} ({result.OkContent.Id})");
    }
    else
    {
        failures++;
        Console.WriteLine($"   FAILED: {(int)result.StatusCode} {result.StatusCode} (IsSuccess: {result.IsSuccess})");
        WriteProblem(result.Problem);
    }
}
catch (Exception ex)
{
    failures++;
    Console.WriteLine($"   FAILED: {ex.GetType().Name}: {ex.Message}");
}

Console.WriteLine();

// 3. A POST with a JSON body
Console.WriteLine("3. POST /api/v1/devices");
try
{
    var createDeviceEndpoint = serviceProvider.GetRequiredService<ICreateDeviceEndpoint>();
    var result = await createDeviceEndpoint
        .ExecuteAsync(new CreateDeviceParameters(new CreateDeviceRequest($"Meter {DateTimeOffset.UtcNow:HHmmss}")), options.ApiClientName, CancellationToken.None)
        .ConfigureAwait(false);

    if (result.IsCreated)
    {
        Console.WriteLine($"   - created {result.CreatedContent.Name} ({result.CreatedContent.Id})");
    }
    else
    {
        failures++;
        Console.WriteLine($"   FAILED: {(int)result.StatusCode} {result.StatusCode} (IsSuccess: {result.IsSuccess})");
        WriteProblem(result.Problem);
    }
}
catch (Exception ex)
{
    failures++;
    Console.WriteLine($"   FAILED: {ex.GetType().Name}: {ex.Message}");
}

Console.WriteLine();
Console.WriteLine(failures == 0
    ? "All calls succeeded."
    : $"{failures} of 3 calls failed.");

return failures == 0 ? 0 : 1;

// Why a call failed: the problem's text, when it has one (a refusal's detail, or why an answer was not the operation's)
static void WriteProblem(ProblemDetails? problem)
{
    if (problem?.ToDisplayText() is { } text)
    {
        Console.WriteLine($"   {text}");
    }
}