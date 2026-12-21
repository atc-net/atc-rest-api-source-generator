namespace Atc.Rest.Api.Generator.Cli.Services;

/// <summary>
/// One file of a <see cref="TypeScriptEmitPlan"/>.
/// </summary>
/// <param name="RelativePath">The path in the output folder, with <c>/</c> between folders.</param>
/// <param name="Content">The content.</param>
/// <param name="IsScaffold">Whether the file is a scaffold file: written once, then the user's.</param>
/// <param name="IsVersionRecord">
/// Whether the file is the one that always names the tool version of the last run: rewritten when only its version line
/// differs, where every other generated file is left as it is.
/// </param>
public sealed record TypeScriptEmittedFile(
    string RelativePath,
    string Content,
    bool IsScaffold,
    bool IsVersionRecord = false);