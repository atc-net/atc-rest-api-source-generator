namespace Atc.Rest.Api.Generator.Cli.Tests;

/// <summary>
/// The CLI's wiring of the start-up banner, the update check and the NuGet lookups; the check and the lookups themselves
/// are tested in Atc. The banner and the check are written only to a terminal, and never for the version.
/// </summary>
public class ProgramTests
{
    [Theory]
    [InlineData]
    [InlineData("-h")]
    [InlineData("spec", "validate", "-s", "api.yaml")]
    [InlineData("spec", "merge", "-s", "api.yaml", "-o", "merged.json", "--format", "json")]
    [InlineData("migrate", "validate", "-s", "api.yaml", "--output-report", "report.json")]
    [InlineData("generate", "server", "-s", "api.yaml", "-o", "src", "-n", "MyApp.Api", "--report")]
    public void ShouldWriteStartupHeader_Terminal_IsTrue(params string[] args)
        => Assert.True(Program.ShouldWriteStartupHeader(args, isOutputRedirected: false));

    [Theory]
    [InlineData]
    [InlineData("-h")]
    [InlineData("spec", "validate", "-s", "api.yaml")]
    [InlineData("generate", "client", "-s", "api.yaml", "-o", "src", "-n", "MyApp.Client")]
    public void ShouldWriteStartupHeader_RedirectedOutput_IsFalse(
        params string[] args)
        => Assert.False(Program.ShouldWriteStartupHeader(args, isOutputRedirected: true));

    [Theory]
    [InlineData("-v")]
    [InlineData("--version")]
    public void ShouldWriteStartupHeader_Version_IsFalse(params string[] args)
        => Assert.False(Program.ShouldWriteStartupHeader(args, isOutputRedirected: false));

    [Fact]
    public void GetDisplayVersion_IsTheInformationalVersionWithoutMetadata()
    {
        var informationalVersion = typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
            .InformationalVersion;

        var version = Program.GetDisplayVersion();

        Assert.Equal(informationalVersion.Split('+')[0], version);
        Assert.DoesNotContain("+", version, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateUpdateCheckOptions_UsesTheToolPackageItsOptOutVariableAndATwoSecondBudget()
    {
        using var httpClient = new HttpClient();
        var client = new NugetFeedClient(httpClient);

        var options = Program.CreateUpdateCheckOptions(client);

        Assert.Equal("atc-rest-api-gen", options.PackageId);
        Assert.Equal("ATC_REST_API_GEN_NO_UPDATE_CHECK", options.OptOutEnvironmentVariable);
        Assert.Equal(TimeSpan.FromSeconds(2), options.Budget);
        Assert.Equal(CliHelper.GetCurrentVersion(), options.CurrentVersion);
        Assert.Same(client, options.NugetFeedClient);
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData("1", null, true)]
    [InlineData("true", null, true)]
    [InlineData("0", null, false)]
    [InlineData(null, "true", true)]
    [InlineData(null, "false", false)]
    public void UpdateCheck_IsTurnedOffByTheToolsVariableOrCi(
        string? noUpdateCheck,
        string? ci,
        bool expected)
    {
        var environment = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [Program.NoUpdateCheckVariable] = noUpdateCheck,
            ["CI"] = ci,
        };

        Assert.Equal(
            expected,
            CliUpdateCheckHelper.IsUpdateCheckDisabled(name => environment.GetValueOrDefault(name), Program.NoUpdateCheckVariable));
    }

    [Fact]
    public void ConfigureServices_RegistersTheNugetFeedClient()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        Program.ConfigureServices(services);

        using var provider = Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(services);
        var client = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<INugetFeedClient>(provider);

        Assert.IsType<NugetFeedClient>(client);
    }
}