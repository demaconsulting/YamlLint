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

using DemaConsulting.YamlLint.Verify.Cli;
using DemaConsulting.YamlLint.Verify.FixCheck;
using DemaConsulting.YamlLint.Verify.Python;

namespace DemaConsulting.YamlLint.Verify.Tests;

/// <summary>
///     Tests of <see cref="VerifyApplication"/> with the real library and fake Python and fixer services.
/// </summary>
public class VerifyApplicationTests
{
    /// <summary>
    ///     A valid document that has exactly one problem under the default configuration: no document start.
    /// </summary>
    private const string MissingStart = "key: value\n";

    /// <summary>
    ///     The problem that yamllint reports for <see cref="MissingStart"/>.
    /// </summary>
    private static readonly TheirProblem MissingStartProblem = new("a.yaml", 1, 1, "warning", "missing document start \"---\"", "document-start");

    /// <summary>
    ///     The result of one run.
    /// </summary>
    /// <param name="ExitCode">The exit code.</param>
    /// <param name="Output">The standard output.</param>
    /// <param name="Error">The standard error.</param>
    private sealed record Outcome(int ExitCode, string Output, string Error);

    /// <summary>
    ///     Runs the application.
    /// </summary>
    /// <param name="directory">The base directory.</param>
    /// <param name="services">The services.</param>
    /// <param name="args">The command line.</param>
    /// <returns>The outcome.</returns>
    private static async Task<Outcome> RunAsync(TemporaryDirectory directory, VerifyServices services, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = await VerifyApplication.RunAsync(VerifyOptions.Parse(args), output, error, directory.FullPath, services);
        return new Outcome(code, output.ToString(), error.ToString());
    }

    /// <summary>
    ///     Creates the services with fakes.
    /// </summary>
    /// <param name="theirs">The yamllint fake.</param>
    /// <param name="fixer">The fixer, or null for a fixer that changes nothing.</param>
    /// <param name="py">The PyYAML fake, or null for the default.</param>
    /// <returns>The services.</returns>
    private static VerifyServices Services(FakeTheirLinter? theirs = null, FakeFixer? fixer = null, FakePyYamlLoader? py = null) =>
        new(theirs ?? new FakeTheirLinter(), py ?? new FakePyYamlLoader(), fixer ?? new FakeFixer());

    /// <summary>
    ///     Validates that agreeing linters give exit code 0 and a summary.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_LintDiffAgreement_ExitsZero()
    {
        // Arrange: a file with one problem that both report
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);
        var theirs = new FakeTheirLinter();
        theirs.ByFileName["a.yaml"] = new TheirResult([MissingStartProblem], null, false);

        // Act: run lint-diff
        var outcome = await RunAsync(directory, Services(theirs), "lint-diff", ".", "--config", "default");

