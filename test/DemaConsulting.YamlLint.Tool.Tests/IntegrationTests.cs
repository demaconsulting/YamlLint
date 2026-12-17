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
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Testing;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tool.Cli;
using DemaConsulting.YamlLint.Tool.Tests.TestSupport;
using DemaConsulting.YamlLint.Tool.Utilities;

namespace DemaConsulting.YamlLint.Tool.Tests;

/// <summary>
///     System-level integration tests that run the YamlLint Tool application via dotnet.
/// </summary>
[Collection("Sequential")]
public class IntegrationTests
{
    private readonly string _dllPath;

    /// <summary>
    ///     Initialize test by locating the YamlLint Tool DLL.
    /// </summary>
    public IntegrationTests()
    {
        // The DLL should be in the same directory as the test assembly
        // because the test project references the main project
        var baseDir = AppContext.BaseDirectory;
        _dllPath = PathHelpers.SafePathCombine(baseDir, "DemaConsulting.YamlLint.Tool.dll");

        Assert.True(File.Exists(_dllPath), $"Could not find YamlLint DLL at {_dllPath}");
    }

    /// <summary>
    ///     Test that the help flag lists the fix options.
    /// </summary>
    [Fact]
    public void YamlLintTool_HelpFlag_Provided_ListsFixOptions()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with help flag
        var exitCode = Runner.Run(out var output, "dotnet", _dllPath, "--help");

