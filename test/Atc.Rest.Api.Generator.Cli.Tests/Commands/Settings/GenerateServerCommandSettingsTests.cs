namespace Atc.Rest.Api.Generator.Cli.Tests.Commands.Settings;

public class GenerateServerCommandSettingsTests
{
    [Fact]
    public void Validate_UnknownVersioningStrategy_ListsExactlyTheStrategiesThatExist()
    {
        var settings = new GenerateServerCommandSettings
        {
            SpecificationPath = CliTestHelper.GetScenarioYamlPath("Demo"),
            OutputPath = Path.Combine(Path.GetTempPath(), "atc-settings-" + Guid.NewGuid().ToString("N")),
            ProjectName = "Contoso",
            VersioningStrategy = "Combined",
        };

        var result = settings.Validate();

        Assert.False(result.Successful);
        Assert.Equal(
            $"--versioning-strategy 'Combined' is not valid. Valid values: {string.Join(", ", Enum.GetNames<VersioningStrategyType>())}.",
            result.Message);
    }

    [Theory]
    [InlineData("--sub-folder-strategy", "ByArea", "--sub-folder-strategy 'ByArea' is not valid. Valid values: ")]
    [InlineData("--default-api-version", "one", "--default-api-version 'one' is not valid. Expected format: major.minor")]
    [InlineData("--stub-implementation", "crash", "--stub-implementation 'crash' is not valid. Valid values: throw-not-implemented, error-501, default-value.")]
    [InlineData("--project-structure", "FourProjects", "--project-structure 'FourProjects' is not valid. Valid values: ")]
    [InlineData("--host-project", "Contoso Host", "--host-project cannot contain spaces.")]
    [InlineData("--contracts-project", "Contoso Contracts", "--contracts-project cannot contain spaces.")]
    [InlineData("--domain-project", "Contoso Domain", "--domain-project cannot contain spaces.")]
    [InlineData("--host-ui", "Redoc", "--host-ui 'Redoc' is not valid. Valid values: ")]
    [InlineData("--host-ui-mode", "Sometimes", "--host-ui-mode 'Sometimes' is not valid. Valid values: ")]
    public void Validate_InvalidOptionValue_NamesTheOptionAsTyped(
        string option,
        string value,
        string expectedStart)
    {
        var settings = CreateSettings(option, value);

        var result = settings.Validate();

        Assert.False(result.Successful);
        Assert.StartsWith(expectedStart, result.Message, StringComparison.Ordinal);
    }

    private static GenerateServerCommandSettings CreateSettings(
        string option,
        string value)
    {
        var settings = option switch
        {
            "--sub-folder-strategy" => new GenerateServerCommandSettings { ProjectName = "Contoso", SubFolderStrategy = value },
            "--default-api-version" => new GenerateServerCommandSettings { ProjectName = "Contoso", DefaultApiVersion = value },
            "--stub-implementation" => new GenerateServerCommandSettings { ProjectName = "Contoso", StubImplementation = value },
            "--project-structure" => new GenerateServerCommandSettings { ProjectName = "Contoso", ProjectStructure = value },
            "--host-project" => new GenerateServerCommandSettings { ProjectName = "Contoso", HostProjectName = value },
            "--contracts-project" => new GenerateServerCommandSettings { ProjectName = "Contoso", ContractsProjectName = value },
            "--domain-project" => new GenerateServerCommandSettings { ProjectName = "Contoso", DomainProjectName = value },
            "--host-ui" => new GenerateServerCommandSettings { ProjectName = "Contoso", HostUi = value },
            "--host-ui-mode" => new GenerateServerCommandSettings { ProjectName = "Contoso", HostUiMode = value },
            _ => throw new ArgumentOutOfRangeException(nameof(option), option, message: null),
        };

        settings.SpecificationPath = CliTestHelper.GetScenarioYamlPath("Demo");
        settings.OutputPath = Path.Combine(Path.GetTempPath(), "atc-settings-" + Guid.NewGuid().ToString("N"));
        return settings;
    }
}