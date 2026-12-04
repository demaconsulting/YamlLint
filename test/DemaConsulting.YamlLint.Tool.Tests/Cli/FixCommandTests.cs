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
using System.Text.Json;
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.Tool.Cli;
using DemaConsulting.YamlLint.Tool.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tool.Tests.Cli;

/// <summary>
///     Unit tests for the FixCommand class.
/// </summary>
[Collection("Sequential")]
public class FixCommandTests
{
    /// <summary>
    ///     The configuration that every test but a few writes first, so that no configuration of a parent
    ///     of the temporary directory can change a result.
    /// </summary>
    private const string DefaultConfiguration = "extends: default\n";

    /// <summary>
    ///     A configuration that a fix leaves alone, for the runs that fix the working directory, which includes
    ///     the configuration file itself.
    /// </summary>
    private const string CleanConfiguration = "---\nextends: default\n";

    /// <summary>
    ///     Configuration data that reports lines over 80 characters as warnings.
    /// </summary>
    private const string WarningData = "{extends: default, rules: {line-length: {level: warning}}}";

    /// <summary>
    ///     Configuration data that forbids flow mappings, which no fix can resolve.
    /// </summary>
    private const string ForbidBracesData = "{extends: default, rules: {braces: {forbid: true}}}";

    /// <summary>
    ///     Configuration data that forbids the document start marker, which a fix cannot remove between
    ///     two documents.
    /// </summary>
    private const string ForbidDocumentStartData = "{extends: default, rules: {document-start: {present: false}}}";

    /// <summary>
    ///     A file with a trailing-spaces problem in line 2 and an anchor of 96 characters in line 3 that no fix
    ///     can wrap.
    /// </summary>
    private static readonly string LongKeyYaml =
        "---\nkey: value   \nother: &" + new string('a', 96) + " 1\n";

    /// <summary>
    ///     A file with five problems that a fix repairs: document-start, trailing-spaces, hyphens, commas, and
    ///     comments.
    /// </summary>
    private const string MessyYaml =
        "name: demo   \nitems:\n  - one\n  -   two\nsettings: {a: 1,  b: 2}\n#comment\n";

    /// <summary>
    ///     The text of <see cref="MessyYaml"/> after the fix.
    /// </summary>
    private const string MessyFixedYaml =
        "---\nname: demo\nitems:\n  - one\n  - two\nsettings: {a: 1, b: 2}\n# comment\n";

    /// <summary>
    ///     A file of two documents, so that the marker between them cannot be removed.
    /// </summary>
    private const string TwoDocumentsYaml = "---\na: 1\n---\nb: 2\n";

    /// <summary>
    ///     The text of <see cref="TwoDocumentsYaml"/> after the fix: only the first marker could go.
    /// </summary>
    private const string TwoDocumentsFixedYaml = "a: 1\n---\nb: 2\n";

    /// <summary>
    ///     Runs the fix command for the arguments and returns the exit code.
    /// </summary>
    /// <param name="args">The command-line arguments after <c>--fix</c>.</param>
    /// <returns>The exit code of the context.</returns>
    private static int Fix(params string[] args)
    {
        using var context = Context.Create(["--fix", .. args]);
        LintCommand.Run(context);
        return context.ExitCode;
    }

    /// <summary>
    ///     Gets what the sandbox collected on the console output, with line feeds as line endings.
    /// </summary>
    /// <param name="sandbox">The sandbox.</param>
    /// <returns>The output.</returns>
    private static string Out(LintSandbox sandbox) => sandbox.Output.ReplaceLineEndings("\n");

    /// <summary>
    ///     Gets the text of a file of the sandbox.
    /// </summary>
    /// <param name="sandbox">The sandbox.</param>
    /// <param name="name">The name of the file.</param>
    /// <returns>The text.</returns>
    private static string Read(LintSandbox sandbox, string name) => File.ReadAllText(Path.Combine(sandbox.Root, name));

    /// <summary>
    ///     Test that a file with fixable problems is rewritten and reported with the rules and the counts.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_FixableFile_RewritesFileAndReportsFixes()
    {
        // Arrange: a file with five fixable problems
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", MessyYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("a.yaml");

        // Assert: the file is fixed, the report counts the fixes per rule, and nothing remains
        Assert.Equal(0, exitCode);
        Assert.Equal(MessyFixedYaml, Read(sandbox, "a.yaml"));
        Assert.Equal(
            "a.yaml: fixed 5 problems (commas 1, comments 1, document-start 1, hyphens 1, trailing-spaces 1)\n" +
            "Fixed 5 problems in 1 file.\n",
            Out(sandbox));
        Assert.Equal(string.Empty, sandbox.Error);
    }

    /// <summary>
    ///     Test that one fixed problem in one file is reported in the singular.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_OneProblemInOneFile_UsesSingularNouns()
    {
        // Arrange: a file with one fixable problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("a.yaml");

        // Assert: both lines use the singular
        Assert.Equal(0, exitCode);
        Assert.Equal(LintSandbox.CleanYaml, Read(sandbox, "a.yaml"));
        Assert.Equal(
            "a.yaml: fixed 1 problem (trailing-spaces 1)\nFixed 1 problem in 1 file.\n",
            Out(sandbox));
    }

