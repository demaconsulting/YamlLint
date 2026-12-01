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
using DemaConsulting.YamlLint.Verify.Corpus;
using DemaConsulting.YamlLint.Verify.Reporting;

namespace DemaConsulting.YamlLint.Verify.Tests.Cli;

/// <summary>
///     Unit tests for <see cref="InputFiles"/>, <see cref="CorpusGroup"/>, <see cref="FileText"/> and <see cref="DisplayPath"/>.
/// </summary>
public class InputFilesTests
{
    /// <summary>
    ///     Validates that a directory is searched for YAML files by extension, ignoring case.
    /// </summary>
    [Fact]
    public void InputFiles_Select_Directory_FindsYamlFilesByExtension()
    {
        // Arrange: files with several extensions in nested folders
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", "a: 1\n");
        directory.WriteFile("sub/b.yml", "b: 1\n");
        directory.WriteFile("sub/deeper/C.YAML", "c: 1\n");
        directory.WriteFile("notes.txt", "x\n");
        directory.WriteFile("doc.md", "x\n");
        var options = VerifyOptions.Parse(["lint-diff", "."]);

        // Act: select
        var files = InputFiles.Select(options, directory.FullPath);

        // Assert: the three YAML files, ordered
        Assert.Equal(
            [directory.PathOf("a.yaml"), directory.PathOf("sub/b.yml"), directory.PathOf("sub/deeper/C.YAML")],
            files);
    }

    /// <summary>
    ///     Validates that excluded folders are skipped below the root but the root itself is never judged.
    /// </summary>
    [Fact]
    public void InputFiles_Select_ExcludedFolders_AreSkippedBelowTheRoot()
    {
        // Arrange: YAML files in folders that are never searched
        using var directory = new TemporaryDirectory();
        directory.WriteFile("keep.yaml", "a: 1\n");
        foreach (var folder in new[] { "node_modules", "bin", "obj", ".git/x", ".venv", ".clones", "generated", ".agent-logs", "TestResults", ".corpus" })
        {
            directory.WriteFile($"{folder}/skip.yaml", "a: 1\n");
        }

        var options = VerifyOptions.Parse(["lint-diff", "."]);

        // Act: select from the directory
        var files = InputFiles.Select(options, directory.FullPath);

        // Assert: only the file outside the excluded folders
        Assert.Equal([directory.PathOf("keep.yaml")], files);
    }

    /// <summary>
    ///     Validates that the corpus folder can be named as the argument even though it is excluded below a root.
    /// </summary>
    [Fact]
    public void InputFiles_Select_CorpusFolderAsArgument_IsSearched()
    {
        // Arrange: a corpus folder with a file
        using var directory = new TemporaryDirectory();
        directory.WriteFile(".corpus/spec/x/files/a.yaml", "a: 1\n");
        var options = VerifyOptions.Parse(["lint-diff", ".corpus"]);

        // Act: select
        var files = InputFiles.Select(options, directory.FullPath);

        // Assert: the file is found
        Assert.Equal([directory.PathOf(".corpus/spec/x/files/a.yaml")], files);
    }

    /// <summary>
    ///     Validates that a named file is verified whatever its extension.
    /// </summary>
    [Fact]
    public void InputFiles_Select_NamedFile_IsVerifiedWhateverItsExtension()
    {
        // Arrange: a file without a YAML extension
        using var directory = new TemporaryDirectory();
        var path = directory.WriteFile(".yamllint", "extends: default\n");
        var options = VerifyOptions.Parse(["lint-diff", ".yamllint"]);

        // Act: select
        var files = InputFiles.Select(options, directory.FullPath);

        // Assert: the file is verified
        Assert.Equal([path], files);
    }

