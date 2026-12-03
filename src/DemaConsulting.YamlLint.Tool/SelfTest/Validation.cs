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

using System.Runtime.InteropServices;
using DemaConsulting.TestResults.IO;
using DemaConsulting.YamlLint.Tool.Cli;
using DemaConsulting.YamlLint.Tool.Utilities;

namespace DemaConsulting.YamlLint.Tool.SelfTest;

/// <summary>
///     Provides self-validation functionality for the YamlLint Tool.
/// </summary>
internal static class Validation
{
    /// <summary>
    ///     The text of a file with a trailing-spaces problem on line 2 and a line-length problem on line 3. It
    ///     starts with a document start marker, which the default preset requires, so that these are its only
    ///     problems.
    /// </summary>
    private static readonly string ProblemYaml =
        "---\n" +
        "name: demo\u0020\u0020\u0020\n" +
        "description: " + string.Join(' ', Enumerable.Repeat("word", 20)) + "\n";

    /// <summary>
    ///     The text of a file without any problem: it starts with the document start marker that the default
    ///     preset requires.
    /// </summary>
    private const string CleanYaml = "---\nname: demo\nitems:\n  - one\n  - two\n";

    /// <summary>
    ///     A configuration that makes line-length a warning and switches trailing-spaces off.
    /// </summary>
    private const string ConfigurationYaml =
        "extends: default\nrules:\n  line-length:\n    level: warning\n  trailing-spaces: disable\n";

    /// <summary>
    ///     Runs self-validation tests and optionally writes results to a file.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
    /// <remarks>
    ///     If any self-test fails, <c>context.WriteError</c> is called for each failure, which sets
    ///     <c>context.ExitCode</c> to 1 as a side-effect. If a results file is requested and its
    ///     extension is unsupported, <c>context.WriteError</c> is also called, resulting in a
    ///     non-zero exit code.
    /// </remarks>
    public static void Run(Context context)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(context);

        // Print validation header
        PrintValidationHeader(context);

        // Create test results collection
        var testResults = new DemaConsulting.TestResults.TestResults
        {
            Name = "YamlLint Tool Self-Validation"
        };

        // Run core functionality tests
        RunVersionTest(context, testResults);
        RunHelpTest(context, testResults);
        RunLintDetectsProblemsTest(context, testResults);
        RunLintAcceptsCleanFileTest(context, testResults);
        RunLintHonorsConfigurationTest(context, testResults);
        RunFixRepairsProblemsTest(context, testResults);

        // Calculate totals
        var totalTests = testResults.Results.Count;
        var passedTests = testResults.Results.Count(t => t.Outcome == DemaConsulting.TestResults.TestOutcome.Passed);
        var failedTests = testResults.Results.Count(t => t.Outcome == DemaConsulting.TestResults.TestOutcome.Failed);

        // Print summary
        context.WriteLine("");
        context.WriteLine($"Total Tests: {totalTests}");
        context.WriteLine($"Passed: {passedTests}");
        if (failedTests > 0)
        {
            context.WriteError($"Failed: {failedTests}");
        }
        else
        {
            context.WriteLine($"Failed: {failedTests}");
        }