    /// <summary>
    ///     Test that several files are fixed and counted in the plural.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_SeveralFiles_FixesEachAndSumsTheCounts()
    {
        // Arrange: two files with one problem each, and a clean one
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", CleanConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("sub/b.yml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("c.yaml", LintSandbox.CleanYaml);

        // Act: execute the operation being tested without paths
        var exitCode = Fix();

        // Assert: the working directory is fixed recursively and the totals add up
        Assert.Equal(0, exitCode);
        var output = Out(sandbox);
        Assert.Contains("a.yaml: fixed 1 problem (trailing-spaces 1)\n", output);
        Assert.Contains("sub/b.yml: fixed 1 problem (trailing-spaces 1)\n", output);
        Assert.DoesNotContain("c.yaml", output);
        Assert.EndsWith("Fixed 2 problems in 2 files.\n", output);
        Assert.Equal(LintSandbox.CleanYaml, Read(sandbox, "a.yaml"));
        Assert.Equal(LintSandbox.CleanYaml, Read(sandbox, Path.Combine("sub", "b.yml")));
    }

    /// <summary>
    ///     Test that a file without problems prints nothing and is not written.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_CleanFile_PrintsNothingAndDoesNotWriteTheFile()
    {
        // Arrange: a clean file with an old modification time
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        var path = sandbox.Write("a.yaml", LintSandbox.CleanYaml);
        var oldTime = new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(path, oldTime);

        // Act: execute the operation being tested
        var exitCode = Fix("a.yaml");

        // Assert: no output, exit code 0, and the file was not touched
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
        Assert.Equal(string.Empty, sandbox.Error);
        Assert.Equal(oldTime, File.GetLastWriteTimeUtc(path));
        Assert.Equal(LintSandbox.CleanYaml, Read(sandbox, "a.yaml"));
    }

    /// <summary>
    ///     Test that the unit can be called directly with settings and a token.
    /// </summary>
    [Fact]
    public async Task FixCommand_RunAsync_SettingsAndPaths_FixesTheNamedFile()
    {
        // Arrange: a file with one problem, and a context that names it
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        using var context = Context.Create(["--fix", "a.yaml"]);

        // Act: execute the operation being tested
        await FixCommand.RunAsync(
            context,
            YamlLintSettings.Default,
            sandbox.Root,
            sandbox.Root,
            CancellationToken.None);

        // Assert: the file is fixed and the run succeeded
        Assert.Equal(0, context.ExitCode);
        Assert.Equal(LintSandbox.CleanYaml, Read(sandbox, "a.yaml"));
        Assert.Contains("a.yaml: fixed 1 problem (trailing-spaces 1)", Out(sandbox));
    }

    /// <summary>
    ///     Test that a null context or null settings are rejected.
    /// </summary>
    [Fact]
    public async Task FixCommand_RunAsync_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange: a context to pass with null settings
        using var sandbox = new LintSandbox();
        using var context = Context.Create(["--fix"]);

