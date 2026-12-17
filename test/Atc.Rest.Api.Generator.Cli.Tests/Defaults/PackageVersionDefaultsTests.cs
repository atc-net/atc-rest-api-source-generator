namespace Atc.Rest.Api.Generator.Cli.Tests.Defaults;

/// <summary>
/// The version the CLI writes into a project: the latest on the feed, but never one older than the generated code
/// needs - a feed that does not have the minimum yet (a mirror that lags, a release on its way) would scaffold a
/// project whose first build stops with the package's DEP rule.
/// </summary>
public sealed class PackageVersionDefaultsTests
{
    public static TheoryData<string?, string, string> Versions()
        => new()
        {
            { null, "2.8.1", "2.8.1" },
            { "2.6.0", "2.8.1", "2.8.1" },
            { "2.7.0", "2.8.1", "2.8.1" },
            { "2.8.0", "2.8.1", "2.8.1" },
            { "2.8.1", "2.8.1", "2.8.1" },
            { "2.8.2", "2.8.1", "2.8.2" },
            { "3.0.0", "2.8.1", "3.0.0" },
        };

    [Theory]
    [MemberData(nameof(Versions))]
    public void AtLeast_TheLatestBelowTheMinimum_IsTheMinimum(
        string? latest,
        string minimum,
        string expected)
    {
        var actual = PackageVersionDefaults.AtLeast(
            latest is null ? null : Version.Parse(latest),
            Version.Parse(minimum));

        Assert.Equal(Version.Parse(expected), actual);
    }

    [Fact]
    public void RestClientMinFallback_IsTheVersionTheGeneratedClientNeeds()
        => Assert.Equal(new Version(2, 8, 1), PackageVersionDefaults.RestClientMinFallback);
}