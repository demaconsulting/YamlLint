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

using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.FileSelection;

/// <summary>
///     Subsystem tests for the FileSelection subsystem: ignore patterns parsed from a configuration-style
///     block and the file selector working together on a real directory tree.
/// </summary>
/// <remarks>
///     The unit tests of the pattern set and of the selector cover the details; these tests prove that the
///     two units fit together the way the configuration and linting subsystems use them.
/// </remarks>
public class FileSelectionSubsystemTests
{
    /// <summary>
    ///     Selects files with the cancellation token of the running test.
    /// </summary>
    /// <param name="request">The selection request.</param>
    /// <returns>The selection result.</returns>
    private static FileSelectionResult Select(FileSelectionRequest request) =>
        FileSelector.Select(request, TestContext.Current.CancellationToken);

    /// <summary>
    ///     Builds the tree that the tests share: sources, a generated folder, a vendor folder, and a
    ///     hidden workflow folder.
    /// </summary>
    /// <param name="directory">The directory to fill.</param>
    private static void BuildTree(TempDirectory directory)
    {
        directory.WriteFile("src/app.yaml");
        directory.WriteFile("src/app.yml");
        directory.WriteFile("src/readme.md");
        directory.WriteFile("generated/out.yaml");
        directory.WriteFile("vendor/lib/lib.yaml");
        directory.WriteFile("vendor/lib/keep.yaml");
        directory.WriteFile(".github/workflows/ci.yml");
        directory.WriteFile(".yamllint");
    }

