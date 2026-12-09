namespace Atc.Rest.Api.Generator.Cli;

/// <summary>
/// Entry point of the atc-rest-api-gen tool.
/// </summary>
[ExcludeFromCodeCoverage]
public static class Program
{
    /// <summary>
    /// The NuGet package id of the tool, which the update check looks up.
    /// </summary>
    public const string PackageId = "atc-rest-api-gen";

    /// <summary>
    /// The environment variable that turns the start-up update check off (<c>1</c> or <c>true</c>).
    /// </summary>
    public const string NoUpdateCheckVariable = "ATC_REST_API_GEN_NO_UPDATE_CHECK";

    /// <summary>
    /// The time the update check may take before the command runs. The check is best effort:
    /// when the budget runs out, the command starts and nothing is printed.
    /// </summary>
    private static readonly TimeSpan UpdateCheckBudget = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Writes the ATC banner and checks NuGet for a newer tool version when the output goes to a terminal
    /// (see <see cref="ShouldWriteStartupHeader"/>), then runs the Spectre.Console command app with the given arguments.
    /// </summary>
    /// <param name="args">The command-line arguments; no arguments shows the help.</param>
    /// <returns>The exit code of the executed command.</returns>
    public static async Task<int> Main(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var startupArgs = args;
        args = ProgramCsHelper.SetHelpArgumentIfNeeded(args);

        // Redirected output (a pipe, a CI log) is not wrapped at a window's 80 columns
        ConsoleOutputWidthHelper.ApplyRedirectedOutputWidth();

        var consoleLoggerConfiguration = new ConsoleLoggerConfiguration();
        ProgramCsHelper.SetMinimumLogLevelIfNeeded(args, consoleLoggerConfiguration);

        var serviceCollection = ServiceCollectionFactory.Create(consoleLoggerConfiguration);
        ConfigureServices(serviceCollection);

        if (ShouldWriteStartupHeader(startupArgs, System.Console.IsOutputRedirected))
        {
            await WriteStartupHeaderAsync(startupArgs, serviceCollection);
        }

        var app = CommandAppFactory.Create(serviceCollection);
        app.ConfigureCommands();

        return await app.RunAsync(args);
    }

    /// <summary>
    /// Tells whether the banner and the update check are written before the command runs. They are written
    /// only to a terminal: not when the output is redirected (a pipe, a CI log, a coding agent), so that output
    /// holds only what the command writes, and not for <c>-v</c> or <c>--version</c>. No option of the tool writes
    /// machine-readable output to the standard output: reports and specifications are written to files.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="isOutputRedirected">Whether the standard output is redirected.</param>
    /// <returns><see langword="true"/> when the banner and the update check are written; otherwise <see langword="false"/>.</returns>
    public static bool ShouldWriteStartupHeader(
        string[] args,
        bool isOutputRedirected)
    {
        ArgumentNullException.ThrowIfNull(args);

        return !isOutputRedirected &&
               !args.Any(arg =>
                   arg.Equals(CommandConstants.ArgumentShortVersion, StringComparison.Ordinal) ||
                   arg.Equals(CommandConstants.ArgumentLongVersion, StringComparison.Ordinal));
    }

    /// <summary>
    /// The version the banner and <c>--version</c> show: the informational version without its <c>+</c> metadata,
    /// e.g. <c>3.4.1</c>, or <c>dev</c> when the assembly has none.
    /// </summary>
    /// <returns>The version to show.</returns>
    public static string GetDisplayVersion()
        => typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion.Split('+')[0] ?? "dev";

    /// <summary>
    /// The options of the start-up update check: the tool's package, its own opt-out variable, the time budget
    /// and the version of the running CLI.
    /// </summary>
    /// <param name="nugetFeedClient">The client the latest version is looked up with.</param>
    /// <returns>The options.</returns>
    public static CliUpdateCheckOptions CreateUpdateCheckOptions(
        INugetFeedClient nugetFeedClient)
        => new(PackageId)
        {
            CurrentVersion = CliHelper.GetCurrentVersion(),
            OptOutEnvironmentVariable = NoUpdateCheckVariable,
            Budget = UpdateCheckBudget,
            NugetFeedClient = nugetFeedClient,
        };

    /// <summary>
    /// Registers the services the commands are resolved with.
    /// </summary>
    /// <param name="services">The service collection.</param>
    public static void ConfigureServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services
            .AddHttpClient(nameof(NugetFeedClient), client =>
            {
                client.Timeout = TimeSpan.FromSeconds(10);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(PackageId);
            })
            .AddTypedClient<INugetFeedClient>(httpClient => new NugetFeedClient(httpClient))
            .RemoveAllLoggers();
    }

    private static async Task WriteStartupHeaderAsync(
        string[] args,
        IServiceCollection services)
    {
        System.Console.OutputEncoding = Encoding.UTF8;

        StartupBanner.Print(GetDisplayVersion());

        // Best effort: nuget.org is asked within the budget, and nothing is written when it does not answer,
        // for help, a development build, in CI (CI=true) or when ATC_REST_API_GEN_NO_UPDATE_CHECK is set
        if (!CliUpdateCheckHelper.ShouldCheckForUpdates(args) ||
            CliUpdateCheckHelper.IsUpdateCheckDisabled(Environment.GetEnvironmentVariable, NoUpdateCheckVariable))
        {
            return;
        }

        await using var startupProvider = services.BuildServiceProvider();
        await CliUpdateCheckHelper.CheckForUpdatesAsync(
            args,
            CreateUpdateCheckOptions(startupProvider.GetRequiredService<INugetFeedClient>()));
    }
}