    /// <summary>
    ///     Validates that a path that does not exist is a usage error.
    /// </summary>
    [Fact]
    public void InputFiles_Select_MissingPath_ThrowsUsageException()
    {
        // Arrange: a path that is not there
        using var directory = new TemporaryDirectory();
        var options = VerifyOptions.Parse(["lint-diff", "missing"]);

        // Act and assert: a usage error that names the path
        var exception = Assert.Throws<UsageException>(() => InputFiles.Select(options, directory.FullPath));
        Assert.Contains("'missing'", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the same file named twice is verified once.
    /// </summary>
    [Fact]
    public void InputFiles_Select_SameFileTwice_IsVerifiedOnce()
    {
        // Arrange: a file named directly and through its directory
        using var directory = new TemporaryDirectory();
        directory.WriteFile("a.yaml", "a: 1\n");
        var options = VerifyOptions.Parse(["lint-diff", ".", "a.yaml"]);

        // Act: select
        var files = InputFiles.Select(options, directory.FullPath);

        // Assert: once
        Assert.Single(files);
    }

    /// <summary>
    ///     Validates that the repositories under the DEMA root are found and their YAML files added.
    /// </summary>
    [Fact]
    public void InputFiles_Select_Dema_AddsYamlOfRepositories()
    {
        // Arrange: a DEMA root with two repositories (a .git folder, and a .git file as a worktree has) and a folder that is none
        using var root = new TemporaryDirectory();
        Directory.Delete(root.PathOf(".git"));
        Directory.CreateDirectory(root.PathOf("one/.git"));
        root.WriteFile("one/.github/workflows/build.yaml", "a: 1\n");
        root.WriteFile("two/.git", "elsewhere\n");
        root.WriteFile("two/config.yml", "a: 1\n");
        root.WriteFile("loose/readme.yaml", "a: 1\n");
        using var work = new TemporaryDirectory();
        work.WriteFile("input.yaml", "a: 1\n");
        var options = VerifyOptions.Parse(["lint-diff", "input.yaml", "--dema", "--dema-root", root.FullPath]);

        // Act: select
        var files = InputFiles.Select(options, work.FullPath);

        // Assert: the input and the YAML of the two repositories, nothing of the loose folder
        Assert.Contains(work.PathOf("input.yaml"), files);
        Assert.Contains(root.PathOf("one/.github/workflows/build.yaml"), files);
        Assert.Contains(root.PathOf("two/config.yml"), files);
        Assert.DoesNotContain(root.PathOf("loose/readme.yaml"), files);
    }

    /// <summary>
    ///     Validates that a missing DEMA root is a usage error.
    /// </summary>
    [Fact]
    public void InputFiles_FindRepositories_MissingRoot_ThrowsUsageException()
    {
        // Arrange, act and assert: a root that does not exist
        using var directory = new TemporaryDirectory();
        Assert.Throws<UsageException>(() => InputFiles.FindRepositories(directory.PathOf("missing")));
    }

    /// <summary>
    ///     Validates that the only filter keeps files whose display path contains one of the texts, ignoring case.
    /// </summary>
    [Fact]
    public void InputFiles_Filter_Only_KeepsMatchingPathsIgnoringCase()
    {
        // Arrange: files in two corpus sources
        using var directory = new TemporaryDirectory();
        var a = directory.WriteFile(".corpus/spec/yaml-test-suite/files/A/in.yaml", "a: 1\n");
        var b = directory.WriteFile(".corpus/realworld/kubernetes/files/b.yaml", "a: 1\n");

        // Act: filter by a source name in another case, by two texts and by none
        var one = InputFiles.Filter([a, b], ["YAML-TEST-SUITE"], directory.FullPath);
        var both = InputFiles.Filter([a, b], ["suite", "kubernetes"], directory.FullPath);
        var all = InputFiles.Filter([a, b], [], directory.FullPath);
        var nothing = InputFiles.Filter([a, b], ["nowhere"], directory.FullPath);

        // Assert: as selected
        Assert.Equal([a], one);
        Assert.Equal([a, b], both);
        Assert.Equal([a, b], all);
        Assert.Empty(nothing);
    }

    /// <summary>
    ///     Validates that the sample has the requested size, is ordered and repeatable.
    /// </summary>
    [Fact]
    public void InputFiles_Sample_FewerThanAvailable_IsDeterministicAndOrdered()
    {
        // Arrange: a hundred files
        var files = Enumerable.Range(0, 100).Select(static i => $"/f{i:D3}.yaml").ToList();

        // Act: sample twice
        var first = InputFiles.Sample(files, 10);
        var second = InputFiles.Sample(files, 10);

        // Assert: ten distinct files in input order, the same both times
        Assert.Equal(10, first.Count);
        Assert.Equal(first, second);
        Assert.Equal(first.Order(StringComparer.Ordinal), first);
        Assert.Equal(10, first.Distinct().Count());
    }

    /// <summary>
    ///     Validates that asking for at least as many files as there are returns all of them.
    /// </summary>
    [Fact]
    public void InputFiles_Sample_AtLeastAvailable_ReturnsAll()
    {
        // Arrange and act: sample more than available
        string[] files = ["/a.yaml", "/b.yaml"];
        var sample = InputFiles.Sample(files, 5);

        // Assert: everything
        Assert.Equal(files, sample);
    }

    /// <summary>
    ///     Validates the file extensions that count as YAML.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="expected">Whether it is YAML.</param>
    [Theory]
    [InlineData("a.yaml", true)]
    [InlineData("a.YML", true)]
    [InlineData("a.yaml.bak", false)]
    [InlineData("a.json", false)]
    [InlineData("yaml", false)]
    public void InputFiles_IsYamlFile_ByExtension(string path, bool expected)
    {
        // Arrange, act and assert: by extension only
        Assert.Equal(expected, InputFiles.IsYamlFile(path));
    }

    /// <summary>
    ///     Validates the corpus group of a path.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="category">The expected category.</param>
    /// <param name="source">The expected source.</param>
    [Theory]
    [InlineData("/r/.corpus/spec/yaml-test-suite/files/229Q/in.yaml", "spec", "spec/yaml-test-suite")]
    [InlineData("C:\\r\\.corpus\\realworld\\ansible\\files\\x.yml", "realworld", "realworld/ansible")]
    [InlineData("/r/.corpus/spec/x.yaml", "spec", "spec")]
    [InlineData("/r/.corpus/x.yaml", "other", "other")]
    [InlineData("/r/src/x.yaml", "other", "other")]
    public void CorpusGroup_Of_PathInCorpus_GivesCategoryAndSource(string path, string category, string source)
    {
        // Arrange and act: derive the group
        var group = CorpusGroup.Of(path, null);

        // Assert: category and source
        Assert.Equal((category, source), (group.Category, group.Source));
    }

    /// <summary>
    ///     Validates that a file below the DEMA root is in the dema group, and only when the root is given.
    /// </summary>
    [Fact]
    public void CorpusGroup_Of_BelowDemaRoot_IsDemaOnlyWhenRootIsGiven()
    {
        // Arrange: a root and a file below it
        var root = Path.GetFullPath("/dema");
        var file = Path.Combine(root, "repo", "a.yaml");

        // Act and assert: dema with the root, other without, other outside
        Assert.Equal(new CorpusGroup("dema", "dema"), CorpusGroup.Of(file, root));
        Assert.Equal(new CorpusGroup("other", "other"), CorpusGroup.Of(file, null));
        Assert.Equal(new CorpusGroup("other", "other"), CorpusGroup.Of(Path.GetFullPath("/elsewhere/a.yaml"), root));
    }

    /// <summary>
    ///     Validates that UTF-8 text is read and a byte order mark is removed.
    /// </summary>
    [Fact]
    public void FileText_TryDecode_Utf8WithAndWithoutBom_GivesTextWithoutBom()
    {
        // Arrange: the same text with and without a byte order mark
        var plain = "a: ä\n"u8.ToArray();
        byte[] withBom = [0xEF, 0xBB, 0xBF, .. plain];

        // Act: decode both
        var first = FileText.TryDecode(plain, out var plainText, out _);
        var second = FileText.TryDecode(withBom, out var bomText, out _);

        // Assert: both read, without the mark
        Assert.True(first);
        Assert.True(second);
        Assert.Equal("a: ä\n", plainText);
        Assert.Equal("a: ä\n", bomText);
    }

    /// <summary>
    ///     Validates that texts the verifier cannot read are refused with a reason.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="reason">Text the reason must contain.</param>
    [Theory]
    [InlineData(new byte[] { 0xFF, 0xFE, 0x61, 0x00 }, "UTF-16")]
    [InlineData(new byte[] { 0xFE, 0xFF, 0x00, 0x61 }, "UTF-16")]
    [InlineData(new byte[] { 0x61, 0x00, 0x62 }, "NUL")]
    [InlineData(new byte[] { 0x61, 0xC3, 0x28 }, "not valid UTF-8")]
    public void FileText_TryDecode_UnreadableBytes_AreRefusedWithAReason(byte[] bytes, string reason)
    {
        // Arrange and act: decode
        var ok = FileText.TryDecode(bytes, out var text, out var why);

        // Assert: refused with the reason
        Assert.False(ok);
        Assert.Equal(string.Empty, text);
        Assert.Contains(reason, why, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that an empty file is empty text and a missing file is refused.
    /// </summary>
    [Fact]
    public void FileText_TryRead_EmptyAndMissingFile_AreHandled()
    {
        // Arrange: an empty file and a path that is not there
        using var directory = new TemporaryDirectory();
        var empty = directory.WriteFile("empty.yaml", string.Empty);

        // Act: read both
        var emptyOk = FileText.TryRead(empty, out var text, out _);
        var missingOk = FileText.TryRead(directory.PathOf("missing.yaml"), out _, out var reason);

        // Assert: empty text; the missing file is refused with a reason
        Assert.True(emptyOk);
        Assert.Equal(string.Empty, text);
        Assert.False(missingOk);
        Assert.NotEqual(string.Empty, reason);
    }

    /// <summary>
    ///     Validates the display form of paths.
    /// </summary>
    [Fact]
    public void DisplayPath_Of_BelowOrOutsideTheBase_IsRelativeOrFull()
    {
        // Arrange: a base directory, a file below it, a file outside it and one whose name starts with dots
        var baseDirectory = Path.GetFullPath("/repo");
        var below = Path.Combine(baseDirectory, "a", "b.yaml");
        var dots = Path.Combine(baseDirectory, "..data", "c.yaml");
        var outside = Path.GetFullPath("/other/d.yaml");

        // Act and assert: relative with forward slashes, full with forward slashes
        Assert.Equal("a/b.yaml", DisplayPath.Of(below, baseDirectory));
        Assert.Equal("..data/c.yaml", DisplayPath.Of(dots, baseDirectory));
        Assert.Equal(outside.Replace('\\', '/'), DisplayPath.Of(outside, baseDirectory));
    }
}
