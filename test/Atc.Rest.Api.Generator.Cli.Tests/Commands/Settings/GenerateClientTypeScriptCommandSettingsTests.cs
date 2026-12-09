namespace Atc.Rest.Api.Generator.Cli.Tests.Commands.Settings;

public sealed class GenerateClientTypeScriptCommandSettingsTests : IDisposable
{
    private readonly SettingsFixture fixture = new();

    public void Dispose()
        => fixture.Dispose();

    [Theory]
    [InlineData("", "out", "--specification is not set.")]
    [InlineData("missing.yaml", "out", "--specification file not found: ")]
    [InlineData("notes.txt", "out", "--specification must be a YAML (.yaml, .yml) or JSON (.json) file.")]
    [InlineData("api.yaml", "", "--output is not set.")]
    public void Validate_RejectsMissingOrWrongPaths(
        string spec,
        string output,
        string expectedMessage)
    {
        var settings = new GenerateClientTypeScriptCommandSettings
        {
            SpecificationPath = spec.Length == 0 ? string.Empty : Path.Combine(fixture.Root, spec),
            OutputPath = output.Length == 0 ? string.Empty : Path.Combine(fixture.Root, output),
        };

        var result = settings.Validate();

        Assert.False(result.Successful);
        Assert.Contains(expectedMessage, result.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Flags", null, null, null, null, "--enum-style 'Flags' is not valid. Valid values: ")]
    [InlineData(null, "Redux", null, null, null, "--hooks 'Redux' is not valid. Valid values: ")]
    [InlineData(null, null, "Lazy", null, null, "--hooks-mode 'Lazy' is not valid. Valid values: ")]
    [InlineData(null, null, null, "Ky", null, "--client-type 'Ky' is not valid. Valid values: ")]
    [InlineData(null, null, null, null, "SnakeCase", "--naming-strategy 'SnakeCase' is not valid. Valid values: ")]

    // A number is no value of the option, though Enum.TryParse takes it
    [InlineData("1", null, null, null, null, "--enum-style '1' is not valid. Valid values: ")]
    [InlineData(null, "7", null, null, null, "--hooks '7' is not valid. Valid values: ")]
    [InlineData(null, "ReactQuery", "2", null, null, "--hooks-mode '2' is not valid. Valid values: ")]
    [InlineData(null, null, null, "-1", null, "--client-type '-1' is not valid. Valid values: ")]
    [InlineData(null, null, null, null, "0", "--naming-strategy '0' is not valid. Valid values: ")]

    // One value per option: a comma list names no member
    [InlineData("Union,Enum", null, null, null, null, "--enum-style 'Union,Enum' is not valid. Valid values: ")]
    [InlineData(null, null, null, "Fetch, Axios", null, "--client-type 'Fetch, Axios' is not valid. Valid values: ")]

    // The hooks mode chooses between React Query's hooks: with SWR, no hooks or no --hooks it would be ignored
    [InlineData(null, "Swr", "Suspense", null, null, "--hooks-mode applies to --hooks ReactQuery only")]
    [InlineData(null, "None", "Both", null, null, "--hooks-mode applies to --hooks ReactQuery only")]
    [InlineData(null, null, "Standard", null, null, "--hooks-mode applies to --hooks ReactQuery only")]
    public void Validate_RejectsInvalidCombination(
        string? enumStyle,
        string? hooksStyle,
        string? hooksMode,
        string? clientType,
        string? namingStrategy,
        string expectedMessage)
    {
        var settings = new GenerateClientTypeScriptCommandSettings
        {
            SpecificationPath = fixture.SpecPath,
            OutputPath = Path.Combine(fixture.Root, "out"),
            EnumStyle = enumStyle,
            HooksStyle = hooksStyle,
            HooksMode = hooksMode,
            ClientType = clientType,
            NamingStrategy = namingStrategy,
        };

        var result = settings.Validate();

        Assert.False(result.Successful);
        Assert.Contains(expectedMessage, result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_NamesEveryValueOfTheOption()
    {
        var settings = new GenerateClientTypeScriptCommandSettings
        {
            SpecificationPath = fixture.SpecPath,
            OutputPath = Path.Combine(fixture.Root, "out"),
            HooksStyle = "Redux",
        };

        var result = settings.Validate();

        Assert.Contains("Valid values: " + string.Join(", ", Enum.GetNames<TypeScriptHooksStyle>()) + ".", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_RejectsMissingOverlay()
    {
        var settings = new GenerateClientTypeScriptCommandSettings
        {
            SpecificationPath = fixture.SpecPath,
            OutputPath = Path.Combine(fixture.Root, "out"),
            Overlays = [fixture.MissingOverlayPath],
        };

        var result = settings.Validate();

        Assert.False(result.Successful);
        Assert.Contains("--overlay file not found: ", result.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Union", "ReactQuery", "Suspense", "Fetch", "CamelCase")]
    [InlineData("enum", "swr", null, "axios", "pascalcase")]
    [InlineData("union", "reactquery", "both", "fetch", "original")]
    [InlineData(" Union ", " ReactQuery ", " Both ", " Fetch ", " Original ")]
    [InlineData(null, null, null, null, null)]
    public void Validate_AcceptsKnownValues(
        string? enumStyle,
        string? hooksStyle,
        string? hooksMode,
        string? clientType,
        string? namingStrategy)
    {
        var settings = new GenerateClientTypeScriptCommandSettings
        {
            SpecificationPath = fixture.SpecPath,
            OutputPath = Path.Combine(fixture.Root, "out"),
            EnumStyle = enumStyle,
            HooksStyle = hooksStyle,
            HooksMode = hooksMode,
            ClientType = clientType,
            NamingStrategy = namingStrategy,
            Overlays = [fixture.OverlayPath],
        };

        var result = settings.Validate();

        Assert.True(result.Successful, result.Message);
        Assert.True(Path.IsPathRooted(settings.OutputPath));
    }
}