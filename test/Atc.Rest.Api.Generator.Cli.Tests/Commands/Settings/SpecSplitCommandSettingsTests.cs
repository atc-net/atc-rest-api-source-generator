namespace Atc.Rest.Api.Generator.Cli.Tests.Commands.Settings;

public sealed class SpecSplitCommandSettingsTests : IDisposable
{
    private readonly SettingsFixture fixture = new();

    public void Dispose()
        => fixture.Dispose();

    [Theory]
    [InlineData("", "out", "ByTag", 2, "--specification is not set.")]
    [InlineData("missing.yaml", "out", "ByTag", 2, "--specification file not found: ")]
    [InlineData("api.yaml", "out", "ByVerb", 2, "--strategy 'ByVerb' is not valid. Valid values: ByTag, ByPathSegment, ByDomain.")]
    [InlineData("api.yaml", "", "ByTag", 2, "--output is not set; it is required unless --dry-run (or --preview) is given.")]
    [InlineData("api.yaml", "out", "ByTag", 0, "--min-operations must be at least 1.")]
    public void Validate_RejectsInvalidCombination_NamingTheOption(
        string spec,
        string output,
        string strategy,
        int minOperations,
        string expectedStart)
    {
        var settings = new SpecSplitCommandSettings
        {
            SpecificationPath = spec.Length == 0 ? string.Empty : Path.Combine(fixture.Root, spec),
            OutputPath = output.Length == 0 ? null : Path.Combine(fixture.Root, output),
            Strategy = strategy,
            MinOperations = minOperations,
        };

        var result = settings.Validate();

        Assert.False(result.Successful);
        Assert.StartsWith(expectedStart, result.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ByTag", SplitStrategy.ByTag)]
    [InlineData("bypathsegment", SplitStrategy.ByPathSegment)]
    [InlineData("BYDOMAIN", SplitStrategy.ByDomain)]
    public void GetSplitStrategyEnum_KnownName_ParsesCaseInsensitively(
        string strategy,
        SplitStrategy expected)
    {
        var settings = new SpecSplitCommandSettings { Strategy = strategy };

        Assert.Equal(expected, settings.GetSplitStrategyEnum());
    }

    [Fact]
    public void GetSplitStrategyEnum_UnknownName_FallsBackToByTag()
    {
        var settings = new SpecSplitCommandSettings { Strategy = "Whatever" };

        Assert.Equal(SplitStrategy.ByTag, settings.GetSplitStrategyEnum());
    }
}