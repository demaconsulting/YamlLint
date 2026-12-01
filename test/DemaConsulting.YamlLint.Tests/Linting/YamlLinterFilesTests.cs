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
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Linting;

/// <summary>
///     Unit tests for <see cref="YamlLinter.LintFilesAsync"/>.
/// </summary>
public class YamlLinterFilesTests
{
    /// <summary>
    ///     A line with a trailing space, which the default settings report as one problem.
    /// </summary>
    private static readonly string BadContent = Yaml.Lines("a: 1" + Yaml.Spaces(1));

    /// <summary>
    ///     A document that complies with the default settings.
    /// </summary>
    private static readonly string GoodContent = Yaml.Lines("a: 1");

    /// <summary>
    ///     Lints the files of a request with the cancellation token of the running test.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The result.</returns>
    private static Task<LintResult> LintAsync(LintFilesRequest request) =>
        YamlLinter.LintFilesAsync(request, TestContext.Current.CancellationToken);

    /// <summary>
    ///     Starts linting and discards the task, to test the exceptions that the call itself throws.
    /// </summary>
    /// <param name="request">The request.</param>
    private static void StartLint(LintFilesRequest request) => _ = LintAsync(request);

    /// <summary>
    ///     Creates a request for the default settings in a working directory.
    /// </summary>
    /// <param name="workingDirectory">The working directory.</param>
    /// <returns>The request.</returns>
    private static LintFilesRequest DefaultRequest(string workingDirectory) =>
        new() { Settings = YamlLintSettings.Default, WorkingDirectory = workingDirectory };

    /// <summary>
    ///     Validates that a directory is walked, YAML files are selected, and problems carry display paths.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_Directory_LintsYamlFilesWithDisplayPaths()
    {
        // Arrange: a tree with two YAML files and a file that is not YAML
        using var temp = new TempDirectory();
        temp.WriteFile("b.yaml", BadContent);
        temp.WriteFile("sub/a.yml", BadContent);
        temp.WriteFile("notes.txt", BadContent);

        // Act: lint the working directory
        var result = await LintAsync(DefaultRequest(temp.Path));

        // Assert: both YAML files are checked, in selection order, with relative display paths
        Assert.Multiple(
            () => Assert.Equal(2, result.FilesChecked),
            () => Assert.Equal(["b.yaml", "sub/a.yml"], result.Problems.Select(p => p.FilePath)),
            () => Assert.Equal(2, result.ErrorCount),
            () => Assert.Empty(result.Failures));
    }

    /// <summary>
    ///     Validates that the top-level ignore patterns and the YAML file patterns of the settings select files.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_IgnoreAndYamlFiles_SelectFiles()
    {
        // Arrange: a generated directory that is ignored and a file with a custom extension that is selected
        using var temp = new TempDirectory();
        temp.WriteFile("generated/a.yaml", BadContent);
        temp.WriteFile("b.yaml", BadContent);
        temp.WriteFile("c.cfg", BadContent);
        var settings = YamlLintSettings.Default with
        {
            Ignore = IgnorePatternSet.Parse("generated/"),
            YamlFiles = ["*.cfg"]
        };

        // Act: lint
        var result = await LintAsync(new LintFilesRequest { Settings = settings, WorkingDirectory = temp.Path });

        // Assert: only the custom-extension file is linted
        Assert.Equal(["c.cfg"], result.Problems.Select(p => p.FilePath));
    }

    /// <summary>
    ///     Validates that the ignore patterns are relative to the settings root.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_SettingsRoot_IsBaseOfIgnorePatterns()
    {
        // Arrange: an anchored ignore pattern that matches only below the settings root
        using var temp = new TempDirectory();
        temp.WriteFile("project/skip/a.yaml", BadContent);
        temp.WriteFile("project/keep/b.yaml", BadContent);
        var request = new LintFilesRequest
        {
            Settings = YamlLintSettings.Default with { Ignore = IgnorePatternSet.Parse("/skip/") },
            WorkingDirectory = temp.Path,
            SettingsRoot = temp.Combine("project"),
            Paths = [temp.Combine("project")]
        };

        // Act: lint
        var result = await LintAsync(request);

        // Assert: the file below skip is ignored and the other is linted
        Assert.Equal(["project/keep/b.yaml"], result.Problems.Select(p => p.FilePath));
    }