        // Assert: passed, with the match in the table
        Assert.Equal(VerifyApplication.Passed, outcome.ExitCode);
        Assert.Contains("Result: PASSED", outcome.Output, StringComparison.Ordinal);
        Assert.Contains("document-start", outcome.Output, StringComparison.Ordinal);
        Assert.Equal(["default"], theirs.ConfigsAsked);
    }

    /// <summary>
    ///     Validates that a difference gives exit code 1 and a report with the evidence.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_LintDiffDisagreement_ExitsOneAndWritesReport()
    {
        // Arrange: yamllint reports nothing for a file that has a problem
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);

        // Act: run lint-diff with a report
        var outcome = await RunAsync(directory, Services(), "lint-diff", ".", "--config", "default", "--report", "out/report.md");

        // Assert: failed, and the report names the file, line and rule
        Assert.Equal(VerifyApplication.Failed, outcome.ExitCode);
        Assert.Contains("FAILED", outcome.Output, StringComparison.Ordinal);
        var report = await File.ReadAllTextAsync(directory.PathOf("out/report.md"), TestContext.Current.CancellationToken);
        Assert.Contains("ours-only / document-start", report, StringComparison.Ordinal);
        Assert.Contains("a.yaml:1:1", report, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a suppression file turns a known difference into a pass.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_SuppressedDifference_ExitsZero()
    {
        // Arrange: a difference and a suppression file with a reason
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);
        directory.WriteFile("s.json", """{ "suppressions": [ { "kind": "ours-only", "rule": "document-start", "reason": "intended" } ] }""");

        // Act: run
        var outcome = await RunAsync(directory, Services(), "lint-diff", "a.yaml", "--config", "default", "--suppressions", "s.json");

        // Assert: passed, with the suppression counted
        Assert.Equal(VerifyApplication.Passed, outcome.ExitCode);
        Assert.Contains("1 suppressed", outcome.Output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the default suppression file is used when it exists.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_DefaultSuppressionFile_IsUsedWhenItExists()
    {
        // Arrange: a difference and the suppression file at the default place
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);
        directory.WriteFile(VerifyApplication.DefaultSuppressionsFile, """{ "suppressions": [ { "reason": "everything" } ] }""");

        // Act: run without naming the file
        var outcome = await RunAsync(directory, Services(), "lint-diff", "a.yaml", "--config", "default");

        // Assert: passed
        Assert.Equal(VerifyApplication.Passed, outcome.ExitCode);
    }

    /// <summary>
    ///     Validates that a named suppression file that does not exist is a setup error.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_MissingSuppressionFile_IsASetupError()
    {
        // Arrange: a file and a suppression file name that is not there
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);

        // Act: run
        var outcome = await RunAsync(directory, Services(), "lint-diff", "a.yaml", "--config", "default", "--suppressions", "none.json");

        // Assert: exit code 2 with the reason
        Assert.Equal(VerifyApplication.UsageError, outcome.ExitCode);
        Assert.Contains("does not exist", outcome.Error, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a crash of yamllint is a failure.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_YamllintCrash_ExitsOne()
    {
        // Arrange: yamllint crashes on the file
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);
        var theirs = new FakeTheirLinter();
        theirs.ByFileName["a.yaml"] = new TheirResult([], "yamllint crashed (exit code 3)", false);

        // Act: run
        var outcome = await RunAsync(directory, Services(theirs), "lint-diff", "a.yaml", "--config", "default");

        // Assert: failed with the crash listed
        Assert.Equal(VerifyApplication.Failed, outcome.ExitCode);
        Assert.Contains("theirs-crash", outcome.Output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that yamllint that cannot be run is a setup error.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_YamllintUnavailable_IsASetupError()
    {
        // Arrange: a yamllint that is not there
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);

        // Act: run
        var outcome = await RunAsync(directory, Services(new FakeTheirLinter { Available = false }), "lint-diff", "a.yaml", "--config", "default");

        // Assert: exit code 2 with the reason
        Assert.Equal(VerifyApplication.UsageError, outcome.ExitCode);
        Assert.Contains("fake yamllint is not available", outcome.Error, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a directory without YAML files is a setup error.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_NoYamlFiles_IsASetupError()
    {
        // Arrange: a directory with no YAML
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.txt", "x\n");

        // Act: run
        var outcome = await RunAsync(directory, Services(), "lint-diff", ".", "--config", "default");

        // Assert: exit code 2
        Assert.Equal(VerifyApplication.UsageError, outcome.ExitCode);
        Assert.Contains("No YAML files found", outcome.Error, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the default configurations need the repository configuration to exist.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_DefaultConfigsWithoutRepoConfig_IsASetupError()
    {
        // Arrange: no .yamllint.yaml in the base directory
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);

        // Act: run without --config
        var outcome = await RunAsync(directory, Services(), "lint-diff", "a.yaml");

        // Assert: exit code 2 that names the missing file
        Assert.Equal(VerifyApplication.UsageError, outcome.ExitCode);
        Assert.Contains(".yamllint.yaml", outcome.Error, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the report is never written over an input.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_ReportPathIsAnInput_IsASetupError()
    {
        // Arrange: a file that would also be the report
        using var directory = new TemporaryDirectory();
        var path = directory.WriteFile("a.yaml", MissingStart);

        // Act: run
        var outcome = await RunAsync(directory, Services(), "lint-diff", "a.yaml", "--config", "default", "--report", "a.yaml");

        // Assert: exit code 2 and the file is untouched
        Assert.Equal(VerifyApplication.UsageError, outcome.ExitCode);
        Assert.Equal(MissingStart, await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Validates that the maximum number of files limits the run.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_MaxFiles_LimitsTheRun()
    {
        // Arrange: ten files
        using var directory = new TemporaryDirectory();
        foreach (var i in Enumerable.Range(0, 10))
        {
            directory.WriteFile($"f{i}.yaml", "---\nkey: value\n");
        }

        // Act: run on three of them
        var outcome = await RunAsync(directory, Services(), "lint-diff", ".", "--config", "default", "--max-files", "3");

        // Assert: three files in the summary
        Assert.Equal(VerifyApplication.Passed, outcome.ExitCode);
        Assert.Contains(": 3 files x 1 configurations", outcome.Output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the help text is printed and the run succeeds.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_Help_PrintsUsage()
    {
        // Arrange and act: ask for help
        using var directory = new TemporaryDirectory();
        var outcome = await RunAsync(directory, Services(), "--help");

        // Assert: the usage and exit code 0
        Assert.Equal(VerifyApplication.Passed, outcome.ExitCode);
        Assert.Contains("Usage: dotnet run --project tools/YamlLint.Verify", outcome.Output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that fix-check stops with a setup error while the fixer is not available.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_FixCheckFixerUnavailable_IsASetupError()
    {
        // Arrange: a fixer that reports itself as unavailable
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);
        var services = new VerifyServices(new FakeTheirLinter(), new FakePyYamlLoader(), new FakeFixer { Available = false });

        // Act: run fix-check
        var outcome = await RunAsync(directory, services, "fix-check", "a.yaml", "--config", "default");

        // Assert: exit code 2 that gives the reason
        Assert.Equal(VerifyApplication.UsageError, outcome.ExitCode);
        Assert.Contains("the fake fixer is not available", outcome.Error, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that fix-check stops when PyYAML is not available.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_FixCheckPyYamlUnavailable_IsASetupError()
    {
        // Arrange: no PyYAML
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);

        // Act: run fix-check
        var outcome = await RunAsync(directory, Services(py: new FakePyYamlLoader { Available = false }), "fix-check", "a.yaml", "--config", "default");

        // Assert: exit code 2 with the reason
        Assert.Equal(VerifyApplication.UsageError, outcome.ExitCode);
        Assert.Contains("fake PyYAML is not available", outcome.Error, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a correct fixer passes fix-check.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_FixCheckCorrectFixer_ExitsZero()
    {
        // Arrange: a file that needs a document start, and a fixer that adds it
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);
        var fixer = new FakeFixer { Behavior = static text => new FixAttempt(text.StartsWith("---", StringComparison.Ordinal) ? text : "---\n" + text) };

        // Act: run fix-check
        var outcome = await RunAsync(directory, Services(fixer: fixer), "fix-check", "a.yaml", "--config", "default");

        // Assert: passed
        Assert.Equal(VerifyApplication.Passed, outcome.ExitCode);
        Assert.Contains("1 fixed correctly", outcome.Output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a fixer that leaves a problem fails fix-check.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_FixCheckFixerLeavesProblem_ExitsOne()
    {
        // Arrange: the identity fixer on a file with a problem
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", MissingStart);

        // Act: run fix-check
        var outcome = await RunAsync(directory, Services(), "fix-check", "a.yaml", "--config", "default");

        // Assert: failed, not lint clean
        Assert.Equal(VerifyApplication.Failed, outcome.ExitCode);
        Assert.Contains("not-lint-clean", outcome.Output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a file that is not UTF-8 is a failure of fix-check, not a crash of the verifier.
    /// </summary>
    [Fact]
    public async Task VerifyApplication_RunAsync_FixCheckUnreadableFile_ExitsOne()
    {
        // Arrange: a file with invalid UTF-8
        using var directory = new TemporaryDirectory();
        directory.WriteBytes("a.yaml", [0x61, 0x3A, 0x20, 0xC3, 0x28, 0x0A]);

        // Act: run fix-check
        var outcome = await RunAsync(directory, Services(), "fix-check", "a.yaml", "--config", "default");

        // Assert: reported as unreadable
        Assert.Equal(VerifyApplication.Failed, outcome.ExitCode);
        Assert.Contains("unreadable", outcome.Output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the services of a real run use the adapter that the options name.
    /// </summary>
    [Fact]
    public void VerifyServices_Create_FixerOption_SelectsTheAdapter()
    {
        // Arrange and act: create the services for both fixers
        var library = VerifyServices.Create(VerifyOptions.Parse(["fix-check", "x"]));
        var identity = VerifyServices.Create(VerifyOptions.Parse(["fix-check", "x", "--fixer", "identity"]));

        // Assert: both adapters are available
        Assert.IsType<YamlFixerAdapter>(library.Fixer);
        Assert.True(library.Fixer.IsAvailable(out var reason));
        Assert.Equal(string.Empty, reason);
        Assert.IsType<IdentityFixAdapter>(identity.Fixer);
        Assert.True(identity.Fixer.IsAvailable(out _));
    }

    /// <summary>
    ///     Validates that the adapter of the library fixer returns the text that the fix engine produces.
    /// </summary>
    [Fact]
    public void YamlFixerAdapter_Fix_TextWithProblems_ReturnsTheFixedText()
    {
        // Arrange: the adapter, and a text that needs a document start and has trailing spaces
        var adapter = new YamlFixerAdapter();

        // Act: fix it with the default settings
        var attempt = adapter.Fix("a: 1  \n", "a.yaml", YamlLint.Configuration.YamlLintSettings.Default);

        // Assert: the fix engine added the marker and removed the spaces, and nothing was refused
        Assert.Equal("---\na: 1\n", attempt.Text);
        Assert.Null(attempt.RefusedReason);
    }

    /// <summary>
    ///     Validates that the adapter of the library fixer rejects null arguments.
    /// </summary>
    [Fact]
    public void YamlFixerAdapter_Fix_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange: the adapter
        var adapter = new YamlFixerAdapter();

        // Act and assert: each null argument is rejected
        Assert.Throws<ArgumentNullException>(() => adapter.Fix(null!, "a.yaml", YamlLint.Configuration.YamlLintSettings.Default));
        Assert.Throws<ArgumentNullException>(() => adapter.Fix("a: 1\n", null!, YamlLint.Configuration.YamlLintSettings.Default));
        Assert.Throws<ArgumentNullException>(() => adapter.Fix("a: 1\n", "a.yaml", null!));
    }
}
