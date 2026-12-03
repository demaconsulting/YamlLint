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

using System.Text;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Verify.Cli;
using DemaConsulting.YamlLint.Verify.Corpus;
using DemaConsulting.YamlLint.Verify.FixCheck;
using DemaConsulting.YamlLint.Verify.Python;
using DemaConsulting.YamlLint.Verify.Reporting;
using DemaConsulting.YamlLint.Verify.Verification;

namespace DemaConsulting.YamlLint.Verify;

/// <summary>
///     The outside world of a run: Python yamllint, PyYAML and the fixer, behind seams so that tests can replace them.
/// </summary>
/// <param name="Theirs">Python yamllint (lint-diff).</param>
/// <param name="PyYaml">PyYAML (fix-check).</param>
/// <param name="Fixer">The fixer (fix-check).</param>
internal sealed record VerifyServices(ITheirLinter Theirs, IPyYamlLoader PyYaml, IYamlFixAdapter Fixer)
{
    /// <summary>
    ///     Creates the services of a real run.
    /// </summary>
    /// <param name="options">The command line. Must not be null.</param>
    /// <returns>The services.</returns>
    public static VerifyServices Create(VerifyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        IYamlFixAdapter fixer = options.Fixer == VerifyOptions.IdentityFixer ? new IdentityFixAdapter() : new YamlFixerAdapter(options.UnsafeFixes);
        return new VerifyServices(new PythonYamllint(options.Python), new PyYamlLoader(options.Python), fixer);
    }
}

/// <summary>
///     Runs the verifier: selects the files and configurations, verifies, and writes the summary and the report.
/// </summary>
/// <remarks>
///     The exit code is 0 when there is no unexpected finding, 1 when there is at least one (a crash, a timeout and
///     a difference that no suppression covers all count) and 2 for a usage or setup error. The inputs are only ever
///     read; the only file written is the report, and the verifier refuses to write it over an input. Stateless and
///     thread-safe.
/// </remarks>
internal static class VerifyApplication
{
    /// <summary>
    ///     The exit code of a run without unexpected findings.
    /// </summary>
    public const int Passed = 0;

    /// <summary>
    ///     The exit code of a run with at least one unexpected finding.
    /// </summary>
    public const int Failed = 1;

    /// <summary>
    ///     The exit code of a usage or setup error.
    /// </summary>
    public const int UsageError = 2;

    /// <summary>
    ///     The default location of the suppression file, relative to the base directory.
    /// </summary>
    public const string DefaultSuppressionsFile = "tools/YamlLint.Verify/suppressions.json";

    /// <summary>
    ///     Runs the verifier.
    /// </summary>
    /// <param name="options">The command line. Must not be null.</param>
    /// <param name="output">Receives the summary. Must not be null.</param>
    /// <param name="error">Receives the problems and the progress. Must not be null.</param>
    /// <param name="baseDirectory">The directory that relative paths are resolved against and shown relative to. Must not be null.</param>
    /// <param name="services">Python and the fixer (a seam for tests); <see langword="null"/> selects the real ones.</param>
    /// <returns>The exit code.</returns>
    public static async Task<int> RunAsync(VerifyOptions options, TextWriter output, TextWriter error, string baseDirectory, VerifyServices? services = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(baseDirectory);

        if (options.Help)
        {
            await output.WriteLineAsync(VerifyOptions.Usage);
            return Passed;
        }

        try
        {
            var configs = await ConfigChoice.ResolveAsync(options.Configs, baseDirectory);
            var files = InputFiles.Select(options, baseDirectory);
            if (files.Count == 0)
            {
                throw new UsageException("No YAML files found.");
            }

            if (options.MaxFiles is { } maxFiles)
            {
                files = InputFiles.Sample(files, maxFiles);
            }

            var reportPath = options.ReportPath is null ? null : Path.GetFullPath(Path.Combine(baseDirectory, options.ReportPath));
            if (reportPath is not null && files.Any(file => string.Equals(file, reportPath, StringComparison.OrdinalIgnoreCase)))
            {
                throw new UsageException("The report path is one of the files to verify; inputs are never written.");
            }

            var suppressions = LoadSuppressions(options, baseDirectory);
            services ??= VerifyServices.Create(options);
            var timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            var runner = new PairRunner(options.Jobs, timeout, suppressions, baseDirectory, error);

            (PairRun run, string reference) = options.Mode == VerifyMode.LintDiff
                ? await RunLintDiffAsync(options, services, runner, files, configs, timeout, error)
                : await RunFixCheckAsync(services, runner, files, configs, timeout);

            var summary = new RunSummary(
                options.Mode,
                [.. configs.Select(static c => c.Name)],
                files.Count,
                run.Pairs,
                run.Elapsed,
                run.Abandoned,
                options.Dema ? Path.GetFullPath(options.DemaRoot) : null,
                [.. RuleCatalog.ImplementedRuleIds.Order(StringComparer.Ordinal)],
                suppressions,
                reference);

            ConsoleSummary.Write(output, summary, baseDirectory, options.MaxListed);
            if (reportPath is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
                await File.WriteAllTextAsync(reportPath, MarkdownReport.Render(summary, baseDirectory, options.MaxListed), new UTF8Encoding(false));
                await output.WriteLineAsync($"Report written to {reportPath}");
            }

            return summary.ExitCode;
        }
        catch (UsageException ex)
        {
            await error.WriteLineAsync($"error: {ex.Message}");
            return UsageError;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            await error.WriteLineAsync($"error: {ex.Message}");
            return UsageError;
        }
    }

