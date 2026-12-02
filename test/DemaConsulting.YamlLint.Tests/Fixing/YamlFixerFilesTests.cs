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

using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Unit tests for <see cref="YamlFixer.FixFilesAsync"/>.
/// </summary>
public class YamlFixerFilesTests
{
    /// <summary>
    ///     A line with trailing spaces, which the trailing-spaces rule fixes.
    /// </summary>
    private static readonly string BadContent = Yaml.Lines("a: 1" + Yaml.Spaces(2));

    /// <summary>
    ///     The content of <see cref="BadContent"/> after fixing.
    /// </summary>
    private static readonly string GoodContent = Yaml.Lines("a: 1");

    /// <summary>
    ///     Fixes the files of a request with the cancellation token of the running test.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The result.</returns>
    private static Task<FixResult> FixAsync(FixFilesRequest request) =>
        YamlFixer.FixFilesAsync(request, TestContext.Current.CancellationToken);

    /// <summary>
    ///     Starts fixing and discards the task, to test the exceptions that the call itself throws.
    /// </summary>
    /// <param name="request">The request.</param>
    private static void StartFix(FixFilesRequest request) => _ = FixAsync(request);

    /// <summary>
    ///     Creates a request that enables the trailing-spaces rule only.
    /// </summary>
    /// <param name="workingDirectory">The working directory.</param>
    /// <returns>The request.</returns>
    private static FixFilesRequest TrailingSpacesRequest(string workingDirectory) =>
        new() { Settings = FixSupport.Only("trailing-spaces"), WorkingDirectory = workingDirectory };

    /// <summary>
    ///     Reads the bytes of a file.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Bytes(string path) => File.ReadAllBytes(path);