        // Write results file if requested
        if (context.ResultsFile != null)
        {
            WriteResultsFile(context, testResults);
        }
    }

    /// <summary>
    ///     Prints the validation header with system information.
    /// </summary>
    /// <param name="context">The context for output.</param>
    private static void PrintValidationHeader(Context context)
    {
        var heading = new string('#', context.HeadingDepth);
        context.WriteLine($"{heading} DEMA Consulting YamlLint Tool");
        context.WriteLine("");
        foreach (var line in FormatInformationTable(
                     [
                         ("Tool Version", Program.Version),
                         ("Machine Name", Environment.MachineName),
                         ("OS Version", RuntimeInformation.OSDescription),
                         ("DotNet Runtime", RuntimeInformation.FrameworkDescription),
                         ("Time Stamp", $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC")
                     ]))
        {
            context.WriteLine(line);
        }

        context.WriteLine("");
    }

    /// <summary>
    ///     Formats name/value pairs as a Markdown table whose columns are sized to the longest
    ///     name and value, so every row has the same width regardless of the value lengths.
    /// </summary>
    /// <param name="rows">The name/value pairs to format.</param>
    /// <returns>The header row, the separator row, and one line per pair.</returns>
    /// <remarks>
    ///     Pipe characters and line breaks in values are escaped or replaced so that each pair
    ///     always occupies exactly one table row.
    /// </remarks>
    internal static IReadOnlyList<string> FormatInformationTable(IReadOnlyList<(string Name, string Value)> rows)
    {
        // Sanitize the cells so they cannot break the table structure
        var cells = rows
            .Select(r => (Name: SanitizeCell(r.Name), Value: SanitizeCell(r.Value)))
            .ToList();

        // Size the columns to the widest cell, including the column headings
        const string nameHeading = "Information";
        const string valueHeading = "Value";
        var nameWidth = cells.Select(c => c.Name.Length).Append(nameHeading.Length).Max();
        var valueWidth = cells.Select(c => c.Value.Length).Append(valueHeading.Length).Max();

        // Build the heading, separator, and data rows
        var lines = new List<string>
        {
            $"| {nameHeading.PadRight(nameWidth)} | {valueHeading.PadRight(valueWidth)} |",
            $"| :{new string('-', nameWidth - 1)} | :{new string('-', valueWidth - 1)} |"
        };
        lines.AddRange(cells.Select(c => $"| {c.Name.PadRight(nameWidth)} | {c.Value.PadRight(valueWidth)} |"));
        return lines;
    }

    /// <summary>
    ///     Makes text safe for use in a single Markdown table cell.
    /// </summary>
    /// <param name="text">The cell text.</param>
    /// <returns>The text with pipes escaped and line breaks replaced by spaces.</returns>
    private static string SanitizeCell(string? text) =>
        (text ?? string.Empty)
            .Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);

    /// <summary>
    ///     Runs a test for version display functionality.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunVersionTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult("YamlLintTool_VersionDisplay");

        try
        {
            using var tempDir = new TemporaryDirectory();
            var logFile = PathHelpers.SafePathCombine(tempDir.DirectoryPath, "version-test.log");

            // Build command line arguments
            var args = new List<string>
            {
                "--silent",
                "--log", logFile,
                "--version"
            };

            // Run the program
            int exitCode;
            using (var testContext = Context.Create([.. args]))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            // Check if execution succeeded
            if (exitCode == 0)
            {
                // Read log content
                var logContent = File.ReadAllText(logFile);

                // Verify version string is in log (version contains dots like 0.0.0)
                var versionPattern = new System.Text.RegularExpressions.Regex(
                    @"\b\d+\.\d+\.\d+",
                    System.Text.RegularExpressions.RegexOptions.None,
                    TimeSpan.FromSeconds(1));
                if (!string.IsNullOrWhiteSpace(logContent) &&
                    versionPattern.IsMatch(logContent))
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ YamlLintTool_VersionDisplay - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = "Version string not found in log";
                    context.WriteError($"✗ YamlLintTool_VersionDisplay - Failed: Version string not found in log");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode}";
                context.WriteError($"✗ YamlLintTool_VersionDisplay - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, "YamlLintTool_VersionDisplay", ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test for help display functionality.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunHelpTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult("YamlLintTool_HelpDisplay");

        try
        {
            using var tempDir = new TemporaryDirectory();
            var logFile = PathHelpers.SafePathCombine(tempDir.DirectoryPath, "help-test.log");

            // Build command line arguments
            var args = new List<string>
            {
                "--silent",
                "--log", logFile,
                "--help"
            };

            // Run the program
            int exitCode;
            using (var testContext = Context.Create([.. args]))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            // Check if execution succeeded
            if (exitCode == 0)
            {
                // Read log content
                var logContent = File.ReadAllText(logFile);

                // Verify help text is in log
                if (logContent.Contains("Usage:") && logContent.Contains("Options:"))
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ YamlLintTool_HelpDisplay - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = "Help text not found in log";
                    context.WriteError($"✗ YamlLintTool_HelpDisplay - Failed: Help text not found in log");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode}";
                context.WriteError($"✗ YamlLintTool_HelpDisplay - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, "YamlLintTool_HelpDisplay", ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test that lints a file with trailing spaces and a long line and expects both problems.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunLintDetectsProblemsTest(Context context, DemaConsulting.TestResults.TestResults testResults) =>
        RunLintTest(context, testResults, "YamlLintTool_LintDetectsProblems", directory =>
        {
            // Lint a file with two kinds of problems using the built-in default preset
            var file = WriteFile(directory, "bad.yaml", ProblemYaml);
            var (exitCode, log) = RunLint(directory, "--format", "parsable", "--config-data", "default", file);

            // Both problems must be reported, and the exit code must be 1
            if (exitCode != 1)
            {
                return $"Exit code {exitCode}, expected 1";
            }

            return log.Contains("(trailing-spaces)", StringComparison.Ordinal) &&
                   log.Contains("(line-length)", StringComparison.Ordinal)
                ? null
                : "Problems not found in log";
        });

    /// <summary>
    ///     Runs a test that lints a clean file and expects no output and exit code 0.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunLintAcceptsCleanFileTest(Context context, DemaConsulting.TestResults.TestResults testResults) =>
        RunLintTest(context, testResults, "YamlLintTool_LintAcceptsCleanFile", directory =>
        {
            // Lint a file without a problem using the built-in default preset
            var file = WriteFile(directory, "clean.yaml", CleanYaml);
            var (exitCode, log) = RunLint(directory, "--format", "parsable", "--config-data", "default", file);

            // The run must succeed without printing anything
            if (exitCode != 0)
            {
                return $"Exit code {exitCode}, expected 0";
            }

            return string.IsNullOrWhiteSpace(log) ? null : "Unexpected output for a clean file";
        });

    /// <summary>
    ///     Runs a test that fixes the problem file with the default preset and expects exit code 0, a file
    ///     without trailing spaces and without a line over the limit, and a clean lint of the fixed file.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunFixRepairsProblemsTest(Context context, DemaConsulting.TestResults.TestResults testResults) =>
        RunLintTest(context, testResults, "YamlLintTool_FixRepairsProblems", directory =>
        {
            // Fix a file with two kinds of problems using the built-in default preset
            var file = WriteFile(directory, "bad.yaml", ProblemYaml);
            var (exitCode, _) = RunLint(directory, "--fix", "--format", "parsable", "--config-data", "default", file);

            // Every problem has a fix, so nothing remains and the exit code is 0
            if (exitCode != 0)
            {
                return $"Exit code {exitCode}, expected 0";
            }

            // The file changed in the way the fixes promise: no trailing spaces and no long line
            var lines = File.ReadAllText(file).Split('\n');
            if (lines.Any(line => line.EndsWith(' ')) || lines.Any(line => line.Length > 80))
            {
                return "The fixed file still has trailing spaces or a long line";
            }

            // The fixed file lints clean
            var (lintExit, lintLog) = RunLint(directory, "--format", "parsable", "--config-data", "default", file);
            return lintExit == 0 && string.IsNullOrWhiteSpace(lintLog) ? null : "The fixed file still has problems";
        });

    /// <summary>
    ///     Runs a test that lints the problem file with a configuration that turns one rule into a warning and
    ///     another off, with <c>--strict</c>, and expects exit code 2 and only the warning.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunLintHonorsConfigurationTest(
        Context context,
        DemaConsulting.TestResults.TestResults testResults) =>
        RunLintTest(context, testResults, "YamlLintTool_LintHonorsConfiguration", directory =>
        {
            // Lint the problem file with a configuration file: line-length is a warning, trailing-spaces is off
            var file = WriteFile(directory, "bad.yaml", ProblemYaml);
            var configuration = WriteFile(directory, "config.yaml", ConfigurationYaml);
            var (exitCode, log) = RunLint(directory, "--format", "parsable", "--strict", "--config", configuration, file);

            // Only warnings remain, so --strict must give exit code 2, and only line-length may be reported
            if (exitCode != 2)
            {
                return $"Exit code {exitCode}, expected 2";
            }

            return log.Contains("(line-length)", StringComparison.Ordinal) &&
                   !log.Contains("(trailing-spaces)", StringComparison.Ordinal)
                ? null
                : "Configuration was not honored";
        });

    /// <summary>
    ///     Runs one lint self-test in a temporary directory and records its outcome.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    /// <param name="testName">The name of the test.</param>
    /// <param name="check">
    ///     Runs the check in the given temporary directory; returns <see langword="null"/> when the check passed,
    ///     else the reason for the failure.
    /// </param>
    private static void RunLintTest(
        Context context,
        DemaConsulting.TestResults.TestResults testResults,
        string testName,
        Func<string, string?> check)
    {
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(testName);

        try
        {
            using var tempDir = new TemporaryDirectory();
            var failure = check(tempDir.DirectoryPath);
            if (failure == null)
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                context.WriteLine($"✓ {testName} - Passed");
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = failure;
                context.WriteError($"✗ {testName} - Failed: {failure}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, testName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs the tool silently with the given arguments and returns its exit code and the log it wrote.
    /// </summary>
    /// <param name="directory">The temporary directory that receives the log file.</param>
    /// <param name="arguments">The lint arguments, which always include an explicit configuration.</param>
    /// <returns>The exit code and the content of the log file.</returns>
    private static (int ExitCode, string Log) RunLint(string directory, params string[] arguments)
    {
        var logFile = PathHelpers.SafePathCombine(directory, "lint-test.log");
        int exitCode;
        using (var testContext = Context.Create(["--silent", "--log", logFile, .. arguments]))
        {
            Program.Run(testContext);
            exitCode = testContext.ExitCode;
        }

        return (exitCode, File.ReadAllText(logFile));
    }

    /// <summary>
    ///     Writes a text file into a directory.
    /// </summary>
    /// <param name="directory">The directory.</param>
    /// <param name="name">The file name.</param>
    /// <param name="content">The text of the file.</param>
    /// <returns>The full path of the file.</returns>
    private static string WriteFile(string directory, string name, string content)
    {
        var path = PathHelpers.SafePathCombine(directory, name);
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>
    ///     Writes test results to a file in TRX or JUnit format.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results to write.</param>
    private static void WriteResultsFile(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        if (context.ResultsFile == null)
        {
            return;
        }

        try
        {
            var extension = Path.GetExtension(context.ResultsFile).ToLowerInvariant();
            string content;

            if (extension == ".trx")
            {
                content = TrxSerializer.Serialize(testResults);
            }
            else if (extension == ".xml")
            {
                // Assume JUnit format for .xml extension
                content = JUnitSerializer.Serialize(testResults);
            }
            else
            {
                context.WriteError($"Error: Unsupported results file format '{extension}'. Use .trx or .xml extension.");
                return;
            }

            // Create the folder of the results file when it does not exist, then write the file
            PathHelpers.CreateParentDirectory(context.ResultsFile);
            File.WriteAllText(context.ResultsFile, content);
            context.WriteLine($"Results written to {context.ResultsFile}");
        }
        // Generic catch is justified here as a top-level handler to log file write errors, including a
        // folder that cannot be created (IOException, UnauthorizedAccessException, NotSupportedException,
        // or ArgumentException for a malformed path)
        catch (Exception ex)
        {
            context.WriteError($"Error: Failed to write results file: {ex.Message}");
        }
    }

    /// <summary>
    ///     Creates a new test result object with common properties.
    /// </summary>
    /// <param name="testName">The name of the test.</param>
    /// <returns>A new test result object.</returns>
    private static DemaConsulting.TestResults.TestResult CreateTestResult(string testName)
    {
        return new DemaConsulting.TestResults.TestResult
        {
            Name = testName,
            ClassName = "Validation",
            CodeBase = "YamlLintTool"
        };
    }

    /// <summary>
    ///     Finalizes a test result by setting its duration and adding it to the collection.
    /// </summary>
    /// <param name="test">The test result to finalize.</param>
    /// <param name="startTime">The start time of the test.</param>
    /// <param name="testResults">The test results collection to add to.</param>
    private static void FinalizeTestResult(
        DemaConsulting.TestResults.TestResult test,
        DateTime startTime,
        DemaConsulting.TestResults.TestResults testResults)
    {
        test.Duration = DateTime.UtcNow - startTime;
        testResults.Results.Add(test);
    }

    /// <summary>
    ///     Handles test exceptions by setting failure information and logging the error.
    /// </summary>
    /// <param name="test">The test result to update.</param>
    /// <param name="context">The context for output.</param>
    /// <param name="testName">The name of the test for error messages.</param>
    /// <param name="ex">The exception that occurred.</param>
    private static void HandleTestException(
        DemaConsulting.TestResults.TestResult test,
        Context context,
        string testName,
        Exception ex)
    {
        test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
        test.ErrorMessage = $"Exception: {ex.Message}";
        context.WriteError($"✗ {testName} - FAILED: {ex.Message}");
    }

    /// <summary>
    ///     Represents a temporary directory that is automatically deleted when disposed.
    /// </summary>
    private sealed class TemporaryDirectory : IDisposable
    {
        /// <summary>
        ///     Gets the path to the temporary directory.
        /// </summary>
        public string DirectoryPath { get; }

        /// <summary>
        ///     Initializes a new instance of the <see cref="TemporaryDirectory"/> class.
        /// </summary>
        public TemporaryDirectory()
        {
            DirectoryPath = PathHelpers.SafePathCombine(Path.GetTempPath(), $"yamllint_validation_{Guid.NewGuid()}");

            try
            {
                Directory.CreateDirectory(DirectoryPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                throw new InvalidOperationException($"Failed to create temporary directory: {ex.Message}", ex);
            }
        }

        /// <summary>
        ///     Deletes the temporary directory and all its contents.
        /// </summary>
        public void Dispose()
        {
            try
            {
                if (Directory.Exists(DirectoryPath))
                {
                    Directory.Delete(DirectoryPath, true);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Ignore cleanup errors during disposal
            }
        }
    }
}
