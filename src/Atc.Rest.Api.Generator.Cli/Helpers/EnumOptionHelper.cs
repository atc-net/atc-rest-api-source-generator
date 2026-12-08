namespace Atc.Rest.Api.Generator.Cli.Helpers;

/// <summary>
/// A command option whose value names a member of an enum. The value is read with Atc's
/// <c>TryParseEnumByName</c>: by its name, in any casing - not by a number, which
/// <see cref="Enum.TryParse{TEnum}(string?, bool, out TEnum)"/> also takes (<c>--hooks 7</c> is no hooks style).
/// </summary>
public static class EnumOptionHelper
{
    /// <summary>
    /// The names an option takes, for a message: <c>None, ReactQuery, Swr</c>.
    /// </summary>
    /// <typeparam name="TEnum">The option's enum.</typeparam>
    /// <returns>The names, comma-separated.</returns>
    public static string ValidValues<TEnum>()
        where TEnum : struct, Enum
        => string.Join(", ", Enum.GetNames<TEnum>());
}