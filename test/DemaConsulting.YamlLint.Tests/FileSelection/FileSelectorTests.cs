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
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.FileSelection;

/// <summary>
///     Unit tests for <see cref="FileSelector"/> and the records that describe its input and output.
/// </summary>
/// <remarks>
///     The tests build small directory trees in a temporary folder and select from them, so they exercise
///     the real file system. Every test uses its own folder and passes the working directory explicitly, so
///     the tests do not depend on the current directory and can run in parallel.
/// </remarks>
public class FileSelectorTests
{
    /// <summary>
    ///     The YAML file patterns that most tests use.
    /// </summary>
    private static readonly string[] YamlPatterns = ["*.yaml", "*.yml"];

    /// <summary>
    ///     Selects files with the cancellation token of the running test.
    /// </summary>
    /// <param name="request">The selection request.</param>
    /// <returns>The selection result.</returns>
    private static FileSelectionResult Select(FileSelectionRequest request) =>
        FileSelector.Select(request, TestContext.Current.CancellationToken);

    /// <summary>
    ///     Selects from a directory with the usual patterns and returns the display paths.
    /// </summary>
    /// <param name="directory">The working directory.</param>
    /// <param name="ignore">The ignore patterns, one per line.</param>
    /// <param name="paths">The paths to select from; empty to select from the working directory.</param>
    /// <returns>The display paths of the selected files, in order.</returns>
    private static List<string> SelectDisplayPaths(TempDirectory directory, string ignore = "", params string[] paths)
    {
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            Paths = paths,
            YamlFiles = YamlPatterns,
            Ignore = IgnorePatternSet.Parse(ignore)
        });
        return [.. result.Files.Select(f => f.DisplayPath)];
    }

    /// <summary>
    ///     Validates that walking a directory selects the files that match the patterns, at any depth.
    /// </summary>
    [Fact]
    public void FileSelector_Select_Directory_SelectsMatchingFilesRecursively()
    {
        // Arrange: matching and non-matching files at several depths
        using var directory = new TempDirectory();
        directory.WriteFile("a.yaml");
        directory.WriteFile("sub/b.yml");
        directory.WriteFile("sub/deeper/c.yaml");
        directory.WriteFile("sub/notes.txt");
        directory.WriteFile("readme.md");

        // Act: select from the working directory
        var selected = SelectDisplayPaths(directory);

        // Assert: only the YAML files are selected, with relative display paths
        Assert.Equal(["a.yaml", "sub/b.yml", "sub/deeper/c.yaml"], selected);
    }

    /// <summary>
    ///     Validates that a hidden directory is walked, so that files such as workflows are linted.
    /// </summary>
    [Fact]
    public void FileSelector_Select_HiddenDirectory_IsWalked()
    {
        // Arrange: a workflow file in a hidden directory
        using var directory = new TempDirectory();
        directory.WriteFile(".github/workflows/ci.yml");

        // Act: select from the working directory
        var selected = SelectDisplayPaths(directory);

        // Assert: the file in the hidden directory is selected
        Assert.Equal([".github/workflows/ci.yml"], selected);
    }

    /// <summary>
    ///     Validates that the file patterns are matched against the path relative to the root, so that an
    ///     anchored pattern selects only the top level.
    /// </summary>
    [Fact]
    public void FileSelector_Select_AnchoredYamlFilesPattern_SelectsOnlyTopLevel()
    {
        // Arrange: files at the top level and below, and a pattern anchored to the root
        using var directory = new TempDirectory();
        directory.WriteFile("top.yaml");
        directory.WriteFile("sub/below.yaml");

        // Act: select with an anchored pattern
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            YamlFiles = ["/*.yaml"]
        });

        // Assert: only the top-level file is selected
        Assert.Equal(["top.yaml"], result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that a file that is named explicitly is selected even when the file patterns do not
    ///     match it.
    /// </summary>
    [Fact]
    public void FileSelector_Select_ExplicitFileNotMatchingPatterns_IsSelected()
    {
        // Arrange: a file that the patterns do not match
        using var directory = new TempDirectory();
        directory.WriteFile("settings.conf");

        // Act: name the file explicitly
        var selected = SelectDisplayPaths(directory, "", "settings.conf");

        // Assert: the file is selected
        Assert.Equal(["settings.conf"], selected);
    }

    /// <summary>
    ///     Validates that a file that is named explicitly is still subject to the ignore patterns.
    /// </summary>
    [Fact]
    public void FileSelector_Select_ExplicitFileIgnored_IsNotSelected()
    {
        // Arrange: a file that the ignore patterns cover
        using var directory = new TempDirectory();
        directory.WriteFile("generated/out.yaml");
        directory.WriteFile("kept.yaml");

        // Act: name both files explicitly
        var selected = SelectDisplayPaths(directory, "generated/", "generated/out.yaml", "kept.yaml");

        // Assert: only the file that is not ignored is selected
        Assert.Equal(["kept.yaml"], selected);
    }

    /// <summary>
    ///     Validates that an ignored directory is skipped, together with everything in it.
    /// </summary>
    [Fact]
    public void FileSelector_Select_IgnoredDirectory_IsSkipped()
    {
        // Arrange: a directory that the patterns ignore at any depth, and one file outside it
        using var directory = new TempDirectory();
        directory.WriteFile("vendor/a.yaml");
        directory.WriteFile("src/vendor/deep/b.yaml");
        directory.WriteFile("src/c.yaml");

        // Act: select with the directory pattern
        var selected = SelectDisplayPaths(directory, "vendor/");

        // Assert: everything below any vendor directory is skipped
        Assert.Equal(["src/c.yaml"], selected);
    }

    /// <summary>
    ///     Validates that a negation can re-include a file below an ignored directory.
    /// </summary>
    [Fact]
    public void FileSelector_Select_NegationBelowIgnoredDirectory_KeepsFile()
    {
        // Arrange: the documented yamllint example: ignore bin, but keep files with a given suffix
        using var directory = new TempDirectory();
        directory.WriteFile("bin/x.lint-me-anyway.yaml");
        directory.WriteFile("bin/y.yaml");
        directory.WriteFile("top.yaml");

        // Act: select with the directory pattern and the negation
        var selected = SelectDisplayPaths(directory, "/bin/\n!/bin/*.lint-me-anyway.yaml");

        // Assert: the re-included file is selected, the others in bin are not
        Assert.Equal(["bin/x.lint-me-anyway.yaml", "top.yaml"], selected);
    }

    /// <summary>
    ///     Validates that the file patterns and the ignore patterns are relative to the root when it differs
    ///     from the working directory.
    /// </summary>
    [Fact]
    public void FileSelector_Select_RootDiffersFromWorkingDirectory_PatternsRelativeToRoot()
    {
        // Arrange: a project folder below the working directory with a generated folder
        using var directory = new TempDirectory();
        directory.WriteFile("proj/a.yaml");
        directory.WriteFile("proj/gen/b.yaml");
        directory.WriteFile("gen/c.yaml");

        // Act: select from the working directory with the root at the project folder and an anchored pattern
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            Root = directory.Combine("proj"),
            YamlFiles = YamlPatterns,
            Ignore = IgnorePatternSet.Parse("/gen/")
        });

        // Assert: gen below the root is ignored, gen next to the root is not covered by the pattern
        Assert.Equal(["gen/c.yaml", "proj/a.yaml"], result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that a directory outside the root is walked without applying the ignore patterns.
    /// </summary>
    [Fact]
    public void FileSelector_Select_DirectoryOutsideRoot_IgnorePatternsDoNotApply()
    {
        // Arrange: a root folder and a sibling folder with a file that the pattern would ignore
        using var directory = new TempDirectory();
        directory.CreateDirectory("root");
        directory.WriteFile("other/data.yaml");
        directory.WriteFile("other/more.txt");

        // Act: select from the sibling folder
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            Root = directory.Combine("root"),
            Paths = ["other"],
            YamlFiles = YamlPatterns,
            Ignore = IgnorePatternSet.Parse("*.yaml")
        });

        // Assert: the file is selected because nothing outside the root is ignored
        Assert.Equal(["other/data.yaml"], result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that a missing path is reported as a failure while the other paths are still processed.
    /// </summary>
    [Fact]
    public void FileSelector_Select_MissingPath_ReportsFailureAndContinues()
    {
        // Arrange: one existing file and one missing path between two arguments
        using var directory = new TempDirectory();
        directory.WriteFile("present.yaml");

        // Act: select from the missing path first and the existing file second
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            Paths = ["missing.yaml", "present.yaml"],
            YamlFiles = YamlPatterns
        });

        // Assert: the failure names the path and the other file is still selected
        var failure = Assert.Single(result.Failures);
        Assert.Equal("missing.yaml", failure.Path);
        Assert.Contains("no such file or directory", failure.Message);
        Assert.Equal(["present.yaml"], result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that a path that is not valid is reported as a failure instead of throwing.
    /// </summary>
    [Fact]
    public void FileSelector_Select_InvalidPath_ReportsFailure()
    {
        // Arrange: a path with a null character
        using var directory = new TempDirectory();

        // Act: select from it
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            Paths = ["bad\0name.yaml"],
            YamlFiles = YamlPatterns
        });

        // Assert: a failure is reported
        var failure = Assert.Single(result.Failures);
        Assert.Contains("invalid path", failure.Message);
        Assert.Empty(result.Files);
    }

    /// <summary>
    ///     Validates that a path that is too long, and a path with an unsupported syntax, are reported as
    ///     failures instead of escaping as exceptions, whichever way the platform treats them.
    /// </summary>
    [Fact]
    public void FileSelector_Select_OverlongAndUnsupportedPaths_AreFailuresNotExceptions()
    {
        // Arrange: a path longer than any platform accepts, a path with a colon after the second character
        // (not supported on Windows), and a valid file
        using var directory = new TempDirectory();
        directory.WriteFile("present.yaml");
        var overlong = new string('a', 40000) + ".yaml";
        const string Unsupported = "ab:c.yaml";

        // Act: select from them; the call must not throw
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            Paths = [overlong, Unsupported, "present.yaml"],
            YamlFiles = YamlPatterns
        });

        // Assert: each bad path is one failure that names it, and the valid file is still selected
        Assert.Equal([overlong, Unsupported], result.Failures.Select(f => f.Path));
        Assert.All(result.Failures, failure => Assert.False(string.IsNullOrEmpty(failure.Message)));
        Assert.Equal(["present.yaml"], result.Files.Select(f => f.DisplayPath));
        if (OperatingSystem.IsWindows())
        {
            // Windows rejects the overlong path while normalizing it; the colon is only rejected by later file system calls
            Assert.StartsWith("invalid path", result.Failures[0].Message);
        }
    }

    /// <summary>
    ///     Validates that the files found below a directory are ordered by relative path with ordinal
    ///     comparison, whatever the order in which they were created.
    /// </summary>
    [Fact]
    public void FileSelector_Select_Directory_OrdersFilesByOrdinalPath()
    {
        // Arrange: files created in an order that differs from the expected order
        using var directory = new TempDirectory();
        directory.WriteFile("z.yaml");
        directory.WriteFile("b/x.yaml");
        directory.WriteFile("B.yaml");
        directory.WriteFile("a-b.yaml");
        directory.WriteFile("a.yaml");
        directory.WriteFile("a/c.yaml");

        // Act: select from the working directory
        var selected = SelectDisplayPaths(directory);

        // Assert: ordinal order of the relative paths: uppercase before lowercase, and "-" before "." before "/"
        Assert.Equal(["B.yaml", "a-b.yaml", "a.yaml", "a/c.yaml", "b/x.yaml", "z.yaml"], selected);
    }

    /// <summary>
    ///     Validates that explicit arguments keep their order and that each directory contributes its files
    ///     in order at the position of the argument.
    /// </summary>
    [Fact]
    public void FileSelector_Select_ExplicitArguments_KeepArgumentOrder()
    {
        // Arrange: two directories and a file
        using var directory = new TempDirectory();
        directory.WriteFile("beta/two.yaml");
        directory.WriteFile("beta/one.yaml");
        directory.WriteFile("alpha/only.yaml");
        directory.WriteFile("single.yaml");

        // Act: name the arguments in a non-alphabetical order
        var selected = SelectDisplayPaths(directory, "", "single.yaml", "beta", "alpha");

        // Assert: the order follows the arguments, with the files of a directory ordered
        Assert.Equal(["single.yaml", "beta/one.yaml", "beta/two.yaml", "alpha/only.yaml"], selected);
    }

    /// <summary>
    ///     Validates that a file reached more than once is selected once, at its first position.
    /// </summary>
    [Fact]
    public void FileSelector_Select_DuplicatePaths_SelectsFileOnce()
    {
        // Arrange: a file that is named twice and is also inside a named directory
        using var directory = new TempDirectory();
        directory.WriteFile("sub/a.yaml");

        // Act: name the file, the directory containing it, and the file again with a different spelling
        var selected = SelectDisplayPaths(directory, "", "sub/a.yaml", "sub", "./sub/../sub/a.yaml");

        // Assert: one entry
        Assert.Equal(["sub/a.yaml"], selected);
    }

    /// <summary>
    ///     Validates the display path of a file inside and a file outside the working directory.
    /// </summary>
    [Fact]
    public void FileSelector_Select_DisplayPath_RelativeInsideAndAbsoluteOutside()
    {
        // Arrange: a working directory with a file, and a file in a folder outside of it
        using var directory = new TempDirectory();
        directory.WriteFile("work/inside.yaml");
        var outside = directory.WriteFile("elsewhere/outside.yaml");

        // Act: select both files with the working directory below the temporary folder
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Combine("work"),
            Paths = [directory.Combine("work/inside.yaml"), outside],
            YamlFiles = YamlPatterns
        });

        // Assert: relative with slashes inside, absolute with slashes outside
        Assert.Equal("inside.yaml", result.Files[0].DisplayPath);
        Assert.Equal(outside.Replace('\\', '/'), result.Files[1].DisplayPath);
        Assert.Equal(outside, result.Files[1].FullPath);
    }

    /// <summary>
    ///     Validates that no paths means the working directory.
    /// </summary>
    [Fact]
    public void FileSelector_Select_NoPaths_UsesWorkingDirectory()
    {
        // Arrange: a file in the working directory and no paths
        using var directory = new TempDirectory();
        directory.WriteFile("a.yaml");

        // Act: select without paths
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            YamlFiles = YamlPatterns
        });

        // Assert: the file is selected with its full path
        var file = Assert.Single(result.Files);
        Assert.Equal(directory.Combine("a.yaml"), file.FullPath);
        Assert.Empty(result.Failures);
    }

    /// <summary>
    ///     Validates that the current directory is used when no working directory is given.
    /// </summary>
    [Fact]
    public void FileSelector_Select_NoWorkingDirectory_UsesCurrentDirectory()
    {
        // Arrange: a request without a working directory that names the current directory explicitly by
        // its full path, so that the result does not depend on what the current directory holds
        using var directory = new TempDirectory();
        var file = directory.WriteFile("a.yaml");

        // Act: select the file by its full path without a working directory
        var result = Select(new FileSelectionRequest
        {
            Paths = [file],
            YamlFiles = YamlPatterns
        });

        // Assert: the file is selected
        Assert.Equal(file, Assert.Single(result.Files).FullPath);
    }

    /// <summary>
    ///     Validates that an empty list of file patterns selects nothing when walking, but still selects
    ///     explicit files.
    /// </summary>
    [Fact]
    public void FileSelector_Select_NoYamlFilePatterns_WalkSelectsNothing()
    {
        // Arrange: a YAML file and no patterns
        using var directory = new TempDirectory();
        directory.WriteFile("a.yaml");

        // Act: walk the directory, and name the file explicitly
        var walked = Select(new FileSelectionRequest { WorkingDirectory = directory.Path, YamlFiles = [] });
        var named = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            Paths = ["a.yaml"],
            YamlFiles = []
        });

        // Assert: walking selects nothing, naming selects the file
        Assert.Empty(walked.Files);
        Assert.Single(named.Files);
    }

    /// <summary>
    ///     Validates that a canceled token stops the selection.
    /// </summary>
    [Fact]
    public void FileSelector_Select_CanceledToken_ThrowsOperationCanceledException()
    {
        // Arrange: a directory and a token that is already canceled
        using var directory = new TempDirectory();
        directory.WriteFile("a.yaml");
        using var source = new CancellationTokenSource();
        source.Cancel();
        var request = new FileSelectionRequest { WorkingDirectory = directory.Path, YamlFiles = YamlPatterns };

        // Act and assert: the selection observes the token
        Assert.Throws<OperationCanceledException>(() => FileSelector.Select(request, source.Token));
    }

    /// <summary>
    ///     Validates that a symbolic link to a directory is not followed, when the platform allows creating
    ///     one.
    /// </summary>
    [Fact]
    public void FileSelector_Select_SymbolicLinkToDirectory_IsNotFollowed()
    {
        // Arrange: a real directory with a file, and a link to it; skip when links cannot be created
        using var directory = new TempDirectory();
        directory.WriteFile("real/a.yaml");
        try
        {
            Directory.CreateSymbolicLink(directory.Combine("link"), directory.Combine("real"));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            Assert.Skip("Symbolic links cannot be created on this machine: " + exception.Message);
        }

        // Act: select from the working directory
        var selected = SelectDisplayPaths(directory);

        // Assert: the file is found once, through the real directory only
        Assert.Equal(["real/a.yaml"], selected);
    }

    /// <summary>
    ///     Validates that a directory that is named explicitly is walked even when it is a symbolic link,
    ///     while a symbolic link that is found inside it is not followed, when the platform allows creating
    ///     links.
    /// </summary>
    [Fact]
    public void FileSelector_Select_ExplicitSymbolicLinkToDirectory_IsWalkedButLinksInsideAreNot()
    {
        // Arrange: a real directory with a file and a link to another real directory, and a link to the
        // first one that is named explicitly; skip when links cannot be created
        using var directory = new TempDirectory();
        directory.WriteFile("real/a.yaml");
        directory.WriteFile("other/b.yaml");
        try
        {
            Directory.CreateSymbolicLink(directory.Combine("real/inner-link"), directory.Combine("other"));
            Directory.CreateSymbolicLink(directory.Combine("link"), directory.Combine("real"));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            Assert.Skip("Symbolic links cannot be created on this machine: " + exception.Message);
        }

        // Act: select from the link that is named explicitly
        var result = Select(new FileSelectionRequest
        {
            WorkingDirectory = directory.Path,
            Paths = ["link"],
            YamlFiles = YamlPatterns
        });

        // Assert: the named link is walked and the link inside it is not followed
        Assert.Empty(result.Failures);
        Assert.Equal(["link/a.yaml"], result.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that a missing request is rejected.
    /// </summary>
    [Fact]
    public void FileSelector_Select_NullRequest_ThrowsArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: the missing request is rejected
        Assert.Throws<ArgumentNullException>(() => FileSelector.Select(null!, TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Validates that a request copies the lists that are assigned to it, so that changing the caller's
    ///     lists afterwards has no effect, and that the lists it returns are read-only.
    /// </summary>
    [Fact]
    public void FileSelector_Request_AssignedLists_AreCopiedAndReadOnly()
    {
        // Arrange: caller-owned lists assigned to a request
        var paths = new List<string> { "a" };
        var patterns = new List<string> { "*.yaml" };
        var request = new FileSelectionRequest { Paths = paths, YamlFiles = patterns };

        // Act: change the caller's lists, and try to change the lists of the request
        paths.Add("b");
        patterns.Clear();
        var pathList = (ICollection<string>)request.Paths;
        var patternList = (ICollection<string>)request.YamlFiles;

        // Assert: the request is unchanged, and its lists are read-only even when cast
        Assert.Multiple(
            () => Assert.Equal(["a"], request.Paths),
            () => Assert.Equal(["*.yaml"], request.YamlFiles),
            () => Assert.True(pathList.IsReadOnly),
            () => Assert.True(patternList.IsReadOnly),
            () => Assert.Throws<NotSupportedException>(() => pathList.Add("c")),
            () => Assert.Throws<NotSupportedException>(() => patternList.Clear()));
    }

    /// <summary>
    ///     Validates that a request rejects null lists, null elements, and a null ignore set when they are
    ///     assigned.
    /// </summary>
    [Fact]
    public void FileSelector_Request_NullValues_AreRejectedOnAssignment()
    {
        // Arrange: no setup required

        // Act and assert: each null value is rejected where it is assigned
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => new FileSelectionRequest { YamlFiles = null! }),
            () => Assert.Throws<ArgumentNullException>(() => new FileSelectionRequest { YamlFiles = [], Paths = null! }),
            () => Assert.Throws<ArgumentNullException>(() => new FileSelectionRequest { YamlFiles = [], Paths = [null!] }),
            () => Assert.Throws<ArgumentNullException>(() => new FileSelectionRequest { YamlFiles = [null!] }),
            () => Assert.Throws<ArgumentNullException>(() => new FileSelectionRequest { YamlFiles = [], Ignore = null! }));
    }

    /// <summary>
    ///     Validates that a result copies the lists that it is created with and that its lists are read-only,
    ///     also for the result that a selection returns.
    /// </summary>
    [Fact]
    public void FileSelector_Result_Lists_AreCopiedAndReadOnly()
    {
        // Arrange: caller-owned lists, and a result from a real selection
        var files = new List<SelectedFile> { new("/a/b.yaml", "b.yaml") };
        var failures = new List<FileFailure> { new("x", "no such file or directory") };
        var created = new FileSelectionResult(files, failures);
        using var directory = new TempDirectory();
        directory.WriteFile("a.yaml");
        var selected = Select(new FileSelectionRequest { WorkingDirectory = directory.Path, Paths = ["missing"], YamlFiles = YamlPatterns });

        // Act: change the caller's lists
        files.Clear();
        failures.Clear();
        var createdFiles = (ICollection<SelectedFile>)created.Files;
        var selectedFailures = (ICollection<FileFailure>)selected.Failures;
        var (deconstructedFiles, deconstructedFailures) = created;

        // Assert: the created result is unchanged, and the lists of both results are read-only
        Assert.Multiple(
            () => Assert.Single(created.Files),
            () => Assert.Single(created.Failures),
            () => Assert.Same(created.Files, deconstructedFiles),
            () => Assert.Same(created.Failures, deconstructedFailures),
            () => Assert.True(createdFiles.IsReadOnly),
            () => Assert.Throws<NotSupportedException>(() => createdFiles.Add(new SelectedFile("/c.yaml", "c.yaml"))),
            () => Assert.True(selectedFailures.IsReadOnly),
            () => Assert.Throws<NotSupportedException>(() => selectedFailures.Clear()),
            () => Assert.True(((ICollection<SelectedFile>)selected.Files).IsReadOnly));
    }

    /// <summary>
    ///     Validates that a result rejects null lists and null elements.
    /// </summary>
    [Fact]
    public void FileSelector_Result_NullValues_Throw()
    {
        // Arrange: no setup required

        // Act and assert: null lists and null elements are rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => new FileSelectionResult(null!, [])),
            () => Assert.Throws<ArgumentNullException>(() => new FileSelectionResult([], null!)),
            () => Assert.Throws<ArgumentNullException>(() => new FileSelectionResult([null!], [])),
            () => Assert.Throws<ArgumentNullException>(() => new FileSelectionResult([], [null!])));
    }

    /// <summary>
    ///     Validates that the files that a walk collected are added with the cancellation token checked, so
    ///     that a cancellation after the walk is not missed.
    /// </summary>
    [Fact]
    public void FileSelector_AddFound_CanceledToken_ThrowsOperationCanceledException()
    {
        // Arrange: a walker whose token is canceled, and a walked file that is waiting to be added
        using var directory = new TempDirectory();
        var full = directory.WriteFile("a.yaml");
        using var source = new CancellationTokenSource();
        var walker = new SelectionWalker(
            directory.Path,
            directory.Path,
            IgnorePatternSet.Parse(YamlPatterns),
            IgnorePatternSet.Empty,
            source.Token);
        source.Cancel();

        // Act and assert: adding the collected files observes the token
        Assert.Throws<OperationCanceledException>(() => walker.AddFound([("a.yaml", full)]));
    }

    /// <summary>
    ///     Validates that a negation pattern that matches nothing in an ignored directory does not
    ///     re-include the files in it.
    /// </summary>
    [Fact]
    public void FileSelector_Select_NegationElsewhere_DoesNotReIncludeIgnoredDirectoryFiles()
    {
        // Arrange: an ignored directory, and a negation for a file name that is not in it
        using var directory = new TempDirectory();
        directory.WriteFile("vendor/a.yaml");
        directory.WriteFile("other/b.yaml");
        directory.WriteFile("c.yaml");

        // Act: select with the directory pattern and an unrelated negation
        var selected = SelectDisplayPaths(directory, "vendor/\n!c.yaml");

        // Assert: the files of the ignored directory stay ignored
        Assert.Equal(["c.yaml", "other/b.yaml"], selected);
    }

    /// <summary>
    ///     Validates that a negation of the directory itself stops it from being ignored.
    /// </summary>
    [Fact]
    public void FileSelector_Select_NegatedDirectory_IsWalkedAgain()
    {
        // Arrange: a directory that is ignored and then re-included as a whole
        using var directory = new TempDirectory();
        directory.WriteFile("vendor/a.yaml");
        directory.WriteFile("b.yaml");

        // Act: select with the directory pattern and its negation
        var selected = SelectDisplayPaths(directory, "vendor/\n!vendor/");

        // Assert: the files of the directory are selected
        Assert.Equal(["b.yaml", "vendor/a.yaml"], selected);
    }

    /// <summary>
    ///     Validates that a directory that cannot be listed is reported as a failure and that the other
    ///     paths are still selected; skipped where the restriction cannot be applied.
    /// </summary>
    [Fact]
    public void FileSelector_Select_UnreadableDirectory_ReportsFailureAndContinues()
    {
        // Arrange: a directory that the current user may not list, and a readable one
        using var directory = new TempDirectory();
        directory.WriteFile("locked/a.yaml");
        directory.WriteFile("open/b.yaml");
        var restore = DenyListing(directory.Combine("locked"));
        try
        {
            if (restore is null || CanList(directory.Combine("locked")))
            {
                Assert.Skip("The directory cannot be made unreadable on this machine, or the user may read it anyway.");
            }

            // Act: select from the working directory
            var result = Select(new FileSelectionRequest { WorkingDirectory = directory.Path, YamlFiles = YamlPatterns });

            // Assert: the directory is a failure that names it, and the other file is selected
            Assert.Multiple(
                () => Assert.Equal([directory.Combine("locked")], result.Failures.Select(f => f.Path)),
                () => Assert.Contains("cannot read directory", result.Failures[0].Message),
                () => Assert.Equal(["open/b.yaml"], result.Files.Select(f => f.DisplayPath)));
        }
        finally
        {
            restore?.Invoke();
        }
    }

    /// <summary>
    ///     Determines whether the files of a directory can be listed.
    /// </summary>
    /// <param name="directory">The directory.</param>
    /// <returns><see langword="true"/> when listing works.</returns>
    internal static bool CanList(string directory)
    {
        try
        {
            _ = Directory.EnumerateFileSystemEntries(directory).ToList();
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    ///     Stops the current user from listing a directory.
    /// </summary>
    /// <param name="directory">The directory.</param>
    /// <returns>An action that restores the access; <see langword="null"/> when the restriction cannot be applied.</returns>
    internal static Action? DenyListing(string directory)
    {
        try
        {
            return OperatingSystem.IsWindows() ? DenyListingOnWindows(directory) : DenyListingOnUnix(directory);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return null;
        }
    }

    /// <summary>
    ///     Stops the current user from listing a directory with an access control entry.
    /// </summary>
    /// <param name="directory">The directory.</param>
    /// <returns>An action that restores the access.</returns>
    [SupportedOSPlatform("windows")]
    private static Action DenyListingOnWindows(string directory)
    {
        var info = new DirectoryInfo(directory);
        var security = info.GetAccessControl();
        var rule = new FileSystemAccessRule(
            WindowsIdentity.GetCurrent().User!,
            FileSystemRights.ListDirectory,
            AccessControlType.Deny);
        security.AddAccessRule(rule);
        info.SetAccessControl(security);
        return () =>
        {
            security.RemoveAccessRule(rule);
            info.SetAccessControl(security);
        };
    }

    /// <summary>
    ///     Stops the current user from listing a directory by removing all permissions.
    /// </summary>
    /// <param name="directory">The directory.</param>
    /// <returns>An action that restores the access.</returns>
    [UnsupportedOSPlatform("windows")]
    private static Action DenyListingOnUnix(string directory)
    {
        File.SetUnixFileMode(directory, UnixFileMode.None);
        return () => File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }


    /// <summary>
    ///     Validates the value semantics of the result records.
    /// </summary>
    [Fact]
    public void FileSelector_Records_SameValues_AreEqual()
    {
        // Arrange: two equal files and failures
        var file1 = new SelectedFile("/a/b.yaml", "b.yaml");
        var file2 = new SelectedFile("/a/b.yaml", "b.yaml");
        var failure1 = new FileFailure("x", "no such file or directory");
        var failure2 = new FileFailure("x", "no such file or directory");

        // Act and assert: records compare by value
        Assert.Equal(file1, file2);
        Assert.Equal(failure1, failure2);
        Assert.Equal(new FileSelectionRequest { YamlFiles = [] }.Ignore, IgnorePatternSet.Empty);
    }
}
