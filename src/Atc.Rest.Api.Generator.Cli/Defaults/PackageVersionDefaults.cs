namespace Atc.Rest.Api.Generator.Cli.Defaults;

/// <summary>
/// Default fallback versions for NuGet packages when API lookup fails.
/// </summary>
internal static class PackageVersionDefaults
{
    /// <summary>
    /// Package ID for the source generator.
    /// </summary>
    public const string SourceGeneratorPackageId = "Atc.Rest.Api.SourceGenerator";

    /// <summary>
    /// Package ID for the REST client.
    /// </summary>
    public const string RestClientPackageId = "Atc.Rest.Client";

    /// <summary>
    /// Package ID for the HTTP resilience package.
    /// </summary>
    public const string ResiliencePackageId = "Microsoft.Extensions.Http.Resilience";

    /// <summary>
    /// Package ID for the SignalR client the typed hub clients of x-signalr-hubs build on.
    /// </summary>
    public const string SignalRClientPackageId = "Microsoft.AspNetCore.SignalR.Client";

    /// <summary>
    /// Microsoft.NET.Test.Sdk in a test project scaffolded without the coding rules (as their test props pin it).
    /// </summary>
    public const string TestSdkVersion = "18.13.0";

    /// <summary>
    /// xunit.v3 in a test project scaffolded without the coding rules (as their test props pin it).
    /// </summary>
    public const string XunitVersion = "4.0.4";

    /// <summary>
    /// xunit.runner.visualstudio in a test project scaffolded without the coding rules (as their test props pin it).
    /// </summary>
    public const string XunitRunnerVisualStudioVersion = "4.0.2";

    /// <summary>
    /// Aspire.Hosting.AppHost and Aspire.Hosting.Dotnet in a scaffolded Aspire AppHost.
    /// </summary>
    public const string AspireVersion = "17.0.1";

    /// <summary>
    /// Fallback version for Atc.Rest.Api.SourceGenerator when NuGet cannot be reached: the CLI's own version, since the
    /// CLI and the generator are released together.
    /// </summary>
    public static readonly Version SourceGeneratorFallback = OwnVersion();

    /// <summary>
    /// Fallback minimum version for Atc.Rest.Client.
    /// </summary>
    /// <remarks>
    /// The generated EndpointPerOperation client needs the trim- and Native AOT-ready library (WithUrlEncodedForm,
    /// WithBody with a media type, ConfigureAtcRestClientJsonOptions, URI-escaped query parameter keys,
    /// WithFormJsonField for an object field of a multipart form), its readers of streamed responses (2.4.0:
    /// StreamFraming, typed errors and headers on StreamingEndpointResponse&lt;T&gt;) and the default error response
    /// without a type (2.5.0); the typed client's Result style reads an event stream with its ServerSentEventReader
    /// (2.6.0); a streamed request body is sent by its request builder (WithStreamedBody), and an empty text body is
    /// read as the empty text (2.7.0); a page or a request sent on as another method (a followed redirect) is told from
    /// the answer, and a download that declares a page registers a success for its media type (2.8.0); the answer to a
    /// HEAD is judged by its media type, so a HEAD that landed on a sign-in page is no success (2.8.1).
    /// </remarks>
    public static readonly Version RestClientMinFallback = new(2, 8, 1);

    /// <summary>
    /// Fallback minimum version for Microsoft.Extensions.Http.Resilience.
    /// </summary>
    public static readonly Version ResilienceMinFallback = new(10, 7, 0);

    /// <summary>
    /// The minimum Atc.Rest.MinimalApi a generated server that builds on it needs (the generator's ATC_API_DEP013).
    /// </summary>
    /// <remarks>
    /// 3.1.0: the validation keys, RequestValidation for a form endpoint and the problem bodies the generated server is
    /// written for; 3.1.1: each item of a list body validated by the model's FluentValidation validator, and an XML
    /// request's messages naming a field by its XML name.
    /// </remarks>
    public static readonly Version MinimalApiMin = new(3, 1, 1);

    /// <summary>
    /// Fallback minimum version for Microsoft.AspNetCore.SignalR.Client.
    /// </summary>
    public static readonly Version SignalRClientMinFallback = new(10, 0, 13);

    /// <summary>
    /// The version to write into a project: the latest on the feed, but never one older than the generated code needs -
    /// a feed that does not have the minimum yet (a mirror that lags, a release on its way) would otherwise scaffold a
    /// project whose first build stops with the package's DEP rule.
    /// </summary>
    /// <param name="latest">The latest stable version on the feed, or <see langword="null"/> when it was not found.</param>
    /// <param name="minimum">The version the generated code needs.</param>
    /// <returns>The later of the two.</returns>
    public static Version AtLeast(
        Version? latest,
        Version minimum)
        => latest is null || latest < minimum
            ? minimum
            : latest;

    private static Version OwnVersion()
    {
        var version = typeof(PackageVersionDefaults).Assembly.GetName().Version ?? new Version(1, 0, 0);
        return new Version(version.Major, version.Minor, System.Math.Max(version.Build, 0));
    }
}