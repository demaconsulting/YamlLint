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
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;

namespace DemaConsulting.YamlLint.Tool.Cli;

/// <summary>
///     Runs the fix command (<c>--fix</c>): calls the library to fix the files, reports what was fixed and what
///     remains, and sets the exit code.
/// </summary>
/// <remarks>
///     <para>
///         Glue only. The library decides which fixes apply and whether a fix may be written; this unit passes
///         the settings and the paths, prints one line for each file that changed (with the unified diff for
///         <c>--dry-run</c>), reports a refused fix as a note on stderr, and hands the problems that remain to
///         <see cref="ProblemFormatter"/>, so that the formats are the ones of a lint run. The exit code follows
///         the problems that remain, like a lint run: 1 for an error, a failed file, or, with <c>--dry-run</c>,
///         a file that would change; 2 for warnings with <c>--strict</c>.
///     </para>
///     <para>
///         Stateless; all output and the exit code go through the <see cref="Context"/>.
///     </para>
/// </remarks>
internal static class FixCommand
{
    /// <summary>
    ///     Fixes the files that the context names and reports the outcome.
    /// </summary>
    /// <param name="context">The context with the options, the output, and the exit code.</param>
    /// <param name="settings">The settings that apply to the files.</param>
    /// <param name="workingDirectory">The directory that the paths are relative to.</param>
    /// <param name="settingsRoot">The directory that the ignore patterns of the settings are relative to.</param>
    /// <param name="cancellationToken">A token that cancels the run.</param>
    /// <returns>A task that completes when the output is written.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> or <paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is canceled.</exception>
    public static async Task RunAsync(
        Context context,
        YamlLintSettings settings,
        string workingDirectory,
        string settingsRoot,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(settings);

        var result = await YamlFixer.FixFilesAsync(
            new FixFilesRequest
            {
                Settings = settings,
                Paths = context.Paths,
                WorkingDirectory = workingDirectory,
                SettingsRoot = settingsRoot,
                WriteChanges = !context.DryRun,
                Options = new FixOptions { UnsafeFixes = context.UnsafeFixes }
            },
            cancellationToken).ConfigureAwait(false);

        Report(context, result);
    }

    /// <summary>
    ///     Reports the outcome of a fix run and requests the exit code.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="result">The result of the run.</param>
    private static void Report(Context context, FixResult result)
    {
        // The problems that remain decide the exit code; warnings that are not wanted do not count
        var warnings = context.NoWarnings ? 0 : result.WarningCount;
        var exitCode = LintCommand.DetermineExitCode(context.Strict, result.Failures.Count, result.ErrorCount, warnings);

        // A dry run that would change a file fails, so that it can gate a build
        if (context.DryRun && result.FilesChanged > 0)
        {
            exitCode = Math.Max(exitCode, 1);
        }

        var failures = result.Failures
            .Select(failure => new ReportedFailure(ReportedFailure.FileKind, failure.Path, null, null, failure.Message))
            .ToList();
        foreach (var failure in result.Failures)
        {
            context.WriteError($"{failure.Path}: {failure.Message}");
        }

        // The JSON report carries the fix details itself; the other formats get a line for each changed file
        if (context.Format != OutputFormat.Json)
        {
            WriteChangedFiles(context, result);
        }

        WriteNotes(context, result);

        var remaining = new LintResult(result.RemainingProblems, [], result.FilesChecked);
        ProblemFormatter.Write(context, remaining, failures, exitCode, result);

        if (result.FilesChecked == 0 && result.Failures.Count == 0)
        {
            context.WriteNote(
                $"No YAML files were found. Check the paths and the 'yaml-files' and 'ignore' settings, " +
                $"or run '{HelpCommand.ToolName} --list-files'.");
        }

        context.RequestExitCode(exitCode);
    }

    /// <summary>
    ///     Writes a line for each file that fixing changed, and for a dry run the diff of the change.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="result">The result of the run.</param>
    private static void WriteChangedFiles(Context context, FixResult result)
    {
        var verb = context.DryRun ? "would fix" : "fixed";
        foreach (var file in result.Files.Where(file => file.IsChanged))
        {
            var rules = file.AppliedFixes
                .GroupBy(applied => applied.RuleId, StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => $"{group.Key} {group.Count()}");
            context.WriteLine($"{file.DisplayPath}: {verb} {Count(file.AppliedFixes.Count, "problem")} ({string.Join(", ", rules)})");
            if (context.DryRun)
            {
                context.WriteLine(file.ToUnifiedDiff().TrimEnd('\n'));
            }
        }

        if (result.FilesChanged > 0)
        {
            context.WriteLine($"{(context.DryRun ? "Would fix" : "Fixed")} {Count(result.AppliedCount, "problem")} in {Count(result.FilesChanged, "file")}.");
        }
    }

    /// <summary>
    ///     Writes the notes of a fix run to stderr: fixes that were refused and runs that stopped early.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="result">The result of the run.</param>
    private static void WriteNotes(Context context, FixResult result)
    {
        foreach (var file in result.Files)
        {
            foreach (var refused in file.RefusedFixes)
            {
                context.WriteNote(
                    $"{file.DisplayPath}:{refused.Line}:{refused.Column}: not fixed ({refused.RuleId}): {refused.Reason}");
            }

            if (file.ReachedPassLimit)
            {
                context.WriteNote($"{file.DisplayPath}: stopped after {file.PassCount} passes; run the fix again for the rest.");
            }
        }
    }

    /// <summary>
    ///     Gets a count with its noun in the singular or the plural.
    /// </summary>
    /// <param name="count">The count.</param>
    /// <param name="noun">The singular noun.</param>
    /// <returns>For example <c>1 problem</c> or <c>2 problems</c>.</returns>
    private static string Count(int count, string noun) =>
        count == 1 ? $"1 {noun}" : $"{count} {noun}s";
}