    /// <summary>
    ///     Validates that the ignore patterns of a rule are relative to the settings root and never apply
    ///     to a file outside of it.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_RuleIgnore_RelativeToRootAndNeverOutsideIt()
    {
        // Arrange: a rule that ignores all YAML files, with the root at project
        using var temp = new TempDirectory();
        temp.WriteFile("project/inside.yaml", BadContent);
        temp.WriteFile("outside.yaml", BadContent);
        var settings = YamlLintSettings.Default.WithRule(
            "trailing-spaces",
            RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("*.yaml") });
        var request = new LintFilesRequest
        {
            Settings = settings,
            WorkingDirectory = temp.Path,
            SettingsRoot = temp.Combine("project"),
            Paths = [temp.Combine("project/inside.yaml"), temp.Combine("outside.yaml")]
        };

        // Act: lint both files
        var result = await LintAsync(request);

        // Assert: the file inside the root is skipped by the rule, the file outside is not
        Assert.Equal(["outside.yaml"], result.Problems.Select(p => p.FilePath));
    }

    /// <summary>
    ///     Validates that a missing path and an invalid file are failures and the other files are still linted.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_MissingPathAndInvalidEncoding_AreFailuresAndRunContinues()
    {
        // Arrange: a missing path, a file that is not UTF-8, and a good and a bad file
        using var temp = new TempDirectory();
        await File.WriteAllBytesAsync(temp.Combine("binary.yaml"), [0x61, 0x3A, 0x20, 0xFF, 0xFE, 0x80, 0x0A], TestContext.Current.CancellationToken);
        temp.WriteFile("bad.yaml", BadContent);
        temp.WriteFile("good.yaml", GoodContent);
        var request = DefaultRequest(temp.Path) with { Paths = ["missing.yaml", temp.Path] };

        // Act: lint
        var result = await LintAsync(request);

        // Assert: the missing path comes first, then the file that could not be decoded; two files were checked
        Assert.Multiple(
            () => Assert.Equal(["missing.yaml", "binary.yaml"], result.Failures.Select(f => f.Path)),
            () => Assert.Contains("UTF-8", result.Failures[1].Message),
            () => Assert.Equal(2, result.FilesChecked),
            () => Assert.Equal(["bad.yaml"], result.Problems.Select(p => p.FilePath)));
    }

    /// <summary>
    ///     Validates that a file that cannot be read is a failure.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_LockedFile_IsFailure()
    {
        // Arrange: a file that another stream holds open exclusively
        using var temp = new TempDirectory();
        var path = temp.WriteFile("locked.yaml", GoodContent);
        temp.WriteFile("good.yaml", GoodContent);
        using var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        // Act: lint
        var result = await LintAsync(DefaultRequest(temp.Path));

        // Assert: the locked file is a failure with the display path, and the other file is checked
        var failure = Assert.Single(result.Failures);
        Assert.Multiple(
            () => Assert.Equal("locked.yaml", failure.Path),
            () => Assert.StartsWith("cannot read the file", failure.Message),
            () => Assert.Equal(1, result.FilesChecked));
    }

    /// <summary>
    ///     Validates that UTF-16 files with a byte order mark are linted.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_Utf16FileWithMark_IsLinted()
    {
        // Arrange: a UTF-16 file with a mark and a trailing space
        using var temp = new TempDirectory();
        var encoding = new UnicodeEncoding(false, true);
        await File.WriteAllBytesAsync(
            temp.Combine("u16.yaml"),
            [.. encoding.GetPreamble(), .. encoding.GetBytes(BadContent)],
            TestContext.Current.CancellationToken);

        // Act: lint
        var result = await LintAsync(DefaultRequest(temp.Path));

        // Assert: the problem is found at the right column, with no mark in the way
        Assert.Equal([(1, 5, "trailing-spaces")], result.Problems.Select(p => (p.Line, p.Column, p.RuleId)));
    }

    /// <summary>
    ///     Validates that a UTF-8 file with a byte order mark is linted without the mark shifting columns.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_Utf8FileWithMark_ColumnsAreNotShifted()
    {
        // Arrange: a UTF-8 file with a mark and a trailing space
        using var temp = new TempDirectory();
        await File.WriteAllBytesAsync(
            temp.Combine("u8.yaml"),
            [.. new UTF8Encoding(true).GetPreamble(), .. Encoding.UTF8.GetBytes(BadContent)],
            TestContext.Current.CancellationToken);

        // Act: lint
        var result = await LintAsync(DefaultRequest(temp.Path));

        // Assert: the column is the same as without the mark
        Assert.Equal([(1, 5)], result.Problems.Select(p => (p.Line, p.Column)));
    }

    /// <summary>
    ///     Validates that the order of the problems follows the selection order and does not change between runs.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_TwoRuns_GiveSameOrderedProblems()
    {
        // Arrange: files in several directories, each with a problem
        using var temp = new TempDirectory();
        foreach (var name in new[] { "z.yaml", "a/b.yaml", "a.yaml", "m/n/o.yaml" })
        {
            temp.WriteFile(name, BadContent);
        }

        // Act: lint twice
        var first = await LintAsync(DefaultRequest(temp.Path));
        var second = await LintAsync(DefaultRequest(temp.Path));

        // Assert: the order is the ordinal order of the paths and both runs agree
        Assert.Multiple(
            () => Assert.Equal(["a.yaml", "a/b.yaml", "m/n/o.yaml", "z.yaml"], first.Problems.Select(p => p.FilePath)),
            () => Assert.Equal(first.Problems, second.Problems));
    }

    /// <summary>
    ///     Validates that a file named explicitly is linted even when it does not match the YAML file patterns.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_ExplicitFile_IsLintedWhateverItsName()
    {
        // Arrange: a file with an unusual name, named on the command line
        using var temp = new TempDirectory();
        temp.WriteFile("workflow.txt", BadContent);
        var request = DefaultRequest(temp.Path) with { Paths = ["workflow.txt"] };

        // Act: lint
        var result = await LintAsync(request);

        // Assert: the file is checked
        Assert.Equal(["workflow.txt"], result.Problems.Select(p => p.FilePath));
    }

    /// <summary>
    ///     Validates that a canceled token stops the run with an operation canceled exception.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_CanceledToken_ThrowsOperationCanceledException()
    {
        // Arrange: a file to lint and a token that is already canceled
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", BadContent);
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        // Act and assert: the run is canceled
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => YamlLinter.LintFilesAsync(DefaultRequest(temp.Path), source.Token));
    }

    /// <summary>
    ///     Validates that invalid rule options are reported by the call itself, before any file is read.
    /// </summary>
    [Fact]
    public void YamlLinter_LintFilesAsync_InvalidRuleOptions_ThrowsArgumentExceptionFromCall()
    {
        // Arrange: settings with an invalid option and a request that would otherwise lint nothing
        var settings = YamlLintSettings.Default.WithRule(
            "empty-lines",
            RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(-5))));
        var request = new LintFilesRequest { Settings = settings, WorkingDirectory = Path.GetTempPath() };

        // Act and assert: the call throws, not the returned task
        var exception = Assert.Throws<ArgumentException>(() => StartLint(request));
        Assert.Contains("empty-lines", exception.Message);
    }

    /// <summary>
    ///     Validates that null arguments are rejected by the call.
    /// </summary>
    [Fact]
    public void YamlLinter_LintFilesAsync_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a request without settings
        var request = new LintFilesRequest { Settings = null! };

        // Act and assert: a null request and null settings are rejected by the call, and a null path list
        // or a null path is rejected when it is assigned to the request
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => StartLint(null!)),
            () => Assert.Throws<ArgumentNullException>(() => StartLint(request)),
            () => Assert.Throws<ArgumentNullException>(() => new LintFilesRequest { Settings = YamlLintSettings.Default, Paths = null! }),
            () => Assert.Throws<ArgumentNullException>(() => new LintFilesRequest { Settings = YamlLintSettings.Default, Paths = [null!] }));
    }

    /// <summary>
    ///     Validates that a request copies the list of paths that is assigned to it, so that changing the
    ///     caller's list later does not change the run, and that the list of the request is read-only.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_RequestPaths_AreCopiedAndReadOnly()
    {
        // Arrange: two files, and a caller-owned list that names the first
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", BadContent);
        temp.WriteFile("b.yaml", BadContent);
        var paths = new List<string> { "a.yaml" };
        var request = new LintFilesRequest { Settings = YamlLintSettings.Default, WorkingDirectory = temp.Path, Paths = paths };

        // Act: change the caller's list, try to change the request's list, and lint
        paths.Add("b.yaml");
        var requestPaths = (ICollection<string>)request.Paths;
        var result = await LintAsync(request);

        // Assert: the run used the list as it was assigned, and the list refuses changes
        Assert.Multiple(
            () => Assert.Equal(["a.yaml"], request.Paths),
            () => Assert.True(requestPaths.IsReadOnly),
            () => Assert.Throws<NotSupportedException>(() => requestPaths.Add("c.yaml")),
            () => Assert.Equal(["a.yaml"], result.Problems.Select(p => p.FilePath)));
    }

    /// <summary>
    ///     Validates that problems and failures of a run are ordered as the files were selected and that
    ///     failures that selection found come before failures that reading found.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_Failures_ListSelectionFailuresBeforeReadFailures()
    {
        // Arrange: a file that cannot be decoded named before a path that does not exist
        using var temp = new TempDirectory();
        await File.WriteAllBytesAsync(temp.Combine("binary.yaml"), [0x80, 0x81, 0x0A], TestContext.Current.CancellationToken);

        // Act: lint both
        var result = await LintAsync(new LintFilesRequest
        {
            Settings = YamlLintSettings.Default,
            WorkingDirectory = temp.Path,
            Paths = ["binary.yaml", "missing.yaml"]
        });

        // Assert: the selection failure comes first even though its path was named second
        Assert.Equal(["missing.yaml", "binary.yaml"], result.Failures.Select(f => f.Path));
    }

    /// <summary>
    ///     Validates that a file without any problem is counted as checked.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_CleanFile_IsCountedAsChecked()
    {
        // Arrange: a clean file
        using var temp = new TempDirectory();
        temp.WriteFile("good.yaml", GoodContent);

        // Act: lint
        var result = await LintAsync(DefaultRequest(temp.Path));

        // Assert: one file checked and no problem
        Assert.Multiple(
            () => Assert.Equal(1, result.FilesChecked),
            () => Assert.Empty(result.Problems));
    }

    /// <summary>
    ///     Validates that a syntax error and a line rule problem of a file are both reported.
    /// </summary>
    [Fact]
    public async Task YamlLinter_LintFilesAsync_InvalidYamlFile_ReportsSyntaxAndLineRuleProblems()
    {
        // Arrange: a file with a syntax error and a trailing space
        using var temp = new TempDirectory();
        temp.WriteFile("broken.yaml", Yaml.Lines("a:", "  b: 1" + Yaml.Spaces(1), " c: 2"));

        // Act: lint
        var result = await LintAsync(DefaultRequest(temp.Path));

        // Assert: the trailing space on line 2 and the syntax error on line 3 are reported in order
        Assert.Equal(
            [(2, "trailing-spaces"), (3, "syntax")],
            result.Problems.Select(p => (p.Line, p.RuleId)));
    }
}