    /// <summary>
    ///     Validates that an ignore block in the style of a yamllint configuration and the default file
    ///     patterns select the expected files.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_ConfigIgnoreAndYamlFiles_SelectExpectedFiles()
    {
        // Arrange: a tree and an ignore block with a comment, a blank line, and two directory patterns
        using var directory = new TempDirectory();
        BuildTree(directory);
        var ignore = IgnorePatternSet.Parse("# generated and third-party files\n/generated/\n\nvendor/\n");

        // Act: select from the working directory with yamllint's default file patterns
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            YamlFiles = ["*.yaml", "*.yml", ".yamllint"],
            Ignore = ignore
        });

        // Assert: hidden files are included, and ignored directories are skipped
        Assert.Equal(
            [".github/workflows/ci.yml", ".yamllint", "src/app.yaml", "src/app.yml"],
            result.Files.Select(f => f.DisplayPath));
        Assert.Empty(result.Failures);
    }

    /// <summary>
    ///     Validates that a negation re-includes a file below an ignored directory through the whole
    ///     selection.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_NegationBelowIgnoredDirectory_KeepsFile()
    {
        // Arrange: a tree, ignoring vendor except one file
        using var directory = new TempDirectory();
        BuildTree(directory);
        var ignore = IgnorePatternSet.Parse("vendor/\n!vendor/lib/keep.yaml");

        // Act: select from the working directory
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            YamlFiles = ["*.yaml"],
            Ignore = ignore
        });

        // Assert: the re-included file is selected and its siblings are not
        Assert.Contains("vendor/lib/keep.yaml", result.Files.Select(f => f.DisplayPath));
        Assert.DoesNotContain("vendor/lib/lib.yaml", result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that a missing path does not stop the selection of the other paths and that the
    ///     failure is reported.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_MissingAndPresentPaths_FailureDoesNotStopRun()
    {
        // Arrange: a tree and two arguments, the first of which does not exist
        using var directory = new TempDirectory();
        BuildTree(directory);

        // Act: select from both
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            Paths = ["nowhere", "src"],
            YamlFiles = ["*.yaml", "*.yml"]
        });

        // Assert: the failure is reported and the files of the second argument are selected
        Assert.Equal(["nowhere"], result.Failures.Select(f => f.Path));
        Assert.Equal(["src/app.yaml", "src/app.yml"], result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that selecting twice from the same tree gives the same files in the same order.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_SelectTwice_GivesSameOrder()
    {
        // Arrange: a tree and a request
        using var directory = new TempDirectory();
        BuildTree(directory);
        var request = new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            YamlFiles = ["*.yaml", "*.yml", ".yamllint"]
        };

        // Act: select twice
        var first = Select(request);
        var second = Select(request);

        // Assert: identical lists
        Assert.Equal(first.Files, second.Files);
        Assert.Equal(first.Files.Select(f => f.DisplayPath).Order(StringComparer.Ordinal), first.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that a file that is named explicitly is selected whatever its name, that a file that is
    ///     reached more than once is selected once, and that the order follows the arguments.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_ExplicitFilesAndDuplicates_AreSelectedOnceInArgumentOrder()
    {
        // Arrange: a tree and a file with a name that no file pattern matches
        using var directory = new TempDirectory();
        BuildTree(directory);
        directory.WriteFile("settings.conf");

        // Act: name the odd file, a directory, a file in that directory, and the odd file again
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            Paths = ["settings.conf", "src", "src/app.yaml", "./settings.conf"],
            YamlFiles = ["*.yaml", "*.yml"]
        });

        // Assert: each file appears once, at the position of its first mention
        Assert.Equal(["settings.conf", "src/app.yaml", "src/app.yml"], result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that paths that cannot be used are failures, in the order found, and that the usable
    ///     paths are still selected.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_InvalidAndMissingPaths_AreFailuresInOrder()
    {
        // Arrange: a tree, an invalid path, a missing path, and a valid directory
        using var directory = new TempDirectory();
        BuildTree(directory);

        // Act: select from all three
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            Paths = ["bad\0name", "nowhere", "src"],
            YamlFiles = ["*.yaml"]
        });

        // Assert: both failures name their path and the directory is still selected from
        Assert.Multiple(
            () => Assert.Equal(["bad\0name", "nowhere"], result.Failures.Select(f => f.Path)),
            () => Assert.Contains("invalid path", result.Failures[0].Message),
            () => Assert.Contains("no such file or directory", result.Failures[1].Message),
            () => Assert.Equal(["src/app.yaml"], result.Files.Select(f => f.DisplayPath)));
    }

    /// <summary>
    ///     Validates that wildcards, character classes, and escapes in an ignore block ignore the files that
    ///     they describe and no others.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_WildcardAndEscapePatterns_IgnoreExpectedFiles()
    {
        // Arrange: files that the patterns match and files that they do not, including names that start
        // with a number sign and an exclamation mark
        using var directory = new TempDirectory();
        directory.WriteFile("a.yaml");
        directory.WriteFile("a.generated.yaml");
        directory.WriteFile("deep/x.generated.yaml");
        directory.WriteFile("build/one/tmp1/f.yaml");
        directory.WriteFile("build/one/keep/f.yaml");
        directory.WriteFile("acache/f.yaml");
        directory.WriteFile("bcache/f.yaml");
        directory.WriteFile("ccache/f.yaml");
        directory.WriteFile("#hash.yaml");
        directory.WriteFile("!bang.yaml");
        var ignore = IgnorePatternSet.Parse(
            "# a comment\n*.generated.yaml\n/build/**/tmp?/\n[ab]cache/\n\\#hash.yaml\n\\!bang.yaml\n");

        // Act: select from the working directory
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            YamlFiles = ["*.yaml"],
            Ignore = ignore
        });

        // Assert: the wildcard, class, and escaped patterns removed their files and no others
        Assert.Equal(
            ["a.yaml", "build/one/keep/f.yaml", "ccache/f.yaml"],
            result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that a negation for an unrelated name does not re-include the files of an ignored
    ///     directory, and that a negation of the directory itself does.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_NegationScope_ReIncludesOnlyWhatItMatches()
    {
        // Arrange: a tree with an ignored vendor directory
        using var directory = new TempDirectory();
        BuildTree(directory);

        // Act: select with an unrelated negation, and with a negation of the directory
        var unrelated = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            YamlFiles = ["*.yaml"],
            Ignore = IgnorePatternSet.Parse("vendor/\n!src/app.yaml")
        });
        var directoryNegated = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            YamlFiles = ["*.yaml"],
            Ignore = IgnorePatternSet.Parse("vendor/\n!vendor/")
        });

        // Assert: the unrelated negation leaves vendor ignored; the directory negation re-includes it
        Assert.Multiple(
            () => Assert.DoesNotContain(unrelated.Files, f => f.DisplayPath.StartsWith("vendor/", StringComparison.Ordinal)),
            () => Assert.Contains(directoryNegated.Files, f => f.DisplayPath == "vendor/lib/lib.yaml"));
    }

    /// <summary>
    ///     Validates that an unreadable directory is reported as a failure while the files of the other
    ///     paths are still selected; skipped where a directory cannot be made unreadable.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_UnreadableDirectory_IsFailureAndRunContinues()
    {
        // Arrange: a directory that the current user may not list, and a readable one
        using var directory = new TempDirectory();
        directory.WriteFile("locked/a.yaml");
        directory.WriteFile("open/b.yaml");
        var restore = FileSelectorTests.DenyListing(directory.Combine("locked"));
        try
        {
            if (restore is null || FileSelectorTests.CanList(directory.Combine("locked")))
            {
                Assert.Skip("The directory cannot be made unreadable on this machine, or the user may read it anyway.");
            }

            // Act: select from the working directory
            var result = Select(new FileSelectionRequest { WorkingDirectory = directory.Path, YamlFiles = ["*.yaml"] });

            // Assert: one failure names the directory, and the other file is still selected
            Assert.Multiple(
                () => Assert.Equal([directory.Combine("locked")], result.Failures.Select(f => f.Path)),
                () => Assert.Equal(["open/b.yaml"], result.Files.Select(f => f.DisplayPath)));
        }
        finally
        {
            restore?.Invoke();
        }
    }

    /// <summary>
    ///     Validates that an anchored pattern ignores only at the root and a pattern without a slash ignores
    ///     at any depth.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_AnchoredAndUnanchoredPatterns_MatchAtTheirDepth()
    {
        // Arrange: directories with the same names at the top and below
        using var directory = new TempDirectory();
        directory.WriteFile("gen/a.yaml");
        directory.WriteFile("sub/gen/b.yaml");
        directory.WriteFile("vendor/c.yaml");
        directory.WriteFile("x/y/vendor/d.yaml");
        directory.WriteFile("keep.yaml");

        // Act: select with an anchored and an unanchored directory pattern
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            YamlFiles = ["*.yaml"],
            Ignore = IgnorePatternSet.Parse("/gen/\nvendor/")
        });

        // Assert: the anchored pattern ignores the top-level directory only, the other at every depth
        Assert.Equal(["keep.yaml", "sub/gen/b.yaml"], result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that the working directory is selected from when no path is named.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_NoPaths_SelectsFromWorkingDirectory()
    {
        // Arrange: a tree and a request without paths
        using var directory = new TempDirectory();
        BuildTree(directory);

        // Act: select
        var result = Select(new FileSelectionRequest { WorkingDirectory = directory.Path, YamlFiles = ["*.yml"] });

        // Assert: the files of the whole tree are selected
        Assert.Equal([".github/workflows/ci.yml", "src/app.yml"], result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that changing the lists that were given to a request afterwards does not change what is
    ///     selected.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_RequestLists_AreCopiedWhenAssigned()
    {
        // Arrange: a tree and caller-owned lists
        using var directory = new TempDirectory();
        BuildTree(directory);
        var paths = new List<string> { "src" };
        var patterns = new List<string> { "*.yaml" };
        var request = new FileSelectionRequest { WorkingDirectory = directory.Path, Paths = paths, YamlFiles = patterns };

        // Act: change the caller's lists, then select
        paths.Clear();
        patterns.Add("*.yml");
        var result = Select(request);

        // Assert: the selection used the lists as they were assigned
        Assert.Equal(["src/app.yaml"], result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that a missing request, null lists, and null elements are rejected.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_NullArguments_AreRejected()
    {
        // Arrange: no setup required

        // Act and assert: the null request, lists, and elements are rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => FileSelector.Select(null!, TestContext.Current.CancellationToken)),
            () => Assert.Throws<ArgumentNullException>(() => new FileSelectionRequest { YamlFiles = null! }),
            () => Assert.Throws<ArgumentNullException>(() => new FileSelectionRequest { YamlFiles = [], Paths = [null!] }));
    }

    /// <summary>
    ///     Validates that a result of the selection cannot be changed by the caller.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_Result_CannotBeChangedByCaller()
    {
        // Arrange: a selection result with a file
        using var directory = new TempDirectory();
        BuildTree(directory);
        var result = Select(new FileSelectionRequest { WorkingDirectory = directory.Path, YamlFiles = ["*.yaml"] });
        var count = result.Files.Count;

        // Act: try to add to the list through its interface
        var files = (ICollection<SelectedFile>)result.Files;
        var change = () => files.Add(new SelectedFile("/x.yaml", "x.yaml"));

        // Assert: the list refuses and keeps its content
        Assert.Throws<NotSupportedException>(change);
        Assert.Equal(count, result.Files.Count);
    }

    /// <summary>
    ///     Validates that cancellation stops the selection.
    /// </summary>
    [Fact]
    public void FileSelectionSubsystem_CanceledToken_ThrowsOperationCanceledException()
    {
        // Arrange: a tree and a canceled token
        using var directory = new TempDirectory();
        BuildTree(directory);
        using var source = new CancellationTokenSource();
        source.Cancel();
        var request = new FileSelectionRequest { WorkingDirectory = directory.Path, YamlFiles = ["*.yaml"] };

        // Act and assert: the selection throws
        Assert.Throws<OperationCanceledException>(() => FileSelector.Select(request, source.Token));
    }
}