    /// <summary>
    ///     Runs yamllint on every file and configuration, then compares.
    /// </summary>
    /// <param name="options">The command line.</param>
    /// <param name="services">The services.</param>
    /// <param name="runner">The pair runner.</param>
    /// <param name="files">The files.</param>
    /// <param name="configs">The configurations.</param>
    /// <param name="timeout">The time limit per file.</param>
    /// <param name="progress">Receives the progress lines.</param>
    /// <returns>The pairs and the description of the reference.</returns>
    /// <exception cref="UsageException">Thrown when yamllint cannot be run.</exception>
    private static async Task<(PairRun Run, string Reference)> RunLintDiffAsync(
        VerifyOptions options,
        VerifyServices services,
        PairRunner runner,
        IReadOnlyList<string> files,
        IReadOnlyList<ConfigChoice> configs,
        TimeSpan timeout,
        TextWriter progress)
    {
        var (available, description) = await services.Theirs.PreflightAsync();
        if (!available)
        {
            throw new UsageException(description);
        }

        var theirs = new Dictionary<string, IReadOnlyDictionary<string, TheirResult>>(StringComparer.Ordinal);
        foreach (var config in configs)
        {
            await progress.WriteLineAsync($"Running {description} on {files.Count} files with the configuration '{config.Name}'...");
            theirs[config.Name] = await services.Theirs.LintAsync(config, files, options.Jobs, timeout);
        }

        var implemented = new HashSet<string>(RuleCatalog.ImplementedRuleIds, StringComparer.Ordinal);
        var work = new LintDiffWork(theirs, implemented);
        var run = await runner.RunAsync(files, configs, work.RunAsync);
        return (run, description);
    }

    /// <summary>
    ///     Fixes every file and checks the fix.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="runner">The pair runner.</param>
    /// <param name="files">The files.</param>
    /// <param name="configs">The configurations.</param>
    /// <param name="timeout">The time limit per file.</param>
    /// <returns>The pairs and the description of the fixer.</returns>
    /// <exception cref="UsageException">Thrown when the fixer or PyYAML cannot be used.</exception>
    private static async Task<(PairRun Run, string Reference)> RunFixCheckAsync(
        VerifyServices services,
        PairRunner runner,
        IReadOnlyList<string> files,
        IReadOnlyList<ConfigChoice> configs,
        TimeSpan timeout)
    {
        if (!services.Fixer.IsAvailable(out var reason))
        {
            throw new UsageException(reason);
        }

        var (available, description) = await services.PyYaml.PreflightAsync();
        if (!available)
        {
            throw new UsageException(description);
        }

        var checker = new FixChecker(services.Fixer, services.PyYaml, timeout);
        var run = await runner.RunAsync(files, configs, async (file, config) =>
        {
            if (!FileText.TryRead(file, out var text, out var unreadable))
            {
                return PairRunner.Failure(file, config, FindingKind.Unreadable, unreadable);
            }

            return await checker.CheckAsync(file, text, config);
        });
        return (run, $"fixer: {services.Fixer.Name}; data check: YamlDotNet events and {description}");
    }

    /// <summary>
    ///     Loads the suppression file: the one named, or the default one when it exists.
    /// </summary>
    /// <param name="options">The command line.</param>
    /// <param name="baseDirectory">The base directory.</param>
    /// <returns>The suppressions; empty when none is named and the default file does not exist.</returns>
    /// <exception cref="UsageException">Thrown when a named file is missing or a file is invalid.</exception>
    private static SuppressionSet LoadSuppressions(VerifyOptions options, string baseDirectory)
    {
        if (options.SuppressionsFile is not null)
        {
            var named = Path.GetFullPath(Path.Combine(baseDirectory, options.SuppressionsFile));
            return File.Exists(named) ? SuppressionSet.Load(named) : throw new UsageException($"The suppression file '{named}' does not exist.");
        }

        var fallback = Path.GetFullPath(Path.Combine(baseDirectory, DefaultSuppressionsFile));
        return File.Exists(fallback) ? SuppressionSet.Load(fallback) : SuppressionSet.Empty;
    }
}