        // Act & Assert: each argument is required
        await Assert.ThrowsAsync<ArgumentNullException>(() => FixCommand.RunAsync(
            null!, YamlLintSettings.Default, sandbox.Root, sandbox.Root, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentNullException>(() => FixCommand.RunAsync(
            context, null!, sandbox.Root, sandbox.Root, CancellationToken.None));
    }

    /// <summary>
    ///     Test that a problem that no fix repairs is reported and makes the exit code 1, while the fixable one is fixed.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_RemainingError_ReportsItAndExitsOne()
    {
        // Arrange: a file with a fixable problem and an anchor that is too long to wrap
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LongKeyYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("a.yaml");

        // Assert: the trailing spaces are gone, the long line is reported in the standard format
        Assert.Equal(1, exitCode);
        Assert.StartsWith("---\nkey: value\n", Read(sandbox, "a.yaml"));
        var output = Out(sandbox);
        Assert.Contains("a.yaml: fixed 1 problem (trailing-spaces 1)\nFixed 1 problem in 1 file.\n", output);
        Assert.Contains("  3:81  error    line too long (106 > 80 characters)  (line-length)\n", output);
        Assert.Contains("1 problem: 1 error, 0 warnings in 1 file\n", output);
        Assert.Contains("Rule help: yamllint help line-length\n", output);
    }

    /// <summary>
    ///     Test that a remaining problem that a fix cannot repair because of the configuration is reported.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_ForbiddenBraces_AreReportedAndNotRemoved()
    {
        // Arrange: a flow mapping that the configuration forbids
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", "---\nkey: {a: 1}\n");

        // Act: execute the operation being tested
        var exitCode = Fix("-d", ForbidBracesData, "a.yaml");

        // Assert: the file is as it was, and the problem is reported
        Assert.Equal(1, exitCode);
        Assert.Equal("---\nkey: {a: 1}\n", Read(sandbox, "a.yaml"));
        Assert.Contains("forbidden flow mapping  (braces)", Out(sandbox));
    }

    /// <summary>
    ///     Test that the exit code after a fix follows the problems that remain, like a lint run.
    /// </summary>
    /// <param name="args">The options of the run.</param>
    /// <param name="expected">The expected exit code.</param>
    /// <param name="reported">Whether the warning is reported.</param>
    [Theory]
    [InlineData(new[] { "-d", WarningData }, 0, true)]
    [InlineData(new[] { "-s", "-d", WarningData }, 2, true)]
    [InlineData(new[] { "-s", "--no-warnings", "-d", WarningData }, 0, false)]
    public void FixCommand_RunAsync_RemainingWarning_ExitCodeFollowsStrictAndNoWarnings(
        string[] args,
        int expected,
        bool reported)
    {
        // Arrange: a file with a fixable problem and a long anchor that remains as a warning
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LongKeyYaml);

        // Act: execute the operation being tested
        var exitCode = Fix([.. args, "a.yaml"]);

        // Assert: the fix is done, and the warning decides the exit code
        Assert.Equal(expected, exitCode);
        Assert.Contains("Fixed 1 problem in 1 file.", Out(sandbox));
        Assert.Equal(reported, Out(sandbox).Contains("(line-length)", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Test that a dry run writes nothing, shows the change with a unified diff, and exits 1.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_DryRun_WritesNothingShowsDiffAndExitsOne()
    {
        // Arrange: a file with one fixable problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("--dry-run", "a.yaml");

        // Assert: the file is as it was, and the output has the diff between the two summary lines
        Assert.Equal(1, exitCode);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, Read(sandbox, "a.yaml"));
        Assert.Equal(
            "a.yaml: would fix 1 problem (trailing-spaces 1)\n" +
            "--- a/a.yaml\n" +
            "+++ b/a.yaml\n" +
            "@@ -1,3 +1,3 @@\n" +
            " ---\n" +
            "-key: value\u0020\u0020\u0020\n" +
            "+key: value\n" +
            " other: value\n" +
            "Would fix 1 problem in 1 file.\n",
            Out(sandbox));
    }

    /// <summary>
    ///     Test that a dry run counts several problems and files in the plural.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_DryRunSeveralProblems_UsesPluralNouns()
    {
        // Arrange: two files with problems
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", CleanConfiguration);
        sandbox.Write("a.yaml", MessyYaml);
        sandbox.Write("b.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("--dry-run");

        // Assert: neither file changed, and the totals are in the plural
        Assert.Equal(1, exitCode);
        Assert.Equal(MessyYaml, Read(sandbox, "a.yaml"));
        Assert.Equal(LintSandbox.TrailingSpacesYaml, Read(sandbox, "b.yaml"));
        var output = Out(sandbox);
        Assert.Contains("a.yaml: would fix 5 problems (", output);
        Assert.Contains("b.yaml: would fix 1 problem (trailing-spaces 1)", output);
        Assert.EndsWith("Would fix 6 problems in 2 files.\n", output);
    }

    /// <summary>
    ///     Test that a dry run that would change nothing prints nothing and exits 0.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_DryRunNothingToFix_PrintsNothingAndExitsZero()
    {
        // Arrange: a clean file
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.CleanYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("--dry-run", "a.yaml");

        // Assert: nothing to report
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
        Assert.Equal(string.Empty, sandbox.Error);
    }

    /// <summary>
    ///     Test that a dry run still reports the problems that remain and lets them decide the exit code.
    /// </summary>
    /// <param name="args">The options of the run.</param>
    /// <param name="expected">The expected exit code.</param>
    [Theory]
    [InlineData(new[] { "-d", WarningData }, 1)]
    [InlineData(new[] { "-s", "-d", WarningData }, 2)]
    public void FixCommand_RunAsync_DryRunWithChanges_ExitCodeIsAtLeastOne(string[] args, int expected)
    {
        // Arrange: a fixable problem and a remaining warning
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LongKeyYaml);

        // Act: execute the operation being tested
        var exitCode = Fix(["--dry-run", .. args, "a.yaml"]);

        // Assert: the file would change, which fails the run; strict warnings raise the code to 2
        Assert.Equal(expected, exitCode);
        Assert.Contains("(line-length)", Out(sandbox));
    }

    /// <summary>
    ///     Test that a dry run with only a remaining warning and nothing to change exits 0.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_DryRunNothingToChangeWithWarning_ExitsZero()
    {
        // Arrange: a file whose only problem is a warning that no fix repairs
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", "---\nother: &" + new string('a', 96) + " 1\n");

        // Act: execute the operation being tested
        var exitCode = Fix("--dry-run", "-d", WarningData, "a.yaml");

        // Assert: the warning is reported but does not fail the run
        Assert.Equal(0, exitCode);
        Assert.Contains("(line-length)", Out(sandbox));
        Assert.DoesNotContain("would fix", Out(sandbox));
    }

    /// <summary>
    ///     Test that a refused fix is a note on stderr and that the exit code follows the remaining problems.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_RefusedFix_WritesNoteToStderrAndKeepsExitCodeOfRemainingProblems()
    {
        // Arrange: two documents, where the forbidden marker between them cannot be removed
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", TwoDocumentsYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("-d", ForbidDocumentStartData, "a.yaml");

        // Assert: the first marker was removed, the second was refused, and the warning remains
        Assert.Equal(0, exitCode);
        Assert.Equal(TwoDocumentsFixedYaml, Read(sandbox, "a.yaml"));
        Assert.Equal(
            "a.yaml:2:1: not fixed (document-start): the fix would change the data that the file loads to\n",
            sandbox.Error.ReplaceLineEndings("\n"));
        Assert.Contains("a.yaml: fixed 1 problem (document-start 1)\n", Out(sandbox));
        Assert.Contains("  2:1  warning  found forbidden document start \"---\"  (document-start)\n", Out(sandbox));
    }

    /// <summary>
    ///     Test that a refused fix does not hide the strict exit code of the remaining warning.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_RefusedFixStrict_ExitsTwo()
    {
        // Arrange: two documents with a marker that cannot be removed
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", TwoDocumentsFixedYaml);

        // Act: execute the operation being tested, where nothing can change
        var exitCode = Fix("--strict", "-d", ForbidDocumentStartData, "a.yaml");

        // Assert: the note is on stderr, the file is unchanged, and the warning fails the strict run
        Assert.Equal(2, exitCode);
        Assert.Equal(TwoDocumentsFixedYaml, Read(sandbox, "a.yaml"));
        Assert.Contains("a.yaml:2:1: not fixed (document-start):", sandbox.Error);
        Assert.DoesNotContain("Fixed", sandbox.Output);
    }

    /// <summary>
    ///     Test that a file with a syntax error is not modified and is reported with exit code 1.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_SyntaxError_LeavesFileUnchangedAndExitsOne()
    {
        // Arrange: an unclosed flow sequence and a fixable trailing space
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        const string text = "---\nkey: [unclosed   \n";
        sandbox.Write("a.yaml", text);

        // Act: execute the operation being tested
        var exitCode = Fix("a.yaml");

        // Assert: the file is as it was, and the syntax error is reported
        Assert.Equal(1, exitCode);
        Assert.Equal(text, Read(sandbox, "a.yaml"));
        Assert.Contains("(syntax)", Out(sandbox));
        Assert.DoesNotContain("Fixed", Out(sandbox));
    }

    /// <summary>
    ///     Test that a missing path is a failure on stderr that does not stop the other paths.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_MissingPath_ReportsFailureAndFixesOtherPaths()
    {
        // Arrange: a file with a problem, and a path that does not exist
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("nope.yaml", "a.yaml");

        // Assert: the failure is on stderr, the exit code is 1, and the other file is fixed
        Assert.Equal(1, exitCode);
        Assert.Contains("nope.yaml: no such file or directory", sandbox.Error);
        Assert.Equal(LintSandbox.CleanYaml, Read(sandbox, "a.yaml"));
    }

    /// <summary>
    ///     Test that a file that cannot be written is a failure, on Windows where a read-only attribute stops the write.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_ReadOnlyFile_ReportsCannotWriteTheFile()
    {
        // Arrange: a read-only file with a problem (only Windows rejects the write for the attribute)
        Assert.SkipUnless(OperatingSystem.IsWindows(), "A read-only attribute stops the write on Windows only");
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        var path = sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        File.SetAttributes(path, FileAttributes.ReadOnly);

        try
        {
            // Act: execute the operation being tested
            var exitCode = Fix("a.yaml");

            // Assert: the failure is reported, the exit code is 1, and the file is as it was
            Assert.Equal(1, exitCode);
            Assert.Contains("a.yaml: cannot write the file", sandbox.Error);
            Assert.Equal(LintSandbox.TrailingSpacesYaml, File.ReadAllText(path));
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }
    }

    /// <summary>
    ///     Test that the line endings and the byte order mark of a file survive the fix.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_CrLfFileWithByteOrderMark_KeepsEncodingAndLineEndings()
    {
        // Arrange: a UTF-8 file with a byte order mark, CRLF line endings, and trailing spaces
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  new-lines: disable\n");
        var path = Path.Combine(sandbox.Root, "a.yaml");
        byte[] original = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes("---\r\nkey: v\u00e4lue  \r\n")];
        byte[] expected = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes("---\r\nkey: v\u00e4lue\r\n")];
        File.WriteAllBytes(path, original);

        // Act: execute the operation being tested
        var exitCode = Fix("a.yaml");

        // Assert: only the spaces are gone
        Assert.Equal(0, exitCode);
        Assert.Equal(expected, File.ReadAllBytes(path));
    }

