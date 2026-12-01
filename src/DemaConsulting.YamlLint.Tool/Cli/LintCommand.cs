// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Linting;

namespace DemaConsulting.YamlLint.Tool.Cli;

/// <summary>
///     Runs the lint command: finds the configuration, calls the library to lint the files, reports the
///     problems, and sets the exit code.
/// </summary>
/// <remarks>
///     Glue only. Every decision about files, rules, and problems is made by the library; this unit decides
///     which configuration the user asked for, how failures are reported, and which exit code the outcome
///     maps to. Stateless; all output and the exit code go through the <see cref="Context"/>.
/// </remarks>
internal static class LintCommand
{
    /// <summary>
    ///     The exit code of a run that failed or found errors.
    /// </summary>
    private const int ErrorExitCode = 1;

    /// <summary>
    ///     The exit code of a run that found only warnings while <c>--strict</c> is set.
    /// </summary>
    private const int WarningsExitCode = 2;

    /// <summary>
    ///     Runs the lint command for the options of a context, without a way to cancel it.
    /// </summary>
    /// <param name="context">The context with the options, the output, and the exit code.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is <see langword="null"/>.</exception>
    public static void Run(Context context) => RunWithCancellation(context, CancellationToken.None);

    /// <summary>
    ///     Runs the lint command for the options of a context.
    /// </summary>
    /// <param name="context">The context with the options, the output, and the exit code.</param>
    /// <param name="cancellationToken">A token that cancels the run, for example on Ctrl+C.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is <see langword="null"/>.</exception>
    /// <remarks>
    ///     Problems go to stdout in the selected format. Configuration, usage, and file failures go to stderr,
    ///     also appear in the <c>failures</c> of the JSON report, and make the exit code 1. A cancellation is
    ///     reported as a failure instead of being thrown.
    /// </remarks>
    public static void RunWithCancellation(Context context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            RunAsync(context, cancellationToken).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            context.WriteError("The lint run was canceled.");
        }
    }

    /// <summary>
    ///     Resolves the configuration, then lists or lints the files.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the output is written.</returns>
    private static async Task RunAsync(Context context, CancellationToken cancellationToken)
    {
        var workingDirectory = Directory.GetCurrentDirectory();

        var configuration = await LoadConfigurationAsync(context, workingDirectory, cancellationToken)
            .ConfigureAwait(false);
        if (configuration.Settings is null)
        {
            ReportConfigurationFailure(context, configuration.Diagnostics);
            return;
        }

        if (context.ListFiles)
        {
            ListFiles(context, configuration.Settings, workingDirectory, configuration.Root, cancellationToken);
            return;
        }

        var result = await YamlLinter.LintFilesAsync(
            new LintFilesRequest
            {
                Settings = configuration.Settings,
                Paths = context.Paths,
                WorkingDirectory = workingDirectory,
                SettingsRoot = configuration.Root
            },
            cancellationToken).ConfigureAwait(false);

        ReportResult(context, result);
    }

    /// <summary>
    ///     Loads the configuration the user asked for: <c>--config</c>, else <c>--config-data</c>, else the
    ///     nearest configuration file of the working directory or its parents, else the default settings.
    /// </summary>
    /// <param name="context">The context with the options.</param>
    /// <param name="workingDirectory">The working directory.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The settings and the directory that ignore patterns are relative to, or the diagnostics.</returns>
    private static async Task<Configuration> LoadConfigurationAsync(
        Context context,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        // An explicit file wins
        if (context.ConfigFile != null)
        {
            return await LoadFileAsync(context.ConfigFile, cancellationToken).ConfigureAwait(false);
        }

        // Inline data is relative to the working directory
        if (context.ConfigData != null)
        {
            return FromResult(SettingsLoader.ParseConfigData(context.ConfigData, workingDirectory), workingDirectory);
        }

        // Otherwise look for a configuration file, and fall back to the built-in defaults
        var found = SettingsLocator.Find(workingDirectory);
        return found != null
            ? await LoadFileAsync(found, cancellationToken).ConfigureAwait(false)
            : new Configuration(YamlLintSettings.Default, workingDirectory, []);
    }

    /// <summary>
    ///     Loads a configuration file; its directory becomes the root of the ignore patterns.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The configuration.</returns>
    private static async Task<Configuration> LoadFileAsync(string path, CancellationToken cancellationToken)
    {
        var result = await SettingsLoader.LoadFileAsync(path, cancellationToken).ConfigureAwait(false);
        return FromResult(result, Path.GetDirectoryName(Path.GetFullPath(path)) ?? Directory.GetCurrentDirectory());
    }

    /// <summary>
    ///     Wraps the result of the settings loader.
    /// </summary>
    /// <param name="result">The loader result.</param>
    /// <param name="root">The root of the ignore patterns.</param>
    /// <returns>The configuration.</returns>
    private static Configuration FromResult(SettingsLoadResult result, string root) =>
        new(result.Settings, root, result.Diagnostics);

    /// <summary>
    ///     Reports configuration errors: each one on stderr, with a pointer to the help, and in the JSON report.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="diagnostics">The errors of the configuration.</param>
    private static void ReportConfigurationFailure(Context context, IReadOnlyList<SettingsDiagnostic> diagnostics)
    {
        foreach (var diagnostic in diagnostics)
        {
            context.WriteError(diagnostic.ToString());
        }

        context.WriteError($"See '{HelpCommand.ToolName} help configuration' for the configuration format.");

        // The JSON report always goes out, so that a program reading stdout gets a parsable answer
        var failures = diagnostics
            .Select(diagnostic => new ReportedFailure(
                ReportedFailure.ConfigurationKind,
                diagnostic.FilePath,
                diagnostic.Line,
                diagnostic.Column,
                diagnostic.Message))
            .ToList();
        ProblemFormatter.Write(context, new LintResult([], [], 0), failures, ErrorExitCode);
    }

    /// <summary>
    ///     Lists the files that would be linted instead of linting them.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="settings">The settings that select the files.</param>
    /// <param name="workingDirectory">The working directory.</param>
    /// <param name="root">The root of the ignore patterns.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    private static void ListFiles(
        Context context,
        YamlLintSettings settings,
        string workingDirectory,
        string root,
        CancellationToken cancellationToken)
    {
        var selection = FileSelector.Select(
            new FileSelectionRequest
            {
                Paths = context.Paths,
                WorkingDirectory = workingDirectory,
                Root = root,
                YamlFiles = settings.YamlFiles,
                Ignore = settings.Ignore ?? IgnorePatternSet.Empty
            },
            cancellationToken);

        ProblemFormatter.WriteFileList(context, selection.Files);
        foreach (var failure in selection.Failures)
        {
            context.WriteError($"{failure.Path}: {failure.Message}");
        }
    }

    /// <summary>
    ///     Reports the result of a lint run and sets the exit code.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="result">The result.</param>
    private static void ReportResult(Context context, LintResult result)
    {
        // Warnings that the user does not want to see do not count towards --strict either
        var warnings = context.NoWarnings ? 0 : result.WarningCount;
        var exitCode = DetermineExitCode(context.Strict, result.Failures.Count, result.ErrorCount, warnings);

        var failures = result.Failures
            .Select(failure => new ReportedFailure(ReportedFailure.FileKind, failure.Path, null, null, failure.Message))
            .ToList();
        foreach (var failure in result.Failures)
        {
            context.WriteError($"{failure.Path}: {failure.Message}");
        }

        ProblemFormatter.Write(context, result, failures, exitCode);

        // Nothing to lint is not a failure, but the user should know why the output is empty
        if (result.FilesChecked == 0 && result.Failures.Count == 0)
        {
            context.WriteNote(
                $"No YAML files were found. Check the paths and the 'yaml-files' and 'ignore' settings, " +
                $"or run '{HelpCommand.ToolName} --list-files'.");
        }

        context.RequestExitCode(exitCode);
    }

    /// <summary>
    ///     Maps the outcome of a run to the exit code.
    /// </summary>
    /// <param name="strict">Whether warnings alone fail the run.</param>
    /// <param name="failures">The number of files and paths that could not be checked.</param>
    /// <param name="errors">The number of error-level problems.</param>
    /// <param name="warnings">The number of warning-level problems that count.</param>
    /// <returns>1 for failures or errors, 2 for warnings only with <paramref name="strict"/>, otherwise 0.</returns>
    internal static int DetermineExitCode(bool strict, int failures, int errors, int warnings)
    {
        if (failures > 0 || errors > 0)
        {
            return ErrorExitCode;
        }

        return strict && warnings > 0 ? WarningsExitCode : 0;
    }

    /// <summary>
    ///     The outcome of loading the configuration.
    /// </summary>
    /// <param name="Settings">The settings, or <see langword="null"/> when the configuration has errors.</param>
    /// <param name="Root">The directory that the ignore patterns are relative to.</param>
    /// <param name="Diagnostics">The errors of the configuration; empty when there are none.</param>
    private sealed record Configuration(
        YamlLintSettings? Settings,
        string Root,
        IReadOnlyList<SettingsDiagnostic> Diagnostics);
}