        // Assert: the options are in the usage text
        Assert.Equal(0, exitCode);
        Assert.Contains("--fix", output);
        Assert.Contains("--unsafe-fixes", output);
        Assert.Contains("--dry-run", output);
    }

    /// <summary>
    ///     Test that the fix option rewrites a file in a separate process, and the file then lints clean.
    /// </summary>
    [Fact]
    public void YamlLintTool_Fix_FileWithProblems_FixesFileAndLintsCleanAfterwards()
    {
        // Arrange: a temporary directory with a configuration and a file with a fixable problem
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-fix-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, ".yamllint.yaml"), "extends: default\n");
            var file = Path.Combine(directory, "a.yaml");
            File.WriteAllText(file, LintSandbox.TrailingSpacesYaml);

            // Act: fix the file, then lint it
            var fixExitCode = Runner.RunInDirectory(out var fixOutput, directory, "dotnet", _dllPath, "--fix", "a.yaml");
            var lintExitCode = Runner.RunInDirectory(out var lintOutput, directory, "dotnet", _dllPath, "a.yaml");

            // Assert: the fix reports and rewrites the file, and the lint is clean
            Assert.Equal(0, fixExitCode);
            Assert.Contains("a.yaml: fixed 1 problem (trailing-spaces 1)", fixOutput);
            Assert.Contains("Fixed 1 problem in 1 file.", fixOutput);
            Assert.Equal(LintSandbox.CleanYaml, File.ReadAllText(file));
            Assert.Equal(0, lintExitCode);
            Assert.Equal(string.Empty, lintOutput);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    ///     Test that a dry run in a separate process prints the diff, leaves the file, and exits 1.
    /// </summary>
    [Fact]
    public void YamlLintTool_FixDryRun_FileWithProblems_ShowsDiffAndLeavesFile()
    {
        // Arrange: a temporary directory with a configuration and a file with a fixable problem
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-dry-run-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, ".yamllint.yaml"), "extends: default\n");
            var file = Path.Combine(directory, "a.yaml");
            File.WriteAllText(file, LintSandbox.TrailingSpacesYaml);

            // Act: run the fix as a dry run
            var exitCode = Runner.RunInDirectory(
                out var output, directory, "dotnet", _dllPath, "--fix", "--dry-run", "a.yaml");

            // Assert: the change is shown, nothing is written, and the exit code says that a change is pending
            Assert.Equal(1, exitCode);
            Assert.Contains("a.yaml: would fix 1 problem (trailing-spaces 1)", output);
            Assert.Contains("+key: value", output.ReplaceLineEndings("\n"));
            Assert.Contains("Would fix 1 problem in 1 file.", output);
            Assert.Equal(LintSandbox.TrailingSpacesYaml, File.ReadAllText(file));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    ///     Test that in a separate process a plain fix leaves the problems that only unsafe fixes repair, names the
    ///     option, and that the option applies them.
    /// </summary>
    [Fact]
    public void YamlLintTool_FixUnsafeFixes_UnsafeProblems_AreFixedOnlyWithTheOption()
    {
        // Arrange: a temporary directory with a file that has a truthy word and keys out of order
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-unsafe-").FullName;
        try
        {
            File.WriteAllText(
                Path.Combine(directory, ".yamllint.yaml"),
                "extends: default\nrules:\n  key-ordering: enable\n");
            var file = Path.Combine(directory, "a.yaml");
            const string text = "---\nb: yes\na: 1\n";
            File.WriteAllText(file, text);

            // Act: fix without and with the unsafe fixes
            var plainExit = Runner.RunInDirectory(out var plain, directory, "dotnet", _dllPath, "--fix", "a.yaml");
            var plainText = File.ReadAllText(file);
            var unsafeExit = Runner.RunInDirectory(out var withUnsafe, directory, "dotnet", _dllPath, "--fix", "--unsafe-fixes", "a.yaml");

            // Assert: the plain run leaves the file and names the option; the unsafe run rewrites the value and sorts the keys
            Assert.Equal(1, plainExit);
            Assert.Equal(text, plainText);
            Assert.Contains("2 problems can also be fixed with --unsafe-fixes", plain);
            Assert.Equal(0, unsafeExit);
            Assert.Equal("---\na: 1\nb: true\n", File.ReadAllText(file));
            Assert.Contains("fixed 2 problems (key-ordering 1, truthy 1)", withUnsafe);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    ///     Test that in a separate process the option without fix is a usage error.
    /// </summary>
    [Fact]
    public void YamlLintTool_UnsafeFixes_WithoutFix_ReportsErrorAndExitsOne()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the option alone
        var exitCode = Runner.Run(out var output, "dotnet", _dllPath, "--unsafe-fixes", ".");

        // Assert: the usage error names both options
        Assert.Equal(1, exitCode);
        Assert.Contains("--unsafe-fixes can only be used together with --fix", output);
    }

    /// <summary>
    ///     Test that in a separate process the repeated key of issue 19 is left alone with and without the unsafe
    ///     fixes, is still reported, and fails the run.
    /// </summary>
    /// <param name="unsafeFixes">Whether the unsafe fixes are enabled.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void YamlLintTool_Fix_RepeatedKey_IsLeftAndReportedAndExitsOne(bool unsafeFixes)
    {
        // Arrange: a temporary directory with the file of the issue
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-repeated-key-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, ".yamllint.yaml"), "extends: default\n");
            var file = Path.Combine(directory, "a.yaml");
            const string text = "---\ntools:\n  - name: one\nother: 1\ntools:\n  - name: two\n";
            File.WriteAllText(file, text);

            // Act: fix
            var exitCode = unsafeFixes
                ? Runner.RunInDirectory(out var output, directory, "dotnet", _dllPath, "--fix", "--unsafe-fixes", "a.yaml")
                : Runner.RunInDirectory(out output, directory, "dotnet", _dllPath, "--fix", "a.yaml");

            // Assert: the file is unchanged, the problem is reported, and the exit code is 1
            Assert.Equal(1, exitCode);
            Assert.Equal(text, File.ReadAllText(file));
            Assert.Contains("duplication of key \"tools\" in mapping  (key-duplicates)", output);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    ///     Test that in a separate process a literal block scalar keeps its style when the fixers meet whitespace and
    ///     blank lines that are part of its value: they are reported as not fixed, the whitespace that is not part of
    ///     the value is fixed, a second run changes nothing, and the run exits with 1 because the problems remain.
    /// </summary>
    [Fact]
    public void YamlLintTool_Fix_BlockScalar_IsKeptAndReported()
    {
        // Arrange: a temporary directory with a literal block with spaces on its header, on a line of text, and with
        // blank lines inside it, followed by a key with a trailing space
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-block-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, ".yamllint.yaml"), "extends: default\n");
            var file = Path.Combine(directory, "a.yaml");
            File.WriteAllText(file, "---\nscript: |  \n  one  \n\n\n\n  two\nafter: 1 \n");

            // Act: fix, and fix again
            var exitCode = Runner.RunInDirectory(out var output, directory, "dotnet", _dllPath, "--fix", "a.yaml");
            var fixedText = File.ReadAllText(file);
            var secondExitCode = Runner.RunInDirectory(out var secondOutput, directory, "dotnet", _dllPath, "--fix", "a.yaml");

            // Assert: the refusals are reported with their reason, the block is a literal block with its lines, and the
            // spaces that are not part of the value are gone
            Assert.Equal(1, exitCode);
            Assert.Contains("not fixed (trailing-spaces): ", output);
            Assert.Contains("not fixed (empty-lines): ", output);
            Assert.Equal("---\nscript: |\n  one  \n\n\n\n  two\nafter: 1\n", fixedText);
            Assert.DoesNotContain("\\n", fixedText);
            Assert.DoesNotContain("\"", fixedText);

            // Assert: the second run changes nothing and reports the same problems
            Assert.Equal(1, secondExitCode);
            Assert.Equal(fixedText, File.ReadAllText(file));
            Assert.Contains("not fixed (empty-lines): ", secondOutput);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    ///     Test that a problem that no fix repairs still fails a fix run in a separate process.
    /// </summary>
    [Fact]
    public void YamlLintTool_Fix_RemainingError_ReportsItAndExitsOne()
    {
        // Arrange: a temporary directory with a file whose anchor is too long to wrap
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-fix-rest-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, ".yamllint.yaml"), "extends: default\n");
            File.WriteAllText(Path.Combine(directory, "a.yaml"), "---\nother: &" + new string('a', 96) + " 1\n");

            // Act: run the fix
            var exitCode = Runner.RunInDirectory(out var output, directory, "dotnet", _dllPath, "--fix", "a.yaml");

            // Assert: the remaining problem is reported, and nothing was fixed
            Assert.Equal(1, exitCode);
            Assert.Contains("(line-length)", output);
            Assert.DoesNotContain("Fixed", output);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    ///     Test that a dry run without fix is a usage error in a separate process.
    /// </summary>
    [Fact]
    public void YamlLintTool_DryRun_WithoutFix_ReportsErrorAndExitsOne()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with --dry-run alone
        var exitCode = Runner.Run(out var output, "dotnet", _dllPath, "--dry-run");

        // Assert: the error names the options
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: --dry-run can only be used together with --fix", output);
    }

    /// <summary>
    ///     Test that fixing and listing files are exclusive in a separate process.
    /// </summary>
    [Fact]
    public void YamlLintTool_Fix_WithListFiles_ReportsErrorAndExitsOne()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with --fix and --list-files
        var exitCode = Runner.Run(out var output, "dotnet", _dllPath, "--fix", "--list-files");

        // Assert: the error names the options
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: --fix and --list-files cannot be used together", output);
    }

    /// <summary>
    ///     Test that the JSON report of a fix run has the fix object.
    /// </summary>
    [Fact]
    public void YamlLintTool_FixJson_FileWithProblems_ReportsFixObject()
    {
        // Arrange: a file with a fixable problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool in the sandbox with the fix and the JSON format
        var exitCode = Program.Main(["--fix", "--dry-run", "-f", "json", "a.yaml"]);

        // Assert: the dry run is reported with its diff
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var fix = document.RootElement.GetProperty("fix");
        Assert.True(fix.GetProperty("dryRun").GetBoolean());
        Assert.Equal(1, fix.GetProperty("filesChanged").GetInt32());
        Assert.Contains("+key: value", fix.GetProperty("files")[0].GetProperty("diff").GetString());
    }

    /// <summary>
    ///     Test that a file with a syntax error is not changed by a fix run in a separate process.
    /// </summary>
    [Fact]
    public void YamlLintTool_Fix_SyntaxError_LeavesFileAndExitsOne()
    {
        // Arrange: a temporary directory with a file that has a syntax error and a trailing space
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-fix-syntax-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, ".yamllint.yaml"), "extends: default\n");
            var file = Path.Combine(directory, "a.yaml");
            const string text = "---\nkey: [unclosed   \n";
            File.WriteAllText(file, text);

            // Act: run the fix
            var exitCode = Runner.RunInDirectory(out var output, directory, "dotnet", _dllPath, "--fix", "a.yaml");

            // Assert: the syntax error is reported, and the file is as it was
            Assert.Equal(1, exitCode);
            Assert.Contains("(syntax)", output);
            Assert.Equal(text, File.ReadAllText(file));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    ///     Test that a missing path is a failure that does not stop the other paths from being fixed.
    /// </summary>
    [Fact]
    public void YamlLintTool_Fix_MissingPath_ReportsFailureAndFixesOtherPaths()
    {
        // Arrange: a file with a problem, and a path that does not exist, in that order
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool with the fix on the missing path and then on the file
        var exitCode = Program.Main(["--fix", "missing.yaml", "a.yaml"]);

        // Assert: the failure is on stderr, the other file is fixed, and the exit code is 1
        Assert.Equal(1, exitCode);
        Assert.Contains("missing.yaml", sandbox.Error);
        Assert.Equal(LintSandbox.CleanYaml, File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that a refused fix is a note on stderr and does not change the exit code by itself.
    /// </summary>
    [Fact]
    public void YamlLintTool_Fix_RefusedFix_ReportsNoteAndKeepsExitCode()
    {
        // Arrange: two documents, where the forbidden marker between them cannot be removed
        using var sandbox = new LintSandbox();
        var path = sandbox.Write("a.yaml", "a: 1\n---\nb: 2\n");

        // Act: run the tool with the fix and a configuration that forbids the document start marker
        var exitCode = Program.Main(
            ["--fix", "-d", "{extends: default, rules: {document-start: {present: false}}}", "a.yaml"]);

        // Assert: the note names the position and the rule, the warning that remains does not fail the run
        Assert.Equal(0, exitCode);
        Assert.Contains("a.yaml:2:1: not fixed (document-start):", sandbox.Error);
        Assert.Equal("a: 1\n---\nb: 2\n", File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that the JSON report states for each problem whether the fix option repairs it.
    /// </summary>
    [Fact]
    public void YamlLintTool_FixJson_Problems_StateFixablePerProblem()
    {
        // Arrange: a file with a problem that a fix repairs and one that it does not
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", "---\nkey: value\u0020\nother: &" + new string('a', 96) + " 1\n");

        // Act: lint the file with the JSON format, without the fix option
        var exitCode = Program.Main(["-f", "json", "a.yaml"]);

        // Assert: the trailing spaces are fixable and the long anchor is not
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var fixable = document.RootElement.GetProperty("problems").EnumerateArray()
            .ToDictionary(
                problem => problem.GetProperty("rule").GetString()!,
                problem => problem.GetProperty("fixable").GetBoolean());
        Assert.Equal(2, fixable.Count);
        Assert.True(fixable["trailing-spaces"]);
        Assert.False(fixable["line-length"]);
    }

    /// <summary>
    ///     Test that a canceled fix run is reported as a failure with exit code 1, through the dispatch of the program.
    /// </summary>
    /// <remarks>
    ///     A process cannot be sent Ctrl+C portably, so the cancellation request of the console handler is
    ///     raised through the program's own handler logic and the program is run in-process.
    /// </remarks>
    [Fact]
    public void YamlLintTool_FixCancellation_CanceledRun_ReportsFailureAndExitsOne()
    {
        // Arrange: a file with a problem, and the cancellation request that Ctrl+C makes
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        using var context = Context.Create(["--fix", "a.yaml"]);
        using var cancellation = new CancellationTokenSource();
        Program.RequestCancellation(cancellation, _ => { });

        // Act: run the program with the canceled token
        Program.RunWithCancellation(context, cancellation.Token);

        // Assert: the cancellation is reported, the run failed, and the file is as it was
        Assert.Equal(1, context.ExitCode);
        Assert.Contains("canceled", sandbox.Error);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, File.ReadAllText(path));
    }

    /// <summary>
    ///     Test that the fixing topic of the help explains the fix options and leads to its child topics.
    /// </summary>
    [Fact]
    public void YamlLintTool_HelpTopics_FixingTopic_ExplainsFixAndLeadsToChildTopics()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: ask for the fixing topic and for one of its child topics
        var exitCode = Runner.Run(out var output, "dotnet", _dllPath, "help", "fixing");
        var childExitCode = Runner.Run(out var childOutput, "dotnet", _dllPath, "help", "fixing/json");

        // Assert: the topic names the options and its child topics, and the child topic is printed
        Assert.Equal(0, exitCode);
        Assert.Contains("--fix", output);
        Assert.Contains("--dry-run", output);
        Assert.Contains("yamllint help fixing rules", output);
        Assert.Contains("yamllint help fixing long-lines", output);
        Assert.Contains("yamllint help fixing json", output);
        Assert.Equal(0, childExitCode);
        Assert.Contains("fixable", childOutput);
    }

    /// <summary>
    ///     Test that the card of a rule states whether the fix option repairs the problems of the rule.
    /// </summary>
    /// <param name="rule">The rule, or <c>syntax</c>.</param>
    /// <param name="fixable">The word that the card uses.</param>
    [Theory]
    [InlineData("new-lines", "yes")]
    [InlineData("empty-lines", "partial")]
    [InlineData("new-line-at-end-of-file", "partial")]
    [InlineData("trailing-spaces", "partial")]
    [InlineData("line-length", "partial")]
    [InlineData("truthy", "unsafe")]
    [InlineData("octal-values", "unsafe")]
    [InlineData("float-values", "unsafe")]
    [InlineData("key-ordering", "unsafe")]
    [InlineData("key-duplicates", "no")]
    [InlineData("syntax", "no")]
    public void YamlLintTool_RuleHelp_RuleCard_StatesFixability(string rule, string fixable)
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: ask for the card of the rule
        var exitCode = Runner.Run(out var output, "dotnet", _dllPath, "help", rule);

        // Assert: the card has the line that states the fixability
        Assert.Equal(0, exitCode);
        Assert.Contains($"Fixable: {fixable}.", output);
    }

    /// <summary>
    ///     Test that version flag outputs version information.
    /// </summary>
    [Fact]
    public void YamlLintTool_VersionFlag_Provided_OutputsVersion()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with version flag
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--version");

        // Assert: version string is printed; no banner or errors
        Assert.Equal(0, exitCode);
        Assert.Matches(@"\d+\.\d+\.\d+", output);
        Assert.DoesNotContain("Error", output);
        Assert.DoesNotContain("Copyright", output);
    }

    /// <summary>
    ///     Test that help flag outputs usage information.
    /// </summary>
    [Fact]
    public void YamlLintTool_HelpFlag_Provided_OutputsUsageInformation()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with help flag
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--help");

        // Assert: usage text contains required sections and key flags
        Assert.Equal(0, exitCode);
        Assert.Contains("Usage:", output);
        Assert.Contains("Options:", output);
        Assert.Contains("--version", output);
        Assert.Contains("--help", output);
    }

    /// <summary>
    ///     Test that no arguments lints the current directory and prints no banner.
    /// </summary>
    [Fact]
    public void YamlLintTool_NoArguments_Invoked_LintsWithoutBanner()
    {
        // Arrange: a temporary directory with a configuration and a file that has a problem
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-run-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, ".yamllint.yaml"), "extends: default\n");
            File.WriteAllText(Path.Combine(directory, "a.yaml"), LintSandbox.TrailingSpacesYaml);

            // Act: run the tool without arguments in that directory
            var exitCode = Runner.RunInDirectory(out var output, directory, "dotnet", _dllPath);

            // Assert: the problem is reported without a banner, and the exit code is 1
            Assert.Equal(1, exitCode);
            Assert.Contains("a.yaml", output);
            Assert.Contains("(trailing-spaces)", output);
            Assert.DoesNotContain("YamlLint Tool version", output);
            Assert.DoesNotContain("Copyright", output);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    ///     Test that a file with a problem is reported and makes the exit code 1.
    /// </summary>
    [Fact]
    public void YamlLintTool_LintFile_WithProblem_ReportsAndExitsOne()
    {
        // Arrange: a file with trailing spaces
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool on the file
        var exitCode = Program.Main(["a.yaml"]);

        // Assert: file, position, message, and rule are reported
        Assert.Equal(1, exitCode);
        Assert.Contains("a.yaml", sandbox.Output);
        Assert.Contains("2:11", sandbox.Output);
        Assert.Contains("trailing spaces", sandbox.Output);
        Assert.Contains("(trailing-spaces)", sandbox.Output);
    }

    /// <summary>
    ///     Test that a clean file exits 0 without output.
    /// </summary>
    [Fact]
    public void YamlLintTool_LintFile_Clean_ExitsZero()
    {
        // Arrange: a file without problems
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);

        // Act: run the tool on the file
        var exitCode = Program.Main(["a.yaml"]);

        // Assert: success and no output
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that without arguments the current directory is linted with the configuration found there.
    /// </summary>
    [Fact]
    public void YamlLintTool_LintDirectory_NoArguments_UsesCurrentDirectoryAndDiscoveredConfig()
    {
        // Arrange: a configuration that ignores one of two bad files
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nignore: |\n  generated/\n");
        sandbox.Write("src/a.yaml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("generated/b.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool without arguments
        var exitCode = Program.Main([]);

        // Assert: only the file that is not ignored is reported
        Assert.Equal(1, exitCode);
        Assert.Contains("src/a.yaml", sandbox.Output);
        Assert.DoesNotContain("generated", sandbox.Output);
    }

    /// <summary>
    ///     Test that the configuration data option overrides the discovered configuration.
    /// </summary>
    [Fact]
    public void YamlLintTool_ConfigData_Provided_OverridesDiscoveredConfig()
    {
        // Arrange: a discovered configuration that reports the problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool with inline configuration that disables the rule
        var exitCode = Program.Main(["-d", "{extends: default, rules: {trailing-spaces: disable}}", "a.yaml"]);

        // Assert: the inline configuration was used
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that a configuration error is reported with file, line, and column and exits 1.
    /// </summary>
    [Fact]
    public void YamlLintTool_ConfigError_ReportsFileLineColumnAndExitsOne()
    {
        // Arrange: a configuration with an unknown rule on line 3
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  trailing-space: enable\n");
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);

        // Act: run the tool
        var exitCode = Program.Main(["a.yaml"]);

        // Assert: the error is on stderr with its position, and nothing was linted
        Assert.Equal(1, exitCode);
        Assert.Matches(@"\.yamllint\.yaml\(3,3\): error: unknown rule", sandbox.Error);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that the parsable format emits one line per problem.
    /// </summary>
    [Fact]
    public void YamlLintTool_Format_Parsable_EmitsExpectedShape()
    {
        // Arrange: a file with trailing spaces
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool with the parsable format
        var exitCode = Program.Main(["--format", "parsable", "a.yaml"]);

        // Assert: exactly one parsable line
        Assert.Equal(1, exitCode);
        Assert.Equal("a.yaml:2:11: [error] trailing spaces (trailing-spaces)\n", sandbox.Output.ReplaceLineEndings("\n"));
    }

    /// <summary>
    ///     Test that the GitHub format emits a workflow command per problem.
    /// </summary>
    [Fact]
    public void YamlLintTool_Format_GitHub_EmitsExpectedShape()
    {
        // Arrange: a file with trailing spaces
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool with the GitHub format
        var exitCode = Program.Main(["-f", "github", "a.yaml"]);

        // Assert: one annotation with file, line, column, and title
        Assert.Equal(1, exitCode);
        Assert.Equal(
            "::error file=a.yaml,line=2,col=11,title=trailing-spaces::trailing spaces (trailing-spaces)\n",
            sandbox.Output.ReplaceLineEndings("\n"));
    }

    /// <summary>
    ///     Test that a run in a separate process reports annotations by default under GitHub Actions and the standard
    ///     report elsewhere, and that an explicit format overrides both.
    /// </summary>
    [Fact]
    public void YamlLintTool_Format_DefaultUnderGitHubActions_IsGitHubAnnotations()
    {
        // Arrange: a directory with a configuration and a file with trailing spaces
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-auto-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, ".yamllint.yaml"), "extends: default\n");
            File.WriteAllText(Path.Combine(directory, "a.yaml"), LintSandbox.TrailingSpacesYaml);
            var onActions = new Dictionary<string, string> { ["GITHUB_ACTIONS"] = "true" };
            var offActions = new Dictionary<string, string> { ["GITHUB_ACTIONS"] = "false" };

            // Act: run with no format under GitHub Actions, with auto elsewhere, and with standard under GitHub Actions
            Runner.RunWithEnvironment(out var annotated, directory, onActions, "dotnet", _dllPath, "a.yaml");
            Runner.RunWithEnvironment(out var plain, directory, offActions, "dotnet", _dllPath, "-f", "auto", "a.yaml");
            Runner.RunWithEnvironment(out var explicitStandard, directory, onActions, "dotnet", _dllPath, "-f", "standard", "a.yaml");

            // Assert: annotations, the standard report, and the standard report
            Assert.Contains("::error file=a.yaml,line=2,col=11,title=trailing-spaces::", annotated);
            Assert.Contains("1 problem: 1 error, 0 warnings in 1 file", plain);
            Assert.DoesNotContain("::error", plain);
            Assert.Contains("1 problem: 1 error, 0 warnings in 1 file", explicitStandard);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    ///     Test that the JSON format emits one object with the problems and a help command per problem.
    /// </summary>
    [Fact]
    public void YamlLintTool_Format_Json_EmitsExpectedShape()
    {
        // Arrange: a file with trailing spaces
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool with the JSON format
        var exitCode = Program.Main(["-f", "json", "a.yaml"]);

        // Assert: the output parses and describes the problem
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var problem = document.RootElement.GetProperty("problems")[0];
        Assert.Equal("a.yaml", problem.GetProperty("file").GetString());
        Assert.Equal(2, problem.GetProperty("line").GetInt32());
        Assert.Equal(11, problem.GetProperty("column").GetInt32());
        Assert.Equal("trailing-spaces", problem.GetProperty("rule").GetString());
        Assert.Equal("yamllint help trailing-spaces", problem.GetProperty("helpCommand").GetString());
        Assert.Equal(1, document.RootElement.GetProperty("summary").GetProperty("errors").GetInt32());
    }

    /// <summary>
    ///     Test that warnings alone exit 2 in strict mode.
    /// </summary>
    [Fact]
    public void YamlLintTool_Strict_WarningsOnly_ExitsTwo()
    {
        // Arrange: a configuration that makes long lines warnings, and a long line
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  line-length:\n    level: warning\n");
        sandbox.Write("a.yaml", LintSandbox.LongLineYaml);

        // Act: run the tool without and with strict mode
        var lenient = Program.Main(["a.yaml"]);
        var strict = Program.Main(["--strict", "a.yaml"]);

        // Assert: exit code 0 without strict mode, 2 with it
        Assert.Equal(0, lenient);
        Assert.Equal(2, strict);
    }

    /// <summary>
    ///     Test that no-warnings hides the warnings.
    /// </summary>
    [Fact]
    public void YamlLintTool_NoWarnings_Provided_HidesWarnings()
    {
        // Arrange: a configuration that makes long lines warnings, and a long line
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  line-length:\n    level: warning\n");
        sandbox.Write("a.yaml", LintSandbox.LongLineYaml);

        // Act: run the tool with no-warnings and strict mode
        var exitCode = Program.Main(["--no-warnings", "--strict", "a.yaml"]);

        // Assert: nothing is reported and strict mode does not fail the run
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that the list option prints the files that would be linted.
    /// </summary>
    [Fact]
    public void YamlLintTool_ListFiles_Provided_PrintsSelectedFiles()
    {
        // Arrange: two YAML files and a text file
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("sub/b.yml", LintSandbox.CleanYaml);
        sandbox.Write("notes.txt", LintSandbox.CleanYaml);

        // Act: run the tool with the list option
        var exitCode = Program.Main(["--list-files"]);

        // Assert: the YAML files are listed (including the configuration file, which matches yaml-files)
        Assert.Equal(0, exitCode);
        Assert.Equal(".yamllint.yaml\na.yaml\nsub/b.yml\n", sandbox.Output.ReplaceLineEndings("\n"));
    }

    /// <summary>
    ///     Test that the standard output points at the help of every reported rule.
    /// </summary>
    [Fact]
    public void YamlLintTool_Lint_Problems_StandardOutputPointsToRuleHelp()
    {
        // Arrange: a file with two kinds of problems
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", "key: value\u0020\n" + LintSandbox.LongLineYaml);

        // Act: run the tool on the file
        var exitCode = Program.Main(["a.yaml"]);

        // Assert: one help command per reported rule, and the pointer to all topics
        Assert.Equal(1, exitCode);
        Assert.Contains("yamllint help line-length", sandbox.Output);
        Assert.Contains("yamllint help trailing-spaces", sandbox.Output);
        Assert.Contains($"{HelpCommand.ToolName} help", sandbox.Output);
    }

    /// <summary>
    ///     Test that every rule id that a lint run reports, and the syntax problem, has a help topic, and that
    ///     the help command named in the JSON report prints it.
    /// </summary>
    [Fact]
    public void YamlLintTool_RuleHelp_ReportedRuleId_HasHelpTopic()
    {
        // Arrange: a file that triggers every reportable problem: a syntax error, a missing document start,
        // a nested key that is indented too far, trailing spaces, three blank lines, a long line, spaces around a
        // colon, a comma, and a hyphen, spaces
        // inside braces and brackets, a close comment without a starting space, a comment that is indented like
        // neither entry, a truthy word, an octal number, an infinite value, an empty value, an undeclared alias, a
        // repeated key, an unquoted string, and a key out of order, and no final line feed or document end, with the
        // line break rule set to Windows line breaks and the document end, octal, empty, float, key ordering, and
        // quoted strings rules turned on
        using var sandbox = new LintSandbox();
        const string configuration =
            "{extends: default, rules: {new-lines: {type: dos}, document-end: enable, octal-values: enable, empty-values: enable, float-values: {forbid-inf: true}, key-ordering: enable, quoted-strings: enable}}";
        var longLine = "d: " + string.Join(' ', Enumerable.Repeat("word", 25));
        sandbox.Write(
            "all.yaml",
            "x: *u\nx: v\nw: 1\na  :\n  b:\n     bb: 1\u0020\u0020\n c: 2\n\n\n\nf: [x,  y]\ng:\n  -   x\nh: { z: 1}\ni: [ w]\nj: 1 #c\n # k\nl: yes\nm: 010\nn: .inf\no:\n" + longLine);

        // Act: lint with the JSON format, then ask for the help topic of each reported rule
        var exitCode = Program.Main(["-f", "json", "-d", configuration, "all.yaml"]);
        using var document = JsonDocument.Parse(sandbox.Output);
        var problems = document.RootElement.GetProperty("problems").EnumerateArray().ToList();
        var helps = problems
            .Select(problem => (
                Rule: problem.GetProperty("rule").GetString()!,
                Command: problem.GetProperty("helpCommand").GetString()!))
            .DistinctBy(entry => entry.Rule)
            .ToList();
        var results = helps.Select(entry =>
        {
            var arguments = entry.Command.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1);
            var helpExitCode = Runner.Run(out var helpOutput, "dotnet", [_dllPath, .. arguments]);
            return (entry.Rule, entry.Command, ExitCode: helpExitCode, Output: helpOutput);
        }).ToList();

        // Assert: every reportable id was reported, and each command prints the card of exactly that rule
        Assert.Equal(1, exitCode);
        var syntaxMessage = problems
            .Single(problem => problem.GetProperty("rule").GetString() == "syntax")
            .GetProperty("message").GetString();
        Assert.Equal("syntax error: while parsing a block mapping, did not find expected key", syntaxMessage);
        Assert.Equal(
            RuleCatalog.ImplementedRuleIds.Append("syntax").Order(StringComparer.Ordinal),
            helps.Select(entry => entry.Rule).Order(StringComparer.Ordinal));
        Assert.All(results, result =>
        {
            Assert.Equal($"{HelpCommand.ToolName} help {result.Rule}", result.Command);
            Assert.Equal(0, result.ExitCode);
            Assert.Contains("How to fix", result.Output);
        });
    }

    /// <summary>
    ///     Test that validate flag runs self-validation and outputs summary.
    /// </summary>
    [Fact]
    public void YamlLintTool_ValidateFlag_Provided_RunsValidation()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with validate flag
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--validate");

        // Assert: validation summary is present; exit code is success
        Assert.Equal(0, exitCode);
        Assert.Contains("Total Tests:", output);
        Assert.Contains("Passed:", output);
    }

    /// <summary>
    ///     Test that the validate flag runs the lint self-tests and that they pass in a separate process.
    /// </summary>
    [Fact]
    public void YamlLintTool_ValidateFlag_Provided_RunsLintSelfTests()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with validate flag
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--validate");

        // Assert: the three lint self-tests and the fix self-test passed, and none failed
        Assert.Equal(0, exitCode);
        Assert.Contains("YamlLintTool_LintDetectsProblems - Passed", output);
        Assert.Contains("YamlLintTool_LintAcceptsCleanFile - Passed", output);
        Assert.Contains("YamlLintTool_LintHonorsConfiguration - Passed", output);
        Assert.Contains("YamlLintTool_FixRepairsProblems - Passed", output);
        Assert.Contains("Total Tests: 6", output);
        Assert.Contains("Passed: 6", output);
        Assert.Contains("Failed: 0", output);
    }

    /// <summary>
    ///     Test that validate with --results flag generates a TRX file.
    /// </summary>
    [Fact]
    public void YamlLintTool_ValidateWithTrxResults_Requested_GeneratesTrxFile()
    {
        // Arrange: temporary TRX results file path
        var resultsFile = Path.Combine(Path.GetTempPath(), $"integration_test_{Guid.NewGuid()}.trx");

        try
        {
            // Act: run validation with TRX results output
            var exitCode = Runner.Run(
                out var _,
                "dotnet",
                _dllPath,
                "--validate",
                "--results",
                resultsFile);

            // Assert: the results file parses as TRX and holds a passed result for every self-test
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(resultsFile), "Results file was not created");
            ResultsFileAssert.AssertTrx(resultsFile);
        }
        finally
        {
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that validate with --result (legacy alias) flag generates a results file.
    /// </summary>
    [Fact]
    public void YamlLintTool_ResultAlias_LegacyFlag_WritesResultsFile()
    {
        // Arrange: temporary TRX results file path; use legacy --result alias
        var resultsFile = Path.Combine(Path.GetTempPath(), $"integration_test_{Guid.NewGuid()}.trx");

        try
        {
            // Act: run validation with legacy --result alias
            var exitCode = Runner.Run(
                out var _,
                "dotnet",
                _dllPath,
                "--validate",
                "--result",
                resultsFile);

            // Assert: results file is created; exit code is success
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(resultsFile), "Results file was not created for legacy --result alias");
        }
        finally
        {
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that validate with an unsupported results extension returns a non-zero exit code.
    /// </summary>
    [Fact]
    public void YamlLintTool_ValidateWithBadExtension_ExtensionInvalid_ReturnsNonZero()
    {
        // Arrange: unsupported results file extension triggers WriteError → ExitCode 1
        var resultsFile = Path.Combine(Path.GetTempPath(), $"integration_test_{Guid.NewGuid()}.bad");

        try
        {
            // Act: run validation with unsupported extension
            var exitCode = Runner.Run(
                out var _,
                "dotnet",
                _dllPath,
                "--validate",
                "--results",
                resultsFile);

            // Assert: non-zero exit code indicates the error path was triggered
            Assert.NotEqual(0, exitCode);
            Assert.False(File.Exists(resultsFile), "No file should be created for unsupported extension");
        }
        finally
        {
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that silent flag suppresses output.
    /// </summary>
    [Fact]
    public void YamlLintTool_SilentFlag_Provided_SuppressesOutput()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with --version and --silent to produce deterministic silent output
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--version",
            "--silent");

        // Assert: no console output in silent mode
        Assert.Equal(0, exitCode);
        Assert.True(string.IsNullOrWhiteSpace(output), $"Expected no output in silent mode but got: {output}");
    }

    /// <summary>
    ///     Test that log flag writes output to a file.
    /// </summary>
    [Fact]
    public void YamlLintTool_LogFlag_Provided_WritesOutputToFile()
    {
        // Arrange: temporary log file path
        var logFile = Path.GetTempFileName();

        try
        {
            // Act: run the tool with log flag; help prints the banner, which the log must contain as well
            var exitCode = Runner.Run(
                out var output,
                "dotnet",
                _dllPath,
                "--help",
                "--log",
                logFile);

            // Assert: log file is created and contains tool output; console output matches
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(logFile), "Log file was not created");

            var logContent = File.ReadAllText(logFile);
            Assert.Contains("YamlLint Tool version", logContent);
            Assert.Contains("YamlLint Tool version", output);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that validate with --results flag generates a JUnit XML file.
    /// </summary>
    [Fact]
    public void YamlLintTool_ValidateWithXmlResults_Requested_GeneratesJUnitFile()
    {
        // Arrange: temporary XML results file path
        var resultsFile = Path.Combine(Path.GetTempPath(), $"integration_test_{Guid.NewGuid()}.xml");

        try
        {
            // Act: run validation with JUnit XML results output
            var exitCode = Runner.Run(
                out var _,
                "dotnet",
                _dllPath,
                "--validate",
                "--results",
                resultsFile);

            // Assert: the results file parses as JUnit XML and holds a passed test case for every self-test
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(resultsFile), "Results file was not created");
            ResultsFileAssert.AssertJUnit(resultsFile);
        }
        finally
        {
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that an unknown argument causes an error message and non-zero exit code.
    /// </summary>
    [Fact]
    public void YamlLintTool_UnknownArgument_Provided_ReturnsError()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with an unknown argument
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--unknown");

        // Assert: non-zero exit code and error message naming the unrecognized flag
        Assert.NotEqual(0, exitCode);
        Assert.Contains("Error", output);
        Assert.Contains("--unknown", output);
    }

    /// <summary>
    ///     Test that validate with depth flag outputs headings at the specified depth.
    /// </summary>
    [Fact]
    public void YamlLintTool_ValidateWithDepth_DepthThree_OutputsCorrectHeadingLevel()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run validation with heading depth 3
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--validate",
            "--depth",
            "3");

        // Assert: every heading is exactly level 3, and no other level appears
        Assert.Equal(0, exitCode);
        var headings = output.ReplaceLineEndings("\n").Split('\n').Where(line => line.StartsWith('#')).ToList();
        Assert.Equal(["### DEMA Consulting YamlLint Tool"], headings);
    }

    /// <summary>
    ///     Test that a missing path is a failure that does not stop the other paths from being linted.
    /// </summary>
    [Fact]
    public void YamlLintTool_LintFailures_MissingPath_ReportsFailureAndLintsOtherPaths()
    {
        // Arrange: a file with a problem, and a path that does not exist, in that order
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool on the missing path and then on the file
        var exitCode = Program.Main(["missing.yaml", "a.yaml"]);

        // Assert: the failure is on stderr, the problem of the other file is reported, and the exit code is 1
        Assert.Equal(1, exitCode);
        Assert.Contains("missing.yaml", sandbox.Error);
        Assert.Contains("(trailing-spaces)", sandbox.Output);
    }

    /// <summary>
    ///     Test that a file that cannot be read as text is a failure that does not stop the other files.
    /// </summary>
    [Fact]
    public void YamlLintTool_LintFailures_UnreadableFile_ReportsFailureAndLintsOtherFiles()
    {
        // Arrange: a file with invalid UTF-8, and a file with a problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        File.WriteAllBytes(Path.Combine(sandbox.Root, "binary.yaml"), [0x61, 0x3A, 0x20, 0xFF, 0xFE, 0x80, 0x0A]);
        sandbox.Write("good.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool on both files
        var exitCode = Program.Main(["binary.yaml", "good.yaml"]);

        // Assert: the unreadable file is a failure on stderr, and the other file is still linted
        Assert.Equal(1, exitCode);
        Assert.Contains("binary.yaml", sandbox.Error);
        Assert.Contains("good.yaml", sandbox.Output);
    }

    /// <summary>
    ///     Test that a directory without YAML files gives a note and exit code 0.
    /// </summary>
    [Fact]
    public void YamlLintTool_LintNoFiles_EmptyDirectory_WritesNoteAndExitsZero()
    {
        // Arrange: a directory with a text file only
        using var sandbox = new LintSandbox();
        sandbox.Write("notes.txt", "text\n");

        // Act: run the tool without arguments
        var exitCode = Program.Main([]);

        // Assert: nothing is reported on stdout, the note is on stderr, and the run did not fail
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
        Assert.Contains("No YAML files were found", sandbox.Error);
    }

    /// <summary>
    ///     Test that a canceled run is reported as a failure with exit code 1, through the dispatch of the program.
    /// </summary>
    /// <remarks>
    ///     A process cannot be sent Ctrl+C portably, so the cancellation request of the console handler is
    ///     raised through the program's own handler logic and the program is run in-process.
    /// </remarks>
    [Fact]
    public void YamlLintTool_LintCancellation_CanceledRun_ReportsFailureAndExitsOne()
    {
        // Arrange: a file to lint, and the cancellation request that Ctrl+C makes
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);
        using var context = Context.Create(["a.yaml"]);
        using var cancellation = new CancellationTokenSource();
        var processCancel = false;
        Program.RequestCancellation(cancellation, cancel => processCancel = cancel);

        // Act: run the program with the canceled token
        Program.RunWithCancellation(context, cancellation.Token);

        // Assert: the process is kept alive for a clean end, the cancellation is reported, and the run failed
        Assert.True(processCancel);
        Assert.Equal(1, context.ExitCode);
        Assert.Contains("canceled", sandbox.Error);
    }

    /// <summary>
    ///     Test that the configuration file option overrides the discovered configuration.
    /// </summary>
    [Fact]
    public void YamlLintTool_ConfigFile_Provided_OverridesDiscoveredConfig()
    {
        // Arrange: a discovered configuration that reports the problem, and a file that switches the rule off
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\n");
        sandbox.Write("off.yamllint", "extends: default\nrules:\n  trailing-spaces: disable\n");
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool without and with the configuration file option
        var discovered = Program.Main(["a.yaml"]);
        var explicitFile = Program.Main(["-c", "off.yamllint", "a.yaml"]);

        // Assert: the discovered file reports the problem, the explicit file does not
        Assert.Equal(1, discovered);
        Assert.Equal(0, explicitFile);
    }

    /// <summary>
    ///     Test that the default settings apply when there is no configuration.
    /// </summary>
    [Fact]
    public void YamlLintTool_ConfigDefaults_NoConfiguration_UsesDefaultSettings()
    {
        // Arrange: a file with a problem and no configuration file anywhere below the sandbox
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool on the file
        var exitCode = Program.Main(["a.yaml"]);

        // Assert: the default settings find the problem
        Assert.Equal(1, exitCode);
        Assert.Contains("(trailing-spaces)", sandbox.Output);
    }

    /// <summary>
    ///     Test that the configuration file and configuration data options are rejected together.
    /// </summary>
    [Fact]
    public void YamlLintTool_ConfigConflict_ConfigAndConfigData_ReportsErrorAndExitsOne()
    {
        // Arrange: a file and two conflicting ways to give the configuration
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);
        sandbox.Write("c.yamllint", "extends: default\n");

        // Act: run the tool with both options
        var exitCode = Program.Main(["-c", "c.yamllint", "-d", "relaxed", "a.yaml"]);

        // Assert: the usage error is reported and nothing is linted
        Assert.Equal(1, exitCode);
        Assert.Contains("cannot be used together", sandbox.Error);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that an option in the place of the value of an option is a usage error, not a changed behavior.
    /// </summary>
    [Fact]
    public void YamlLintTool_OptionValue_OptionInPlaceOfValue_ReportsErrorAndExitsOne()
    {
        // Arrange: a file and a command line whose format value is another option
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: run the tool with --strict where the format name belongs
        var exitCode = Program.Main(["-f", "--strict", "a.yaml"]);

        // Assert: the error names the option, and nothing was linted
        Assert.Equal(1, exitCode);
        Assert.Contains("--strict", sandbox.Error);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that silent mode hides the lint report and the lint errors but keeps the exit code.
    /// </summary>
    [Fact]
    public void YamlLintTool_SilentFlag_LintRun_SuppressesReportAndErrors()
    {
        // Arrange: a directory with a file with a problem
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-silent-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, "a.yaml"), LintSandbox.TrailingSpacesYaml);

            // Act: run the tool silently on the file and on a missing path
            var exitCode = Runner.RunInDirectory(
                out var output, directory, "dotnet", _dllPath, "--silent", "a.yaml", "missing.yaml");

            // Assert: no output at all, but the run failed
            Assert.Equal(1, exitCode);
            Assert.True(string.IsNullOrWhiteSpace(output), $"Expected no output in silent mode but got: {output}");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    ///     Test that the log file receives the lint report and the lint errors.
    /// </summary>
    [Fact]
    public void YamlLintTool_LogFlag_LintRun_WritesReportAndErrorsToFile()
    {
        // Arrange: a directory with a file with a problem, and a log file in another directory
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-log-").FullName;
        var logFile = Path.Combine(Path.GetTempPath(), $"integration_test_{Guid.NewGuid()}.log");
        try
        {
            File.WriteAllText(Path.Combine(directory, "a.yaml"), LintSandbox.TrailingSpacesYaml);

            // Act: run the tool with a log on the file and on a missing path
            var exitCode = Runner.RunInDirectory(
                out var output, directory, "dotnet", _dllPath, "--log", logFile, "a.yaml", "missing.yaml");

            // Assert: the console and the log both hold the report and the failure
            Assert.Equal(1, exitCode);
            var log = File.ReadAllText(logFile);
            Assert.Contains("(trailing-spaces)", output);
            Assert.Contains("missing.yaml", output);
            Assert.Contains("(trailing-spaces)", log);
            Assert.Contains("missing.yaml", log);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that --validate creates the missing folder of the results file and writes the file there.
    /// </summary>
    [Fact]
    public void YamlLintTool_ValidateWithResults_DirectoryMissing_CreatesFolderAndWritesFile()
    {
        // Arrange: a results path two levels below a folder that does not exist
        var missing = Path.Combine(Path.GetTempPath(), $"missing_{Guid.NewGuid()}");
        var resultsFile = Path.Combine(missing, "sub", "results.trx");
        try
        {
            // Act: run validation with that results file
            var exitCode = Runner.Run(out var output, "dotnet", _dllPath, "--validate", "--results", resultsFile);

            // Assert: the run succeeded and the results file exists in the new folder
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(resultsFile), $"Results file was not written: {output}");
        }
        finally
        {
            if (Directory.Exists(missing))
            {
                Directory.Delete(missing, recursive: true);
            }
        }
    }

    /// <summary>
    ///     Test that a results file whose folder cannot be created makes the run fail with an error.
    /// </summary>
    [Fact]
    public void YamlLintTool_ValidateWithUnwritableResults_FolderIsFile_ReturnsNonZero()
    {
        // Arrange: a file that stands where the folder of the results file must be
        var blockingFile = Path.Combine(Path.GetTempPath(), $"blocking_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        var resultsFile = Path.Combine(blockingFile, "results.trx");
        try
        {
            // Act: run validation with that results file
            var exitCode = Runner.Run(out var output, "dotnet", _dllPath, "--validate", "--results", resultsFile);

            // Assert: the write failure is reported once as an error and the exit code is 1
            Assert.Equal(1, exitCode);
            Assert.Contains("Error: Failed to write results file", output);
            Assert.DoesNotContain("Error: Error:", output);
            Assert.False(File.Exists(resultsFile));
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test that --log creates the missing folder of the log file and writes the log there.
    /// </summary>
    [Fact]
    public void YamlLintTool_LogFlag_MissingFolder_CreatesFolderAndWritesLog()
    {
        // Arrange: a log path two levels below a folder that does not exist
        var missing = Path.Combine(Path.GetTempPath(), $"missing_{Guid.NewGuid()}");
        var logFile = Path.Combine(missing, "logs", "tool.log");
        try
        {
            // Act: run the tool with that log file
            var exitCode = Runner.Run(out _, "dotnet", _dllPath, "--version", "--log", logFile);

            // Assert: the run succeeded and the log holds the version
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(logFile), "Log file was not created");
            Assert.False(string.IsNullOrWhiteSpace(File.ReadAllText(logFile)));
        }
        finally
        {
            if (Directory.Exists(missing))
            {
                Directory.Delete(missing, recursive: true);
            }
        }
    }

    /// <summary>
    ///     Test that a log file whose folder cannot be created is reported as one error with exit code 1.
    /// </summary>
    [Fact]
    public void YamlLintTool_LogFlag_FolderIsFile_ReportsErrorAndExitsOne()
    {
        // Arrange: a file that stands where the folder of the log file must be
        var blockingFile = Path.Combine(Path.GetTempPath(), $"blocking_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        try
        {
            // Act: run the tool with a log file that cannot be created
            var exitCode = Runner.Run(
                out var output, "dotnet", _dllPath, "--version", "--log", Path.Combine(blockingFile, "tool.log"));

            // Assert: one 'Error:' line, no stack trace, exit code 1
            Assert.Equal(1, exitCode);
            Assert.Contains("Error: Failed to open log file", output);
            Assert.DoesNotContain("Unexpected error", output);
            Assert.DoesNotContain("   at ", output);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }

    /// <summary>
    ///     Test that self-validation creates its own temporary directories below the temporary directory of the
    ///     operating system, removes them again, and creates none of its own files in the working directory.
    /// </summary>
    [Fact]
    public void YamlLintTool_Validate_Run_CreatesFilesOnlyBelowTemporaryDirectory()
    {
        // The name prefix of the temporary directories that self-validation creates
        const string toolPrefix = "yamllint_validation_";

        // Arrange: an empty working directory, and an existing temporary directory for the process that is watched
        // for the directories of the tool
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-validate-").FullName;
        var temporaryRoot = Directory.CreateTempSubdirectory("yamllint-tool-temp-").FullName;
        var environment = new Dictionary<string, string>
        {
            ["TMP"] = temporaryRoot,
            ["TEMP"] = temporaryRoot,
            ["TMPDIR"] = temporaryRoot
        };
        using var created = new ManualResetEventSlim(initialState: false);
        using var watcher = new FileSystemWatcher(temporaryRoot)
        {
            NotifyFilter = NotifyFilters.DirectoryName
        };
        watcher.Created += (_, e) =>
        {
            if (e.Name is not null && e.Name.StartsWith(toolPrefix, StringComparison.Ordinal))
            {
                created.Set();
            }
        };
        watcher.EnableRaisingEvents = true;
        try
        {
            // Act: run self-validation in the working directory with the redirected temporary directory
            var exitCode = Runner.RunWithEnvironment(out _, directory, environment, "dotnet", _dllPath, "--validate");

            // Assert: validation succeeded, a directory of the tool was created below the temporary directory (the
            // notification may arrive after the process ended), none of them remain, and the tool created nothing
            // in the working directory. Other entries in the temporary directory are not the tool's and are ignored.
            Assert.Equal(0, exitCode);
            Assert.True(
                created.Wait(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken),
                "The tool did not create its directory below the temporary directory");
            var leftovers = Directory.EnumerateFileSystemEntries(temporaryRoot, toolPrefix + "*")
                .Select(Path.GetFileName)
                .ToArray();
            Assert.True(leftovers.Length == 0, $"Left by the tool: {string.Join(", ", leftovers)}");
            Assert.Empty(Directory.EnumerateFileSystemEntries(directory));
        }
        finally
        {
            watcher.EnableRaisingEvents = false;
            Directory.Delete(directory, recursive: true);
            Directory.Delete(temporaryRoot, recursive: true);
        }
    }

    /// <summary>
    ///     Test that self-validation leaves no file in the working directory.
    /// </summary>
    [Fact]
    public void YamlLintTool_Validate_Run_LeavesNoFilesInWorkingDirectory()
    {
        // Arrange: an empty working directory
        var directory = Directory.CreateTempSubdirectory("yamllint-tool-validate-").FullName;
        try
        {
            // Act: run self-validation in it
            var exitCode = Runner.RunInDirectory(out _, directory, "dotnet", _dllPath, "--validate");

            // Assert: validation succeeded and created nothing in the working directory
            Assert.Equal(0, exitCode);
            Assert.Empty(Directory.EnumerateFileSystemEntries(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    ///     Test that the help verb lists the help topics.
    /// </summary>
    [Fact]
    public void YamlLintTool_HelpTopics_HelpVerb_ListsTopics()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with the help verb
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "help");

        // Assert: every topic is listed as an id and description row, without the banner
        Assert.Equal(0, exitCode);
        Assert.Contains($"Help topics ({HelpCommand.ToolName} help <topic>):", output);
        foreach (var topic in HelpCommand.RootCardIds)
        {
            Assert.Matches($@"(?m)^[ \t]*{topic}[ \t]{{2,}}\S", output);
        }

        Assert.DoesNotContain("Copyright", output);
    }

    /// <summary>
    ///     Test that the usage text and the help index of the installed tool name the tool package and the install
    ///     commands, and warn about the library package and Python's tool.
    /// </summary>
    [Fact]
    public void YamlLintTool_HelpTopics_InstallGuidance_NamesToolPackage()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool for its usage text and for its help index
        var usageExitCode = Runner.Run(out var usage, "dotnet", _dllPath, "--help");
        var indexExitCode = Runner.Run(out var index, "dotnet", _dllPath, "help");

        // Assert: both name the package, the manifest and global installs, and the programs not to install
        Assert.Equal(0, usageExitCode);
        Assert.Equal(0, indexExitCode);
        Assert.All(new[] { usage, index }, text =>
        {
            Assert.Contains("DemaConsulting.YamlLint.Tool", text);
            Assert.Contains("dotnet new tool-manifest", text);
            Assert.Contains("dotnet tool install DemaConsulting.YamlLint.Tool", text);
            Assert.Contains("dotnet tool install --global DemaConsulting.YamlLint.Tool", text);
            Assert.Contains("pip install yamllint", text);
        });
    }

    /// <summary>
    ///     Test that an unknown help topic returns the usage-error exit code.
    /// </summary>
    [Fact]
    public void YamlLintTool_HelpTopics_UnknownTopic_ReturnsUsageError()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: ask for a topic that does not exist
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "help",
            "no-such-topic");

        // Assert: exit code 2 and a message that names the topic
        Assert.Equal(2, exitCode);
        Assert.Contains("no-such-topic", output);
    }

    /// <summary>
    ///     Test that every command example in the help cards gives the result that its card states.
    /// </summary>
    [Fact]
    public void YamlLintTool_HelpExamples_AllCommandExamples_GiveStatedResults()
    {
        // Arrange: the catalog the tool ships
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());

        // Act: run every command example against the built tool in the runner's scratch folder; the runner
        // compares the exit codes and the 'expect' fragments. Files that the runner cannot save (no final line
        // feed) are written into the working directory first, together with a configuration file that stops
        // the configuration search there.
        var report = HelpExampleRunner.Run(catalog, invocation =>
        {
            HelpExampleFixtures.Prepare(invocation.WorkingDirectory, invocation.Arguments);
            var exitCode = Runner.RunInDirectory(
                out var output,
                invocation.WorkingDirectory,
                "dotnet",
                [_dllPath, .. invocation.Arguments]);
            return new HelpExampleOutcome(exitCode, output);
        });

        // Assert: the cards hold command examples, and every one gave the result its card states
        Assert.True(report.CommandsRun > 0, "The help cards contain no command examples.");
        report.AssertSucceeded();
    }
}
