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
