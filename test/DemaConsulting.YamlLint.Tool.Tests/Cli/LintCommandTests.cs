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

using System.Text.Json;
using DemaConsulting.YamlLint.Tool.Cli;
using DemaConsulting.YamlLint.Tool.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tool.Tests.Cli;

/// <summary>
///     Unit tests for the LintCommand class.
/// </summary>
[Collection("Sequential")]
public class LintCommandTests
{
    /// <summary>
    ///     The configuration that every test but one writes first, so that no configuration of a parent
    ///     of the temporary directory can change a result.
    /// </summary>
    private const string DefaultConfiguration = "extends: default\n";

    /// <summary>
    ///     A configuration that reports lines over 80 characters as warnings.
    /// </summary>
    private const string WarningConfiguration = "extends: default\nrules:\n  line-length:\n    level: warning\n";

    /// <summary>
    ///     Runs the lint command for the arguments and returns the exit code.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code of the context.</returns>
    private static int Lint(params string[] args)
    {
        using var context = Context.Create(args);
        LintCommand.Run(context);
        return context.ExitCode;
    }

    /// <summary>
    ///     Test that problems go to stdout and make the exit code 1.
    /// </summary>
    [Fact]
    public void LintCommand_Run_FileWithProblem_ReportsOnStdoutAndExitsOne()
    {
        // Arrange: a file with trailing spaces
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("a.yaml");

        // Assert: the problem is on stdout, nothing is on stderr
        Assert.Equal(1, exitCode);
        Assert.Contains("a.yaml", sandbox.Output);
        Assert.Contains("2:11", sandbox.Output);
        Assert.Contains("(trailing-spaces)", sandbox.Output);
        Assert.Equal(string.Empty, sandbox.Error);
    }

    /// <summary>
    ///     Test that a clean file prints nothing and exits 0.
    /// </summary>
    [Fact]
    public void LintCommand_Run_CleanFile_PrintsNothingAndExitsZero()
    {
        // Arrange: a file without problems
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("a.yaml");

        // Assert: no output at all, in particular no banner
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
        Assert.Equal(string.Empty, sandbox.Error);
    }