    /// <summary>
    ///     Lists the names of the files in a directory, hidden ones included.
    /// </summary>
    /// <param name="directory">The directory.</param>
    /// <returns>The names, sorted.</returns>
    private static string[] NamesIn(string directory) =>
        [.. Directory.GetFiles(directory).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)];

    /// <summary>
    ///     Validates that a changed file is written and reported as written.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_ChangedFile_IsWritten()
    {
        // Arrange: a file with trailing spaces
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", BadContent);

        // Act: fix
        var result = await FixAsync(TrailingSpacesRequest(temp.Path));

        // Assert: the file has the fixed text and the result says it was written
        var file = Assert.Single(result.Files);
        Assert.Multiple(
            () => Assert.Equal(GoodContent, File.ReadAllText(path)),
            () => Assert.Equal("a.yaml", file.DisplayPath),
            () => Assert.Equal(BadContent, file.OriginalText),
            () => Assert.Equal(GoodContent, file.FixedText),
            () => Assert.True(file.IsChanged),
            () => Assert.True(file.WasWritten),
            () => Assert.Equal(1, result.FilesChanged),
            () => Assert.Empty(result.Failures));
    }

    /// <summary>
    ///     Validates that no temporary file is left behind after a file was replaced.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_ChangedFile_LeavesNoTemporaryFile()
    {
        // Arrange: a file with trailing spaces
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", BadContent);

        // Act: fix
        await FixAsync(TrailingSpacesRequest(temp.Path));

        // Assert: the folder holds the fixed file only
        Assert.Equal(["a.yaml"], NamesIn(temp.Path));
    }

    /// <summary>
    ///     Validates that a file that needs no fix is not written: its bytes, its time stamp, and its folder stay as they are.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_UnchangedFile_IsNotWritten()
    {
        // Arrange: a clean file with an old time stamp
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", GoodContent);
        var stamp = new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(path, stamp);

        // Act: fix
        var result = await FixAsync(TrailingSpacesRequest(temp.Path));

        // Assert: nothing was written and no temporary file was left
        var file = Assert.Single(result.Files);
        Assert.Multiple(
            () => Assert.Equal(Encoding.UTF8.GetBytes(GoodContent), Bytes(path)),
            () => Assert.Equal(stamp, File.GetLastWriteTimeUtc(path)),
            () => Assert.Equal(["a.yaml"], NamesIn(temp.Path)),
            () => Assert.False(file.IsChanged),
            () => Assert.False(file.WasWritten),
            () => Assert.Equal(0, result.FilesChanged),
            () => Assert.Equal(1, result.FilesChecked));
    }

    /// <summary>
    ///     Validates that an empty file is left alone.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_EmptyFile_IsNotWritten()
    {
        // Arrange: an empty file
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml");

        // Act: fix
        var result = await FixAsync(TrailingSpacesRequest(temp.Path));

        // Assert: the file is still empty and was not written
        Assert.Multiple(
            () => Assert.Empty(Bytes(path)),
            () => Assert.False(Assert.Single(result.Files).WasWritten));
    }

    /// <summary>
    ///     Validates that a dry run writes nothing and still reports the fixed text.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_WriteChangesFalse_WritesNothingAndReportsFixedText()
    {
        // Arrange: a file with trailing spaces and a dry run request
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", BadContent);
        var request = TrailingSpacesRequest(temp.Path) with { WriteChanges = false };

        // Act: fix
        var result = await FixAsync(request);

        // Assert: the file is as it was, the result has the fixed text, and the change counts as pending
        var file = Assert.Single(result.Files);
        Assert.Multiple(
            () => Assert.Equal(Encoding.UTF8.GetBytes(BadContent), Bytes(path)),
            () => Assert.Equal(["a.yaml"], NamesIn(temp.Path)),
            () => Assert.Equal(GoodContent, file.FixedText),
            () => Assert.True(file.IsChanged),
            () => Assert.False(file.WasWritten),
            () => Assert.Equal(1, result.FilesChanged),
            () => Assert.Equal(1, result.AppliedCount));
    }

    /// <summary>
    ///     Validates that the encoding of a file, with its byte order mark if it has one, is kept byte for byte apart from the fix.
    /// </summary>
    /// <param name="encodingName">The encoding of the file.</param>
    [Theory]
    [InlineData("utf-8")]
    [InlineData("utf-8-bom")]
    [InlineData("utf-16-le-bom")]
    [InlineData("utf-16-be-bom")]
    [InlineData("utf-32-le-bom")]
    [InlineData("utf-32-be-bom")]
    public async Task YamlFixer_FixFilesAsync_Encoding_IsPreservedByteForByte(string encodingName)
    {
        // Arrange: a file in the encoding, with a non-ASCII character and a trailing space
        var (encoding, mark) = encodingName switch
        {
            "utf-8" => ((Encoding)new UTF8Encoding(false), Array.Empty<byte>()),
            "utf-8-bom" => (new UTF8Encoding(false), [(byte)0xEF, 0xBB, 0xBF]),
            "utf-16-le-bom" => (new UnicodeEncoding(false, false), [(byte)0xFF, 0xFE]),
            "utf-16-be-bom" => (new UnicodeEncoding(true, false), [(byte)0xFE, 0xFF]),
            "utf-32-le-bom" => (new UTF32Encoding(false, false), [(byte)0xFF, 0xFE, 0x00, 0x00]),
            _ => (new UTF32Encoding(true, false), [(byte)0x00, 0x00, 0xFE, 0xFF])
        };
        using var temp = new TempDirectory();
        var path = temp.Combine("a.yaml");
        const string original = "é: 1  \nb: ö\n";
        const string expected = "é: 1\nb: ö\n";
        await File.WriteAllBytesAsync(path, [.. mark, .. encoding.GetBytes(original)], TestContext.Current.CancellationToken);

        // Act: fix
        var result = await FixAsync(TrailingSpacesRequest(temp.Path));

        // Assert: the bytes are the mark and the encoded fixed text, and the result has the text without a mark
        Assert.Multiple(
            () => Assert.Equal([.. mark, .. encoding.GetBytes(expected)], Bytes(path)),
            () => Assert.Equal(expected, Assert.Single(result.Files).FixedText),
            () => Assert.True(Assert.Single(result.Files).WasWritten));
    }

    /// <summary>
    ///     Validates that the line endings of a file are kept.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_CrlfFile_KeepsCrlf()
    {
        // Arrange: a file with CRLF line endings and a trailing space
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", Yaml.LinesCrlf("a: 1 ", "b: 2"));

        // Act: fix
        await FixAsync(TrailingSpacesRequest(temp.Path));

        // Assert: the line endings are still CRLF
        Assert.Equal(Encoding.UTF8.GetBytes(Yaml.LinesCrlf("a: 1", "b: 2")), Bytes(path));
    }

    /// <summary>
    ///     Validates that a file that does not parse is not changed and reports its syntax problem.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_SyntaxErrorFile_IsNotWrittenAndReportsSyntaxProblem()
    {
        // Arrange: a file with an unclosed flow sequence and a trailing space
        using var temp = new TempDirectory();
        var content = Yaml.Lines("a: [1, 2  ");
        var path = temp.WriteFile("a.yaml", content);

        // Act: fix
        var result = await FixAsync(TrailingSpacesRequest(temp.Path));

        // Assert: the file is as it was, and the syntax problem is counted as an error
        Assert.Multiple(
            () => Assert.Equal(Encoding.UTF8.GetBytes(content), Bytes(path)),
            () => Assert.False(Assert.Single(result.Files).WasWritten),
            () => Assert.Contains(result.RemainingProblems, problem => problem.RuleId == "syntax"),
            () => Assert.True(result.ErrorCount >= 1));
    }

    /// <summary>
    ///     Validates that files are processed in the order of the paths and that a file that cannot be read does not stop the others.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_UnreadableFile_IsFailureAndOthersAreFixedInOrder()
    {
        // Arrange: a file that is not UTF-8 between a file to fix and a clean file
        using var temp = new TempDirectory();
        var bad = temp.WriteFile("bad.yaml", BadContent);
        await File.WriteAllBytesAsync(temp.Combine("binary.yaml"), [0x61, 0x3A, 0x20, 0xFF, 0xFE, 0x80, 0x0A], TestContext.Current.CancellationToken);
        temp.WriteFile("good.yaml", GoodContent);
        var request = TrailingSpacesRequest(temp.Path) with { Paths = ["bad.yaml", "binary.yaml", "good.yaml"] };

        // Act: fix
        var result = await FixAsync(request);

        // Assert: the two readable files were checked in order, the bad one was written, and the other is a failure
        var failure = Assert.Single(result.Failures);
        Assert.Multiple(
            () => Assert.Equal(["bad.yaml", "good.yaml"], result.Files.Select(file => file.DisplayPath)),
            () => Assert.Equal(GoodContent, File.ReadAllText(bad)),
            () => Assert.Equal("binary.yaml", failure.Path),
            () => Assert.Contains("UTF-8", failure.Message, StringComparison.Ordinal),
            () => Assert.Equal(1, result.FilesChanged));
    }

    /// <summary>
    ///     Validates that a path that does not exist is a failure and does not stop the run.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_MissingPath_IsFailureAndRunContinues()
    {
        // Arrange: a missing path before a file to fix
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", BadContent);
        var request = TrailingSpacesRequest(temp.Path) with { Paths = ["missing.yaml", "a.yaml"] };

        // Act: fix
        var result = await FixAsync(request);

        // Assert: the missing path is a failure and the file was fixed
        var failure = Assert.Single(result.Failures);
        Assert.Multiple(
            () => Assert.Equal("missing.yaml", failure.Path),
            () => Assert.False(string.IsNullOrWhiteSpace(failure.Message)),
            () => Assert.Equal(["a.yaml"], result.Files.Select(file => file.DisplayPath)),
            () => Assert.Equal(GoodContent, File.ReadAllText(temp.Combine("a.yaml"))));
    }

    /// <summary>
    ///     Validates that a file that cannot be replaced is a failure, with its fixed text still in the result, and no temporary file is left.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_ReadOnlyFile_IsWriteFailureWithFixedTextInResult()
    {
        // Arrange: a read-only file with trailing spaces; replacing a read-only file fails on Windows only
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Replacing a read-only file succeeds on systems where only the folder permissions count.");
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", BadContent);
        File.SetAttributes(path, FileAttributes.ReadOnly);
        try
        {
            // Act: fix
            var result = await FixAsync(TrailingSpacesRequest(temp.Path));

            // Assert: the failure names the file and says that it cannot be written, the result lists the fixed text, and the file is unchanged
            var failure = Assert.Single(result.Failures);
            var file = Assert.Single(result.Files);
            Assert.Multiple(
                () => Assert.Equal("a.yaml", failure.Path),
                () => Assert.StartsWith("cannot write the file", failure.Message, StringComparison.Ordinal),
                () => Assert.Equal(GoodContent, file.FixedText),
                () => Assert.True(file.IsChanged),
                () => Assert.False(file.WasWritten),
                () => Assert.Equal(Encoding.UTF8.GetBytes(BadContent), Bytes(path)),
                () => Assert.Equal(["a.yaml"], NamesIn(temp.Path)));
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }
    }

    /// <summary>
    ///     Validates that a file keeps its permissions when it is replaced on a system that has them.
    /// </summary>
    [Fact]
    [UnsupportedOSPlatform("windows")]
    public async Task YamlFixer_FixFilesAsync_ChangedFile_KeepsUnixPermissions()
    {
        // Arrange: a file with trailing spaces and unusual permissions
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Unix file permissions do not exist on Windows.");
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", BadContent);
        const UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead;
        File.SetUnixFileMode(path, mode);

        // Act: fix
        await FixAsync(TrailingSpacesRequest(temp.Path));

        // Assert: the replacement has the permissions of the original
        Assert.Multiple(
            () => Assert.Equal(GoodContent, File.ReadAllText(path)),
            () => Assert.Equal(mode, File.GetUnixFileMode(path)));
    }

    /// <summary>
    ///     Validates that a file keeps its attributes when it is replaced on Windows.
    /// </summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public async Task YamlFixer_FixFilesAsync_ChangedFile_KeepsWindowsAttributes()
    {
        // Arrange: a hidden file with trailing spaces
        Assert.SkipUnless(OperatingSystem.IsWindows(), "File attributes of this kind exist on Windows only.");
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", BadContent);
        File.SetAttributes(path, FileAttributes.Hidden | FileAttributes.Archive);

        // Act: fix
        await FixAsync(TrailingSpacesRequest(temp.Path));

        // Assert: the content is fixed and the replacement is still hidden
        Assert.Multiple(
            () => Assert.Equal(GoodContent, File.ReadAllText(path)),
            () => Assert.True(File.GetAttributes(path).HasFlag(FileAttributes.Hidden)));
    }

    /// <summary>
    ///     Validates that a file keeps its explicit access control entries when it is replaced on Windows.
    /// </summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public async Task YamlFixer_FixFilesAsync_ChangedFile_KeepsWindowsAccessControlEntries()
    {
        // Arrange: a file with trailing spaces and an explicit entry for a well-known group
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Access control lists of this kind exist on Windows only.");
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", BadContent);
        var group = new SecurityIdentifier(WellKnownSidType.BuiltinGuestsSid, null);
        var info = new FileInfo(path);
        var security = info.GetAccessControl();
        security.AddAccessRule(new FileSystemAccessRule(group, FileSystemRights.ReadData, AccessControlType.Allow));
        info.SetAccessControl(security);

        // Act: fix
        await FixAsync(TrailingSpacesRequest(temp.Path));

        // Assert: the content is fixed and the entry of the group is still on the file
        var kept = new FileInfo(path)
            .GetAccessControl()
            .GetAccessRules(includeExplicit: true, includeInherited: false, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .Any(rule => rule.IdentityReference.Equals(group) && rule.AccessControlType == AccessControlType.Allow);
        Assert.Multiple(
            () => Assert.Equal(GoodContent, File.ReadAllText(path)),
            () => Assert.True(kept));
    }

    /// <summary>
    ///     Validates that a directory is walked with the YAML file patterns and the top-level ignore patterns of the settings.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_Directory_UsesYamlFilesAndIgnorePatternsOfSettings()
    {
        // Arrange: YAML files, a file with a custom extension, a file that is not YAML, and an ignored folder
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", BadContent);
        temp.WriteFile("sub/b.yml", BadContent);
        temp.WriteFile("c.cfg", BadContent);
        temp.WriteFile("notes.txt", BadContent);
        temp.WriteFile("generated/d.yaml", BadContent);
        var settings = FixSupport.Only("trailing-spaces") with
        {
            Ignore = IgnorePatternSet.Parse("generated/"),
            YamlFiles = ["*.yaml", "*.yml", "*.cfg"]
        };

        // Act: fix the working directory
        var result = await FixAsync(new FixFilesRequest { Settings = settings, WorkingDirectory = temp.Path });

        // Assert: the three selected files are fixed; the file that is not YAML and the ignored file are untouched
        Assert.Multiple(
            () => Assert.Equal(["a.yaml", "c.cfg", "sub/b.yml"], result.Files.Select(file => file.DisplayPath).Order(StringComparer.Ordinal)),
            () => Assert.Equal(GoodContent, File.ReadAllText(temp.Combine("a.yaml"))),
            () => Assert.Equal(GoodContent, File.ReadAllText(temp.Combine("sub/b.yml"))),
            () => Assert.Equal(GoodContent, File.ReadAllText(temp.Combine("c.cfg"))),
            () => Assert.Equal(BadContent, File.ReadAllText(temp.Combine("notes.txt"))),
            () => Assert.Equal(BadContent, File.ReadAllText(temp.Combine("generated/d.yaml"))),
            () => Assert.Equal(3, result.FilesChanged));
    }

    /// <summary>
    ///     Validates that no paths means the working directory.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_NoPaths_MeansWorkingDirectory()
    {
        // Arrange: files in the working directory and no paths
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", BadContent);
        temp.WriteFile("dir/b.yaml", BadContent);

        // Act: fix a request without paths
        var result = await FixAsync(TrailingSpacesRequest(temp.Path));

        // Assert: both files were fixed
        Assert.Multiple(
            () => Assert.Equal(2, result.FilesChecked),
            () => Assert.Equal(GoodContent, File.ReadAllText(temp.Combine("a.yaml"))),
            () => Assert.Equal(GoodContent, File.ReadAllText(temp.Combine("dir/b.yaml"))));
    }

    /// <summary>
    ///     Validates that relative paths are relative to the working directory and that display paths use a forward slash.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_RelativePath_IsRelativeToWorkingDirectoryAndDisplayedWithSlash()
    {
        // Arrange: a file two levels down, a file next to it, and a rule that cannot fix its problem so that the problem shows the path
        using var temp = new TempDirectory();
        temp.WriteFile("one/two/a.yaml", "a: {b: 1}\n");
        temp.WriteFile("one/other.yaml", BadContent);
        var request = new FixFilesRequest
        {
            Settings = FixSupport.Only("braces", ("forbid", OptionValue.Boolean(true))),
            WorkingDirectory = temp.Path,
            Paths = ["one/two/a.yaml"]
        };

        // Act: fix
        var result = await FixAsync(request);

        // Assert: only the named file is checked, and both the file and its problem have forward slashes
        Assert.Multiple(
            () => Assert.Equal(["one/two/a.yaml"], result.Files.Select(file => file.DisplayPath)),
            () => Assert.Equal(["one/two/a.yaml"], result.RemainingProblems.Select(problem => problem.FilePath)),
            () => Assert.Equal(BadContent, File.ReadAllText(temp.Combine("one/other.yaml"))));
    }

    /// <summary>
    ///     Validates that an absolute path to a file is fixed whatever the working directory.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_AbsolutePath_IsFixed()
    {
        // Arrange: a file and a working directory that is another folder
        using var temp = new TempDirectory();
        using var other = new TempDirectory();
        var path = temp.WriteFile("a.yaml", BadContent);
        var request = TrailingSpacesRequest(other.Path) with { Paths = [path] };

        // Act: fix
        var result = await FixAsync(request);

        // Assert: the file was fixed
        Assert.Multiple(
            () => Assert.Equal(GoodContent, File.ReadAllText(path)),
            () => Assert.Equal(1, result.FilesChanged));
    }

    /// <summary>
    ///     Validates that the ignore patterns of the settings and of a rule are relative to the settings root.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_SettingsRoot_IsBaseOfIgnorePatterns()
    {
        // Arrange: anchored ignore patterns that match below the settings root only, one for the files and one for a rule
        using var temp = new TempDirectory();
        temp.WriteFile("project/skip/a.yaml", BadContent);
        temp.WriteFile("project/rule/b.yaml", BadContent);
        temp.WriteFile("project/keep/c.yaml", BadContent);
        var settings = (FixSupport.Only("trailing-spaces") with { Ignore = IgnorePatternSet.Parse("/skip/") })
            .WithRule("trailing-spaces", RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("/rule/") });
        var request = new FixFilesRequest
        {
            Settings = settings,
            WorkingDirectory = temp.Path,
            SettingsRoot = temp.Combine("project"),
            Paths = [temp.Combine("project")]
        };

        // Act: fix
        var result = await FixAsync(request);

        // Assert: the ignored file is not even checked, the file of the ignoring rule is checked and not fixed, and the other is fixed
        Assert.Multiple(
            () => Assert.Equal(["project/keep/c.yaml", "project/rule/b.yaml"], result.Files.Select(file => file.DisplayPath).Order(StringComparer.Ordinal)),
            () => Assert.Equal(BadContent, File.ReadAllText(temp.Combine("project/skip/a.yaml"))),
            () => Assert.Equal(BadContent, File.ReadAllText(temp.Combine("project/rule/b.yaml"))),
            () => Assert.Equal(GoodContent, File.ReadAllText(temp.Combine("project/keep/c.yaml"))));
    }

    /// <summary>
    ///     Validates the counts of a result over several files.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_SeveralFiles_ResultCountsAreComputed()
    {
        // Arrange: a file with two fixable problems, a clean file, and a file with a fixable and an unfixable problem
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", Yaml.Lines("a: 1 ", "b: 2 "));
        temp.WriteFile("b.yaml", GoodContent);
        temp.WriteFile("c.yaml", Yaml.Lines("a: {x: 1} "));
        var settings = FixSupport.Only("trailing-spaces")
            .WithRule("braces", RuleSettings.Enable(RuleLevel.Warning, ("forbid", OptionValue.Boolean(true))));

        // Act: fix
        var result = await FixAsync(new FixFilesRequest { Settings = settings, WorkingDirectory = temp.Path });

        // Assert: the counts
        Assert.Multiple(
            () => Assert.Equal(3, result.FilesChecked),
            () => Assert.Equal(2, result.FilesChanged),
            () => Assert.Equal(3, result.AppliedCount),
            () => Assert.Equal(0, result.ErrorCount),
            () => Assert.Equal(1, result.WarningCount),
            () => Assert.Equal(["braces"], result.RemainingProblems.Select(problem => problem.RuleId)),
            () => Assert.Equal(["c.yaml"], result.RemainingProblems.Select(problem => problem.FilePath)));
    }

    /// <summary>
    ///     Validates that the options of the request are used for every file.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_MaxPassesOne_StopsAfterOnePassAndWritesWhatWasFixed()
    {
        // Arrange: a file that needs two passes and a request that allows one
        using var temp = new TempDirectory();
        var content = "# " + string.Join(" ", Enumerable.Repeat("word", 20)) + " \n";
        var path = temp.WriteFile("a.yaml", content);
        var request = new FixFilesRequest
        {
            Settings = FixSupport.Only("trailing-spaces").WithRule("line-length", RuleSettings.Enable()),
            WorkingDirectory = temp.Path,
            Options = new FixOptions { MaxPasses = 1 }
        };

        // Act: fix
        var result = await FixAsync(request);

        // Assert: the first pass was written, the limit is reported, and the long line is left as a remaining problem
        var file = Assert.Single(result.Files);
        Assert.Multiple(
            () => Assert.Equal(content.Replace(" \n", "\n", StringComparison.Ordinal), File.ReadAllText(path)),
            () => Assert.True(file.ReachedPassLimit),
            () => Assert.Equal(1, file.PassCount),
            () => Assert.Equal(["line-length"], result.RemainingProblems.Select(problem => problem.RuleId)));
    }

    /// <summary>
    ///     Validates that a canceled token makes the returned task throw and leaves the files alone.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_CanceledToken_ThrowsOperationCanceledException()
    {
        // Arrange: a file to fix and a token that is already canceled
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", BadContent);
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        // Act and assert: the run is canceled and the file is not touched
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => YamlFixer.FixFilesAsync(TrailingSpacesRequest(temp.Path), source.Token));
        Assert.Equal(BadContent, await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Validates that invalid rule options are reported by the call itself, before any file is read.
    /// </summary>
    [Fact]
    public void YamlFixer_FixFilesAsync_InvalidRuleOptions_ThrowsArgumentExceptionFromCall()
    {
        // Arrange: settings with an invalid option and a request that would otherwise fix nothing
        var settings = FixSupport.Only("empty-lines", ("max", OptionValue.Integer(-5)));
        var request = new FixFilesRequest { Settings = settings, WorkingDirectory = Path.GetTempPath(), Paths = ["missing.yaml"] };

        // Act and assert: the call throws, not the returned task
        var exception = Assert.Throws<ArgumentException>(() => StartFix(request));
        Assert.Contains("empty-lines", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a null request and null settings are rejected by the call.
    /// </summary>
    [Fact]
    public void YamlFixer_FixFilesAsync_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a request without settings
        var request = new FixFilesRequest { Settings = null! };

        // Act and assert: both are rejected by the call
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => StartFix(null!)),
            () => Assert.Throws<ArgumentNullException>(() => StartFix(request)));
    }

    /// <summary>
    ///     Validates that fixing the same files twice gives the same result and the second run changes nothing.
    /// </summary>
    [Fact]
    public async Task YamlFixer_FixFilesAsync_SecondRun_ChangesNothing()
    {
        // Arrange: two files with problems, fixed once
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", BadContent);
        temp.WriteFile("b.yaml", Yaml.Lines("a:   1  "));
        var settings = FixSupport.Only("trailing-spaces").WithRule("colons", RuleSettings.Enable());
        var request = new FixFilesRequest { Settings = settings, WorkingDirectory = temp.Path };
        var first = await FixAsync(request);

        // Act: fix again
        var second = await FixAsync(request);

        // Assert: the first run changed both files and the second changed none
        Assert.Multiple(
            () => Assert.Equal(2, first.FilesChanged),
            () => Assert.Equal(0, second.FilesChanged),
            () => Assert.Equal(0, second.AppliedCount),
            () => Assert.All(second.Files, file => Assert.False(file.WasWritten)));
    }
}
