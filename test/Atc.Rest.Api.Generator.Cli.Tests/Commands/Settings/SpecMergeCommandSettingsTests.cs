namespace Atc.Rest.Api.Generator.Cli.Tests.Commands.Settings;

public sealed class SpecMergeCommandSettingsTests : IDisposable
{
    private readonly SettingsFixture fixture = new();

    public void Dispose()
        => fixture.Dispose();

    [Theory]
    [InlineData("", "out.yaml", "yaml", "ErrorOnDuplicate", "--specification or --files must be set.")]
    [InlineData("missing.yaml", "out.yaml", "yaml", "ErrorOnDuplicate", "--specification file not found: ")]
    [InlineData("api.yaml", "out.yaml", "xml", "ErrorOnDuplicate", "--format must be yaml or json.")]
    [InlineData("api.yaml", "out.yaml", "yaml", "Whatever", "--strategy 'Whatever' is not valid. Valid values: ErrorOnDuplicate, MergeIfIdentical, AppendUnique, FirstWins, LastWins.")]
    [InlineData("api.yaml", "", "yaml", "ErrorOnDuplicate", "--output is not set; it is required unless --dry-run (or --preview) is given.")]
    public void Validate_RejectsInvalidCombination_NamingTheOption(
        string spec,
        string output,
        string format,
        string strategy,
        string expectedStart)
    {
        var settings = new SpecMergeCommandSettings
        {
            SpecificationPath = spec.Length == 0 ? string.Empty : Path.Combine(fixture.Root, spec),
            OutputPath = output.Length == 0 ? null : Path.Combine(fixture.Root, output),
            OutputFormat = format,
            MergeStrategy = strategy,
        };

        var result = settings.Validate();

        Assert.False(result.Successful);
        Assert.StartsWith(expectedStart, result.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ErrorOnDuplicate", MergeStrategy.ErrorOnDuplicate)]
    [InlineData("mergeifidentical", MergeStrategy.MergeIfIdentical)]
    [InlineData("AppendUnique", MergeStrategy.AppendUnique)]
    [InlineData("FIRSTWINS", MergeStrategy.FirstWins)]
    [InlineData("LastWins", MergeStrategy.LastWins)]
    public void GetMergeStrategyEnum_KnownName_ParsesCaseInsensitively(
        string strategy,
        MergeStrategy expected)
    {
        var settings = new SpecMergeCommandSettings { MergeStrategy = strategy };

        Assert.Equal(expected, settings.GetMergeStrategyEnum());
    }

    [Fact]
    public void GetMergeStrategyEnum_UnknownName_FallsBackToErrorOnDuplicate()
    {
        var settings = new SpecMergeCommandSettings { MergeStrategy = "Whatever" };

        Assert.Equal(MergeStrategy.ErrorOnDuplicate, settings.GetMergeStrategyEnum());
    }
}