    /// <summary>
    ///     Test that without paths the working directory is linted recursively.
    /// </summary>
    [Fact]
    public void LintCommand_Run_NoPaths_LintsWorkingDirectoryRecursively()
    {
        // Arrange: bad files in the working directory and below it, and a file that is not YAML
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("sub/deeper/b.yml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("notes.txt", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Lint();

        // Assert: both YAML files are reported with paths relative to the working directory
        Assert.Equal(1, exitCode);
        Assert.Contains("a.yaml", sandbox.Output);
        Assert.Contains("sub/deeper/b.yml", sandbox.Output);
        Assert.DoesNotContain("notes.txt", sandbox.Output);
    }

    /// <summary>
    ///     Test that without a configuration file the default settings apply.
    /// </summary>
    [Fact]
    public void LintCommand_Run_NoConfigurationFile_UsesDefaultSettings()
    {
        // Arrange: a long line and no configuration file
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.LongLineYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("a.yaml");

        // Assert: the default limit of 80 characters applies
        Assert.Equal(1, exitCode);
        Assert.Contains("line too long (92 > 80 characters)", sandbox.Output);
    }

    /// <summary>
    ///     Test that the configuration file option wins over the discovered configuration.
    /// </summary>
    [Fact]
    public void LintCommand_Run_ConfigFileOption_OverridesDiscoveredConfiguration()
    {
        // Arrange: a discovered configuration that reports the problem, and an explicit one that disables it
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("other.yaml", "extends: default\nrules:\n  trailing-spaces: disable\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("-c", "other.yaml", "a.yaml");

        // Assert: the explicit configuration was used
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that the configuration data option wins over the discovered configuration.
    /// </summary>
    [Fact]
    public void LintCommand_Run_ConfigDataOption_OverridesDiscoveredConfiguration()
    {
        // Arrange: a discovered configuration that reports the problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested with inline data that disables the rule
        var exitCode = Lint("-d", "{extends: default, rules: {trailing-spaces: disable}}", "a.yaml");

        // Assert: the inline configuration was used
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that a configuration preset name works as configuration data.
    /// </summary>
    [Fact]
    public void LintCommand_Run_ConfigDataPresetName_AppliesPreset()
    {
        // Arrange: a long line, which the relaxed preset reports as a warning
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.LongLineYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("--config-data", "relaxed", "a.yaml");

        // Assert: a warning only, so the exit code is 0
        Assert.Equal(0, exitCode);
        Assert.Contains("warning", sandbox.Output);
        Assert.Contains("(line-length)", sandbox.Output);
    }

    /// <summary>
    ///     Test that the nearest configuration file of a parent directory is discovered.
    /// </summary>
    [Fact]
    public void LintCommand_Run_ConfigurationInParentDirectory_IsDiscovered()
    {
        // Arrange: a configuration in the root, and the working directory below it
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  trailing-spaces: disable\n");
        sandbox.Write("sub/a.yaml", LintSandbox.TrailingSpacesYaml);
        Directory.SetCurrentDirectory(Path.Combine(sandbox.Root, "sub"));

        // Act: execute the operation being tested
        var exitCode = Lint();

        // Assert: the configuration of the parent disabled the rule
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that the ignore patterns of a configuration are relative to the directory of the file.
    /// </summary>
    [Fact]
    public void LintCommand_Run_IgnoreInConfigurationFile_IsRelativeToItsDirectory()
    {
        // Arrange: a configuration below the working directory that ignores one of its sibling files
        using var sandbox = new LintSandbox();
        sandbox.Write("conf/.yamllint.yaml", "extends: default\nignore: |\n  skipped.yaml\n");
        sandbox.Write("conf/skipped.yaml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("conf/kept.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("-c", "conf/.yamllint.yaml", "conf");

        // Assert: only the file that is not ignored is reported
        Assert.Equal(1, exitCode);
        Assert.Contains("conf/kept.yaml", sandbox.Output);
        Assert.DoesNotContain("skipped.yaml", sandbox.Output);
    }

    /// <summary>
    ///     Test that configuration errors go to stderr with a position, make the exit code 1, and stop the run.
    /// </summary>
    [Fact]
    public void LintCommand_Run_InvalidConfiguration_WritesPositionedErrorsToStderrAndExitsOne()
    {
        // Arrange: a configuration with a misspelled rule, and a file that would have problems
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  trailing-space: enable\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("a.yaml");

        // Assert: the error names the file, line, and column; the file was not linted
        Assert.Equal(1, exitCode);
        Assert.Matches(@"\.yamllint\.yaml\(3,3\): error: unknown rule ""trailing-space""", sandbox.Error);
        Assert.Contains("did you mean \"trailing-spaces\"", sandbox.Error);
        Assert.Contains("yamllint help configuration", sandbox.Error);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that a missing configuration file is reported as a configuration error.
    /// </summary>
    [Fact]
    public void LintCommand_Run_MissingConfigurationFile_ReportsErrorAndExitsOne()
    {
        // Arrange: a file and a configuration path that does not exist
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("-c", "missing.yamllint", "a.yaml");

        // Assert: the error names the file
        Assert.Equal(1, exitCode);
        Assert.Contains("missing.yamllint", sandbox.Error);
        Assert.Contains("cannot read configuration file", sandbox.Error);
    }

    /// <summary>
    ///     Test that a configuration error is listed in the JSON report, which is still written.
    /// </summary>
    [Fact]
    public void LintCommand_Run_InvalidConfigurationWithJson_ListsConfigurationFailure()
    {
        // Arrange: inline configuration with a misspelled rule
        using var sandbox = new LintSandbox();

        // Act: execute the operation being tested
        var exitCode = Lint("-f", "json", "-d", "{rules: {trailing-space: enable}}");

        // Assert: stdout is still parsable JSON, with the failure and its position
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var failure = document.RootElement.GetProperty("failures")[0];
        Assert.Equal("configuration", failure.GetProperty("kind").GetString());
        Assert.Equal("<config-data>", failure.GetProperty("file").GetString());
        Assert.Equal(1, failure.GetProperty("line").GetInt32());
        Assert.Contains("unknown rule", failure.GetProperty("message").GetString());
        Assert.Equal(1, document.RootElement.GetProperty("summary").GetProperty("exitCode").GetInt32());
        Assert.Contains("unknown rule", sandbox.Error);
    }

    /// <summary>
    ///     Test that a missing configuration file is listed in the JSON report with its file and without a line
    ///     or a column, which are left out instead of being invented.
    /// </summary>
    [Fact]
    public void LintCommand_Run_MissingConfigurationFileWithJson_ListsFailureWithoutPosition()
    {
        // Arrange: a file and a configuration path that does not exist
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("-f", "json", "-c", "missing.yamllint", "a.yaml");

        // Assert: stdout is parsable JSON with the failure and its file, but no position, and nothing was linted
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var failure = document.RootElement.GetProperty("failures")[0];
        Assert.Equal("configuration", failure.GetProperty("kind").GetString());
        Assert.Contains("missing.yamllint", failure.GetProperty("file").GetString());
        Assert.False(failure.TryGetProperty("line", out _));
        Assert.False(failure.TryGetProperty("column", out _));
        Assert.Contains("cannot read configuration file", failure.GetProperty("message").GetString());
        Assert.Equal(0, document.RootElement.GetProperty("problems").GetArrayLength());
        Assert.Equal(1, document.RootElement.GetProperty("summary").GetProperty("exitCode").GetInt32());
    }

    /// <summary>
    ///     Test that a missing path is a failure while the other paths are still linted.
    /// </summary>
    [Fact]
    public void LintCommand_Run_MissingPath_ReportsFailureAndLintsOtherPaths()
    {
        // Arrange: one file with a problem and one path that does not exist
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("nope.yaml", "a.yaml");

        // Assert: the failure is on stderr, the problem of the other file on stdout
        Assert.Equal(1, exitCode);
        Assert.Contains("nope.yaml", sandbox.Error);
        Assert.Contains("(trailing-spaces)", sandbox.Output);
    }

    /// <summary>
    ///     Test that a file failure is listed in the JSON report with the kind file.
    /// </summary>
    [Fact]
    public void LintCommand_Run_MissingPathWithJson_ListsFileFailure()
    {
        // Arrange: a path that does not exist
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);

        // Act: execute the operation being tested
        var exitCode = Lint("-f", "json", "nope.yaml");

        // Assert: the failure is listed without a position
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var failure = document.RootElement.GetProperty("failures")[0];
        Assert.Equal("file", failure.GetProperty("kind").GetString());
        Assert.Equal("nope.yaml", failure.GetProperty("file").GetString());
        Assert.False(failure.TryGetProperty("line", out _));
        Assert.Equal(1, document.RootElement.GetProperty("summary").GetProperty("failures").GetInt32());
    }

    /// <summary>
    ///     Test that a file that is not valid text is a failure and does not stop the run.
    /// </summary>
    [Fact]
    public void LintCommand_Run_FileWithInvalidEncoding_ReportsFailureAndExitsOne()
    {
        // Arrange: a file with bytes that are not UTF-8
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        File.WriteAllBytes(Path.Combine(sandbox.Root, "bad.yaml"), [0x6B, 0x3A, 0x20, 0xFF, 0xFE, 0xFD, 0x0A]);
        sandbox.Write("good.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Lint();

        // Assert: the failure names the file, and the other file was still linted
        Assert.Equal(1, exitCode);
        Assert.Contains("bad.yaml", sandbox.Error);
        Assert.Contains("good.yaml", sandbox.Output);
        Assert.Contains("(trailing-spaces)", sandbox.Output);
    }

    /// <summary>
    ///     Test that a file that is not valid text is listed in the JSON report as a file failure, and that the
    ///     other files are still linted.
    /// </summary>
    [Fact]
    public void LintCommand_Run_FileWithInvalidEncodingWithJson_ListsFailureAndLintsOtherFiles()
    {
        // Arrange: a file with bytes that are not UTF-8 and a file with a problem, which sorts after it
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        File.WriteAllBytes(Path.Combine(sandbox.Root, "bad.yaml"), [0x6B, 0x3A, 0x20, 0xFF, 0xFE, 0xFD, 0x0A]);
        sandbox.Write("good.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("-f", "json");

        // Assert: one file failure for the bad file, no position, and the problem of the other file
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var failures = document.RootElement.GetProperty("failures");
        Assert.Equal(1, failures.GetArrayLength());
        Assert.Equal("file", failures[0].GetProperty("kind").GetString());
        Assert.Equal("bad.yaml", failures[0].GetProperty("file").GetString());
        Assert.False(failures[0].TryGetProperty("line", out _));
        Assert.NotEqual(string.Empty, failures[0].GetProperty("message").GetString());
        var problems = document.RootElement.GetProperty("problems").EnumerateArray().ToList();
        Assert.NotEmpty(problems);
        Assert.DoesNotContain(problems, problem => problem.GetProperty("file").GetString() == "bad.yaml");
        Assert.Contains(
            problems,
            problem => problem.GetProperty("file").GetString() == "good.yaml" &&
                       problem.GetProperty("rule").GetString() == "trailing-spaces");
        Assert.Equal(1, document.RootElement.GetProperty("summary").GetProperty("failures").GetInt32());
    }

    /// <summary>
    ///     Test that warnings alone do not fail the run without strict mode.
    /// </summary>
    [Fact]
    public void LintCommand_Run_WarningsOnly_ExitsZero()
    {
        // Arrange: a long line that the configuration reports as a warning
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", WarningConfiguration);
        sandbox.Write("a.yaml", LintSandbox.LongLineYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("a.yaml");

        // Assert: the warning is reported but the exit code is 0
        Assert.Equal(0, exitCode);
        Assert.Contains("warning", sandbox.Output);
    }

    /// <summary>
    ///     Test that warnings alone make the exit code 2 in strict mode.
    /// </summary>
    [Fact]
    public void LintCommand_Run_WarningsOnlyStrict_ExitsTwo()
    {
        // Arrange: a long line that the configuration reports as a warning
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", WarningConfiguration);
        sandbox.Write("a.yaml", LintSandbox.LongLineYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("--strict", "a.yaml");

        // Assert: the run fails with the exit code for warnings
        Assert.Equal(2, exitCode);
    }

    /// <summary>
    ///     Test that hidden warnings do not count towards strict mode.
    /// </summary>
    [Fact]
    public void LintCommand_Run_WarningsOnlyStrictNoWarnings_ExitsZero()
    {
        // Arrange: a long line that the configuration reports as a warning
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", WarningConfiguration);
        sandbox.Write("a.yaml", LintSandbox.LongLineYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("-s", "--no-warnings", "a.yaml");

        // Assert: nothing is reported and the exit code is 0
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that errors win over warnings in strict mode.
    /// </summary>
    [Fact]
    public void LintCommand_Run_ErrorsAndWarningsStrict_ExitsOne()
    {
        // Arrange: a file with an error (trailing spaces) and a warning (long line)
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", WarningConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("b.yaml", LintSandbox.LongLineYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("--strict", "a.yaml", "b.yaml");

        // Assert: errors give exit code 1, not 2
        Assert.Equal(1, exitCode);
    }

    /// <summary>
    ///     Test that a failure wins over warnings in strict mode.
    /// </summary>
    [Fact]
    public void LintCommand_Run_MissingPathAndWarningsStrict_ExitsOne()
    {
        // Arrange: a warning-only file and a path that does not exist
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", WarningConfiguration);
        sandbox.Write("b.yaml", LintSandbox.LongLineYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("--strict", "nope.yaml", "b.yaml");

        // Assert: the failure gives exit code 1, not 2
        Assert.Equal(1, exitCode);
    }

    /// <summary>
    ///     Test the mapping of outcomes to exit codes.
    /// </summary>
    /// <param name="strict">Whether strict mode is on.</param>
    /// <param name="failures">The number of failures.</param>
    /// <param name="errors">The number of errors.</param>
    /// <param name="warnings">The number of warnings.</param>
    /// <param name="expected">The expected exit code.</param>
    [Theory]
    [InlineData(false, 0, 0, 0, 0)]
    [InlineData(true, 0, 0, 0, 0)]
    [InlineData(false, 0, 0, 3, 0)]
    [InlineData(true, 0, 0, 3, 2)]
    [InlineData(false, 0, 1, 0, 1)]
    [InlineData(true, 0, 1, 3, 1)]
    [InlineData(false, 1, 0, 0, 1)]
    [InlineData(true, 1, 0, 3, 1)]
    public void LintCommand_DetermineExitCode_Outcome_ReturnsExpectedCode(
        bool strict,
        int failures,
        int errors,
        int warnings,
        int expected)
    {
        // Act: execute the operation being tested
        var exitCode = LintCommand.DetermineExitCode(strict, failures, errors, warnings);

        // Assert: failures and errors give 1, strict warnings give 2, anything else 0
        Assert.Equal(expected, exitCode);
    }

    /// <summary>
    ///     Test that a run without files writes a note to stderr and exits 0.
    /// </summary>
    [Fact]
    public void LintCommand_Run_NoFilesFound_WritesNoteAndExitsZero()
    {
        // Arrange: an empty directory
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        Directory.CreateDirectory(Path.Combine(sandbox.Root, "empty"));

        // Act: execute the operation being tested
        var exitCode = Lint("empty");

        // Assert: the note explains the empty output, and it is not a failure
        Assert.Equal(0, exitCode);
        Assert.Contains("No YAML files were found", sandbox.Error);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that the list option prints the selected files and does not lint them.
    /// </summary>
    [Fact]
    public void LintCommand_Run_ListFiles_PrintsSelectedFilesWithoutLinting()
    {
        // Arrange: a bad file, a good file, an ignored file, and a file that is not YAML
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nignore: |\n  ignored.yaml\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("sub/b.yml", LintSandbox.CleanYaml);
        sandbox.Write("ignored.yaml", LintSandbox.CleanYaml);
        sandbox.Write("notes.txt", LintSandbox.CleanYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("--list-files");

        // Assert: the selected files are listed (the configuration file matches yaml-files), the problem is not
        // reported, and the exit code is 0
        Assert.Equal(0, exitCode);
        Assert.Equal(".yamllint.yaml\na.yaml\nsub/b.yml\n", sandbox.Output.ReplaceLineEndings("\n"));
    }

    /// <summary>
    ///     Test that the list option reports a missing path as a failure.
    /// </summary>
    [Fact]
    public void LintCommand_Run_ListFilesWithMissingPath_ReportsFailureAndExitsOne()
    {
        // Arrange: a path that does not exist
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);

        // Act: execute the operation being tested
        var exitCode = Lint("--list-files", "nope");

        // Assert: the failure is on stderr
        Assert.Equal(1, exitCode);
        Assert.Contains("nope", sandbox.Error);
    }

    /// <summary>
    ///     Test that a canceled run reports the cancellation as a failure instead of throwing.
    /// </summary>
    [Fact]
    public void LintCommand_Run_CanceledToken_ReportsCancellationAndExitsOne()
    {
        // Arrange: a file to lint and a token that is already canceled
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        using var context = Context.Create(["a.yaml"]);

        // Act: execute the operation being tested
        LintCommand.RunWithCancellation(context, cancellation.Token);

        // Assert: the message is on stderr and the run failed
        Assert.Equal(1, context.ExitCode);
        Assert.Contains("canceled", sandbox.Error);
    }

    /// <summary>
    ///     Test that silent mode hides the report but keeps the exit code and the log.
    /// </summary>
    [Fact]
    public void LintCommand_Run_SilentWithLog_HidesConsoleOutputAndLogsReport()
    {
        // Arrange: a file with a problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        var log = Path.Combine(sandbox.Root, "lint.log");

        // Act: execute the operation being tested
        var exitCode = Lint("--silent", "--log", log, "-f", "parsable", "a.yaml");

        // Assert: the console is empty, the exit code is 1, and the log has the report
        Assert.Equal(1, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
        Assert.Equal(string.Empty, sandbox.Error);
        Assert.Contains("a.yaml:2:11: [error] trailing spaces (trailing-spaces)", File.ReadAllText(log));
    }

    /// <summary>
    ///     Test that the fix option fixes the files that it names instead of only reporting their problems.
    /// </summary>
    [Fact]
    public void LintCommand_Run_FixOption_FixesFileInsteadOfOnlyReporting()
    {
        // Arrange: a file with a problem that a fix repairs
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("--fix", "a.yaml");

        // Assert: the file is fixed, and the output reports the fix and no problem
        Assert.Equal(0, exitCode);
        Assert.Equal(LintSandbox.CleanYaml, File.ReadAllText(path));
        Assert.Contains("a.yaml: fixed 1 problem (trailing-spaces 1)", sandbox.Output);
        Assert.DoesNotContain("(trailing-spaces)\n", sandbox.Output.ReplaceLineEndings("\n"));
    }

    /// <summary>
    ///     Test that a configuration error stops a fix run before any file is changed.
    /// </summary>
    [Fact]
    public void LintCommand_Run_FixOptionWithInvalidConfiguration_FixesNoFileAndExitsOne()
    {
        // Arrange: a configuration with a misspelled rule, and a file that a fix would change
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  trailing-space: enable\n");
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Lint("--fix", "a.yaml");

        // Assert: the error is reported, nothing was fixed, and the file is as it was
        Assert.Equal(1, exitCode);
        Assert.Contains("unknown rule \"trailing-space\"", sandbox.Error);
        Assert.Equal(string.Empty, sandbox.Output);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that a canceled fix run is reported as a canceled fix run, as a failure.
    /// </summary>
    [Fact]
    public void LintCommand_RunWithCancellation_CanceledFixRun_ReportsFixCancellationAndExitsOne()
    {
        // Arrange: a file with a problem and a token that is already canceled
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        using var context = Context.Create(["--fix", "a.yaml"]);

        // Act: execute the operation being tested
        LintCommand.RunWithCancellation(context, cancellation.Token);

        // Assert: the message names the fix run, the run failed, and the file is as it was
        Assert.Equal(1, context.ExitCode);
        Assert.Contains("The fix run was canceled.", sandbox.Error);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that a null context is rejected.
    /// </summary>
    [Fact]
    public void LintCommand_Run_NullContext_ThrowsArgumentNullException()
    {
        // Act & Assert: the context is required
        Assert.Throws<ArgumentNullException>(() => LintCommand.Run(null!));
    }
}