    /// <summary>
    ///     Test that a rule that the configuration disables is not fixed.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_DisabledRule_IsNotFixed()
    {
        // Arrange: a file with trailing spaces and a configuration that disables the rule
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("-d", "{extends: default, rules: {trailing-spaces: disable}}", "a.yaml");

        // Assert: nothing changed and nothing is reported
        Assert.Equal(0, exitCode);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, Read(sandbox, "a.yaml"));
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that a file that the ignore patterns of the configuration cover is not fixed.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_IgnoredFile_IsNotFixed()
    {
        // Arrange: two files with a problem, one of them ignored by the configuration file
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "---\nextends: default\nignore: |\n  skipped.yaml\n");
        sandbox.Write("skipped.yaml", LintSandbox.TrailingSpacesYaml);
        sandbox.Write("fixed.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested without paths
        var exitCode = Fix();

        // Assert: only the file that is not ignored changed
        Assert.Equal(0, exitCode);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, Read(sandbox, "skipped.yaml"));
        Assert.Equal(LintSandbox.CleanYaml, Read(sandbox, "fixed.yaml"));
    }

    /// <summary>
    ///     Test that a directive comment that disables a rule for a line keeps that line from being fixed.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_DisableLineDirective_IsNotFixed()
    {
        // Arrange: trailing spaces on a line with a disable-line directive and on a line without
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write(
            "a.yaml",
            "---\nkeep: 1  # yamllint disable-line rule:trailing-spaces\u0020\u0020\nfix: 2\u0020\u0020\n");

        // Act: execute the operation being tested
        var exitCode = Fix("a.yaml");

        // Assert: only the second line was fixed
        Assert.Equal(0, exitCode);
        Assert.Equal(
            "---\nkeep: 1  # yamllint disable-line rule:trailing-spaces\u0020\u0020\nfix: 2\n",
            Read(sandbox, "a.yaml"));
    }

    /// <summary>
    ///     Test that the JSON report of a fix run has the fix object and a boolean fixable for every problem.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_JsonFormat_ReportsFixObjectAndFixableProblems()
    {
        // Arrange: a fixable problem and a remaining one
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LongKeyYaml);
        sandbox.Write("clean.yaml", LintSandbox.CleanYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("-f", "json", "a.yaml", "clean.yaml");

        // Assert: the fix object lists the changed file only, and the remaining problem cannot be fixed
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var root = document.RootElement;
        Assert.Equal(1, root.GetProperty("summary").GetProperty("exitCode").GetInt32());
        Assert.Equal(2, root.GetProperty("summary").GetProperty("filesChecked").GetInt32());

        var fix = root.GetProperty("fix");
        Assert.False(fix.GetProperty("dryRun").GetBoolean());
        Assert.Equal(1, fix.GetProperty("filesChanged").GetInt32());
        Assert.Equal(1, fix.GetProperty("applied").GetInt32());
        var file = Assert.Single(fix.GetProperty("files").EnumerateArray());
        Assert.Equal("a.yaml", file.GetProperty("file").GetString());
        Assert.True(file.GetProperty("changed").GetBoolean());
        Assert.True(file.GetProperty("written").GetBoolean());
        Assert.Equal(1, file.GetProperty("applied").GetInt32());
        Assert.Equal(1, file.GetProperty("passes").GetInt32());
        Assert.False(file.GetProperty("reachedPassLimit").GetBoolean());
        Assert.Equal(0, file.GetProperty("refused").GetArrayLength());
        Assert.False(file.TryGetProperty("diff", out _));

        var problem = Assert.Single(root.GetProperty("problems").EnumerateArray());
        Assert.Equal("line-length", problem.GetProperty("rule").GetString());
        Assert.Equal(JsonValueKind.False, problem.GetProperty("fixable").ValueKind);
    }

    /// <summary>
    ///     Test that the JSON report of a dry run has the diff and says that nothing was written.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_JsonFormatDryRun_ReportsDiffAndNothingWritten()
    {
        // Arrange: a file with one fixable problem
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("--dry-run", "-f", "json", "a.yaml");

        // Assert: the report is one JSON object with the diff, and the file is unchanged
        Assert.Equal(1, exitCode);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, Read(sandbox, "a.yaml"));
        using var document = JsonDocument.Parse(sandbox.Output);
        var root = document.RootElement;
        Assert.Equal(1, root.GetProperty("summary").GetProperty("exitCode").GetInt32());
        var fix = root.GetProperty("fix");
        Assert.True(fix.GetProperty("dryRun").GetBoolean());
        Assert.Equal(1, fix.GetProperty("filesChanged").GetInt32());
        var file = Assert.Single(fix.GetProperty("files").EnumerateArray());
        Assert.True(file.GetProperty("changed").GetBoolean());
        Assert.False(file.GetProperty("written").GetBoolean());
        Assert.Equal(
            "--- a/a.yaml\n+++ b/a.yaml\n@@ -1,3 +1,3 @@\n ---\n-key: value\u0020\u0020\u0020\n+key: value\n other: value\n",
            file.GetProperty("diff").GetString());
    }

    /// <summary>
    ///     Test that the JSON report lists a refused fix with its reason and a fixable problem that is left.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_JsonFormatRefusedFix_ListsRefusedFix()
    {
        // Arrange: a file where the fix of the second marker is refused
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", TwoDocumentsFixedYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("-f", "json", "-d", ForbidDocumentStartData, "a.yaml");

        // Assert: the file is listed because of the refusal, although it did not change
        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var file = Assert.Single(document.RootElement.GetProperty("fix").GetProperty("files").EnumerateArray());
        Assert.False(file.GetProperty("changed").GetBoolean());
        var refused = Assert.Single(file.GetProperty("refused").EnumerateArray());
        Assert.Equal("document-start", refused.GetProperty("rule").GetString());
        Assert.Equal(2, refused.GetProperty("line").GetInt32());
        Assert.Equal(1, refused.GetProperty("column").GetInt32());
        Assert.Equal("found forbidden document start \"---\"", refused.GetProperty("message").GetString());
        Assert.Equal(
            "the fix would change the data that the file loads to",
            refused.GetProperty("reason").GetString());
        Assert.True(Assert.Single(document.RootElement.GetProperty("problems").EnumerateArray())
            .GetProperty("fixable").GetBoolean());
    }

    /// <summary>
    ///     Test that a problem that has no fix at all is not fixable in the JSON report.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_JsonFormatForbiddenBraces_ProblemIsNotFixable()
    {
        // Arrange: a flow mapping that the configuration forbids
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", "---\nkey: {a: 1}\n");

        // Act: execute the operation being tested
        var exitCode = Fix("-f", "json", "-d", ForbidBracesData, "a.yaml");

        // Assert: the problem is there and has no fix
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var problem = Assert.Single(document.RootElement.GetProperty("problems").EnumerateArray());
        Assert.Equal("braces", problem.GetProperty("rule").GetString());
        Assert.Equal(JsonValueKind.False, problem.GetProperty("fixable").ValueKind);
        Assert.Equal(0, document.RootElement.GetProperty("fix").GetProperty("files").GetArrayLength());
    }

    /// <summary>
    ///     Test that the parsable format prints the remaining problems in its usual shape after the fix lines.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_ParsableFormat_ReportsRemainingProblemsOneLineEach()
    {
        // Arrange: a fixable problem and a forbidden flow mapping
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", "---\nkey: {a: 1}\u0020\u0020\n");

        // Act: execute the operation being tested
        var exitCode = Fix("-f", "parsable", "-d", ForbidBracesData, "a.yaml");

        // Assert: the remaining problem is one line, and the standard summary is absent
        Assert.Equal(1, exitCode);
        var output = Out(sandbox);
        Assert.Contains("a.yaml: fixed 1 problem (trailing-spaces 1)\n", output);
        Assert.Contains("a.yaml:2:7: [error] forbidden flow mapping (braces)\n", output);
        Assert.DoesNotContain("Rule help", output);
    }

    /// <summary>
    ///     Test that the GitHub format prints the remaining problems as workflow commands.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_GitHubFormat_ReportsRemainingProblemsAsAnnotations()
    {
        // Arrange: a fixable problem and a forbidden flow mapping
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", "---\nkey: {a: 1}\u0020\u0020\n");

        // Act: execute the operation being tested
        var exitCode = Fix("-f", "github", "-d", ForbidBracesData, "a.yaml");

        // Assert: the remaining problem is an error annotation, and the standard summary is absent
        Assert.Equal(1, exitCode);
        var output = Out(sandbox);
        Assert.Contains("::error file=a.yaml,line=2,col=7,title=braces::forbidden flow mapping (braces)\n", output);
        Assert.DoesNotContain("Rule help", output);
    }

    /// <summary>
    ///     Test that silent mode hides the console output of a fix run but still fixes, logs, and sets the exit code.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_SilentWithLog_FixesHidesConsoleOutputAndLogsReport()
    {
        // Arrange: a file with a problem and a log file
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        var log = Path.Combine(sandbox.Root, "fix.log");

        // Act: execute the operation being tested
        var exitCode = Fix("--silent", "--log", log, "a.yaml");

        // Assert: the console is empty, the file is fixed, and the log has the report
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, sandbox.Output);
        Assert.Equal(string.Empty, sandbox.Error);
        Assert.Equal(LintSandbox.CleanYaml, Read(sandbox, "a.yaml"));
        var logText = File.ReadAllText(log).ReplaceLineEndings("\n");
        Assert.Contains("a.yaml: fixed 1 problem (trailing-spaces 1)\nFixed 1 problem in 1 file.\n", logText);
    }

    /// <summary>
    ///     Test that a canceled run reports the cancellation as a failure and changes no file.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_CanceledToken_ReportsCancellationAndExitsOne()
    {
        // Arrange: a file with a problem and a token that is already canceled
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        using var context = Context.Create(["--fix", "a.yaml"]);

        // Act: execute the operation being tested
        LintCommand.RunWithCancellation(context, cancellation.Token);

        // Assert: the message is on stderr, the run failed, and the file is as it was
        Assert.Equal(1, context.ExitCode);
        Assert.Contains("The fix run was canceled.", sandbox.Error);
        Assert.Equal(LintSandbox.TrailingSpacesYaml, Read(sandbox, "a.yaml"));
    }

    /// <summary>
    ///     Test that a configuration failure is reported in the JSON report of a fix run, without a fix object.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_ConfigurationFailureWithJson_ListsFailureAndChangesNothing()
    {
        // Arrange: a file with a problem and a configuration file that does not exist
        using var sandbox = new LintSandbox();
        sandbox.Write("a.yaml", LintSandbox.TrailingSpacesYaml);

        // Act: execute the operation being tested
        var exitCode = Fix("-f", "json", "-c", "missing.yaml", "a.yaml");

        // Assert: the report lists the failure, there is no fix object, and the file is as it was
        Assert.Equal(1, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var failure = Assert.Single(document.RootElement.GetProperty("failures").EnumerateArray());
        Assert.Equal("configuration", failure.GetProperty("kind").GetString());
        Assert.False(document.RootElement.TryGetProperty("fix", out _));
        Assert.Equal(LintSandbox.TrailingSpacesYaml, Read(sandbox, "a.yaml"));
    }

    /// <summary>
    ///     Test that a run that finds no YAML files says so and succeeds, with and without a dry run.
    /// </summary>
    /// <param name="dryRun">Whether the run is a dry run.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FixCommand_RunAsync_NoYamlFiles_WritesNoteAndExitsZero(bool dryRun)
    {
        // Arrange: an empty folder to name as the path
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        Directory.CreateDirectory(Path.Combine(sandbox.Root, "empty"));

        // Act: execute the operation being tested
        var exitCode = dryRun ? Fix("--dry-run", "empty") : Fix("empty");

        // Assert: the same note as a lint run, on stderr, and no failure
        Assert.Equal(0, exitCode);
        Assert.Contains("No YAML files were found.", sandbox.Error);
        Assert.Equal(string.Empty, sandbox.Output);
    }

    /// <summary>
    ///     Test that a plain fix leaves the files that only unsafe fixes could change, reports the problems, and says
    ///     how many could be fixed with the unsafe fixes.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_UnsafeProblemsWithoutUnsafeFixes_LeavesFileAndReportsHowToFixThem()
    {
        // Arrange: a file with a truthy word, an octal number, and keys out of order
        const string yaml = "---\nb: yes\na: 010\n";
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  octal-values: enable\n  key-ordering: enable\n");
        sandbox.Write("a.yaml", yaml);

        // Act: fix without the unsafe fixes
        var exitCode = Fix("a.yaml");

        // Assert: the file is unchanged, the problems remain, and the summary names the option
        var output = Out(sandbox);
        Assert.Equal(1, exitCode);
        Assert.Equal(yaml, Read(sandbox, "a.yaml"));
        Assert.Contains("(truthy)", output);
        Assert.Contains("3 problems can also be fixed with --unsafe-fixes", output);
    }

    /// <summary>
    ///     Test that the unsafe fixes are applied only when the option is given, also in a dry run.
    /// </summary>
    /// <param name="dryRun">Whether the run is a dry run.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FixCommand_RunAsync_UnsafeFixes_AreAppliedOnlyWithTheOption(bool dryRun)
    {
        // Arrange: a file with a truthy word, an octal number, and keys out of order
        const string yaml = "---\nb: yes\na: 010\n";
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", "extends: default\nrules:\n  octal-values: enable\n  key-ordering: enable\n");
        sandbox.Write("a.yaml", yaml);

        // Act: fix with the unsafe fixes
        var exitCode = dryRun ? Fix("--unsafe-fixes", "--dry-run", "a.yaml") : Fix("--unsafe-fixes", "a.yaml");

        // Assert: the values are rewritten and the keys sorted, or only previewed in a dry run
        var output = Out(sandbox);
        Assert.Equal(dryRun ? 1 : 0, exitCode);
        Assert.Equal(dryRun ? yaml : "---\na: 8\nb: true\n", Read(sandbox, "a.yaml"));
        Assert.Contains(dryRun ? "would fix" : "fixed", output);
        Assert.DoesNotContain("--unsafe-fixes", output);
    }

    /// <summary>
    ///     Test that the repeated key of issue 19 is left alone by a fix, with and without the unsafe fixes, that
    ///     the other fixes are made, and that the exit code stays 1.
    /// </summary>
    /// <param name="unsafeFixes">Whether the unsafe fixes are enabled.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FixCommand_RunAsync_RepeatedKey_IsNeverFixedAndExitsOne(bool unsafeFixes)
    {
        // Arrange: the file of the issue
        const string yaml = "tools:\n  - name: one\nother: 1\ntools:\n  - name: two\n";
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", yaml);

        // Act: fix, with the JSON report
        var exitCode = unsafeFixes ? Fix("--unsafe-fixes", "-f", "json", "a.yaml") : Fix("-f", "json", "a.yaml");

        // Assert: only the document start was added, the repeated key is still reported and not fixable, exit code 1
        Assert.Equal(1, exitCode);
        Assert.Equal("---\n" + yaml, Read(sandbox, "a.yaml"));
        using var document = JsonDocument.Parse(sandbox.Output);
        var problem = Assert.Single(document.RootElement.GetProperty("problems").EnumerateArray());
        Assert.Equal("key-duplicates", problem.GetProperty("rule").GetString());
        Assert.Equal(JsonValueKind.False, problem.GetProperty("fixable").ValueKind);
        Assert.Equal(JsonValueKind.False, problem.GetProperty("unsafeFixable").ValueKind);
        Assert.Equal(0, document.RootElement.GetProperty("summary").GetProperty("unsafeFixable").GetInt32());
    }

    /// <summary>
    ///     Test that the JSON report says for each problem whether it is fixable, or fixable only with the unsafe
    ///     fixes, and counts the latter in the summary.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_JsonFormatUnsafeProblem_ReportsUnsafeFixable()
    {
        // Arrange: a file with a truthy word only
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", "---\na: yes\n");

        // Act: fix with the JSON report
        var exitCode = Fix("-f", "json", "a.yaml");

        // Assert: the warning stays, is not fixable, and is fixable with the unsafe fixes
        Assert.Equal(0, exitCode);
        using var document = JsonDocument.Parse(sandbox.Output);
        var problem = Assert.Single(document.RootElement.GetProperty("problems").EnumerateArray());
        Assert.Equal("truthy", problem.GetProperty("rule").GetString());
        Assert.Equal(JsonValueKind.False, problem.GetProperty("fixable").ValueKind);
        Assert.Equal(JsonValueKind.True, problem.GetProperty("unsafeFixable").ValueKind);
        Assert.Equal(1, document.RootElement.GetProperty("summary").GetProperty("unsafeFixable").GetInt32());
    }

    /// <summary>
    ///     Test that a long line in a literal block scalar is left as it is, with a note on stderr that gives the
    ///     reason, and that the remaining problem makes the run exit 1.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_LiteralBlockLongLine_PrintsTheReasonAndExitsOne()
    {
        // Arrange: the literal block of issue 21, with a line of 129 characters
        var yaml = "---\njustification: |\n  YAML, Markdown, and spelling quality enforcement depends on the linting and\n"
            + "  fixing capabilities of YamlLint, LintMark, and TextLint. This grouping requirement links those OTS "
            + "requirements to the root\n  so they participate in orphan detection.\n";
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", yaml);

        // Act: fix with a limit of 120
        var exitCode = Fix("-d", "{extends: default, rules: {line-length: {max: 120}}}", "a.yaml");

        // Assert: unchanged, the note gives the reason, and the problem remains
        Assert.Equal(1, exitCode);
        Assert.Equal(yaml, Read(sandbox, "a.yaml"));
        Assert.Equal(
            "a.yaml:4:121: not fixed (line-length): cannot shorten without changing how the value is written; "
                + "reflow by hand, or use `>` if the line breaks don't matter\n",
            sandbox.Error.ReplaceLineEndings("\n"));
        Assert.Contains("(line-length)", Out(sandbox));
    }

    /// <summary>
    ///     Test that the line of issue 22, a SHA-pinned action with its version comment, is left as it is with the
    ///     comment on its line, and is reported with the reason.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_ShaPinnedUsesWithComment_KeepsTheCommentAndPrintsTheReason()
    {
        // Arrange: a workflow step that is too long for 80 columns, with a version comment behind the action
        const string yaml = "---\nsteps:\n  - uses: actions/some-long-owner-name/some-long-action-name@"
            + "0123456789abcdef0123456789abcdef01234567  # v4.1.1\n";
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", DefaultConfiguration);
        sandbox.Write("a.yaml", yaml);

        // Act: fix with the default settings
        var exitCode = Fix("a.yaml");

        // Assert: unchanged, and the note says that the comment stays on its line
        Assert.Equal(1, exitCode);
        Assert.Equal(yaml, Read(sandbox, "a.yaml"));
        Assert.Contains("a.yaml:3:81: not fixed (line-length): the line has a comment behind it, and a comment is never moved off its line",
            sandbox.Error.ReplaceLineEndings("\n"));
    }

    /// <summary>
    ///     Test that a quoted value with line breaks that only a fold can shorten is left by a plain fix, which says
    ///     that the unsafe fixes can fix it, and becomes a folded block with them.
    /// </summary>
    [Fact]
    public void FixCommand_RunAsync_UnsafeFixes_FoldsQuotedValueWithLineFeeds()
    {
        // Arrange: two long words joined by an escaped line feed, with long words not allowed and a limit of 40
        var yaml = "---\nk: \"" + new string('a', 30) + "\\n" + new string('b', 30) + "\"\n";
        const string configuration =
            "extends: default\nrules:\n  line-length:\n    max: 40\n    allow-non-breakable-words: false\n";
        using var sandbox = new LintSandbox();
        sandbox.Write(".yamllint.yaml", configuration);
        sandbox.Write("a.yaml", yaml);

        // Act: fix without and then with the unsafe fixes
        var plainExitCode = Fix("a.yaml");
        var plainOutput = Out(sandbox);
        var unsafeExitCode = Fix("--unsafe-fixes", "a.yaml");

        // Assert: the plain run leaves the file and names the option; the unsafe run writes the folded block
        Assert.Equal(1, plainExitCode);
        Assert.Contains("1 problem can also be fixed with --unsafe-fixes", plainOutput);
        Assert.Equal(0, unsafeExitCode);
        Assert.Equal("---\nk: >-\n  " + new string('a', 30) + "\n\n  " + new string('b', 30) + "\n", Read(sandbox, "a.yaml"));
    }
}
