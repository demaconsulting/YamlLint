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

using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Unit tests for <see cref="FixResult"/>.
/// </summary>
public class FixResultTests
{
    /// <summary>
    ///     Creates a problem.
    /// </summary>
    /// <param name="path">The file of the problem.</param>
    /// <param name="level">The level of the problem.</param>
    /// <param name="line">The line of the problem.</param>
    /// <returns>The problem.</returns>
    private static LintProblem Problem(string path, RuleLevel level, int line) =>
        new(path, line, 1, level, "rule", "message");

    /// <summary>
    ///     Creates a fixed file.
    /// </summary>
    /// <param name="path">The display path.</param>
    /// <param name="changed">Whether the text changed.</param>
    /// <param name="applied">The number of applied fixes.</param>
    /// <param name="problems">The remaining problems.</param>
    /// <returns>The file.</returns>
    private static FixedFile File(string path, bool changed, int applied, params LintProblem[] problems) =>
        new(
            path,
            "a\n",
            changed ? "b\n" : "a\n",
            changed ? 1 : 0,
            false,
            [.. Enumerable.Range(1, applied).Select(i => new AppliedFix("rule", i, 1, "message", 1))],
            [],
            problems);

    /// <summary>
    ///     Validates that a result without files has no counts.
    /// </summary>
    [Fact]
    public void FixResult_Constructor_NoFilesAndNoFailures_HasZeroCounts()
    {
        // Arrange: no preparation is needed
        // Act: create the result
        var result = new FixResult([], []);

        // Assert: every count is zero and every list is empty
        Assert.Multiple(
            () => Assert.Equal(0, result.FilesChecked),
            () => Assert.Equal(0, result.FilesChanged),
            () => Assert.Equal(0, result.AppliedCount),
            () => Assert.Equal(0, result.ErrorCount),
            () => Assert.Equal(0, result.WarningCount),
            () => Assert.Empty(result.Files),
            () => Assert.Empty(result.Failures),
            () => Assert.Empty(result.RemainingProblems));
    }

    /// <summary>
    ///     Validates that the counts are computed from the files.
    /// </summary>
    [Fact]
    public void FixResult_Constructor_Files_ComputesCounts()
    {
        // Arrange: three files, of which two changed, with fixes and remaining problems of both levels
        var first = File("a.yaml", true, 2, Problem("a.yaml", RuleLevel.Error, 1));
        var second = File("b.yaml", false, 0, Problem("b.yaml", RuleLevel.Warning, 1), Problem("b.yaml", RuleLevel.Warning, 2));
        var third = File("c.yaml", true, 3, Problem("c.yaml", RuleLevel.Error, 5));

        // Act: create the result
        var result = new FixResult([first, second, third], []);

        // Assert: the counts add up
        Assert.Multiple(
            () => Assert.Equal(3, result.FilesChecked),
            () => Assert.Equal(2, result.FilesChanged),
            () => Assert.Equal(5, result.AppliedCount),
            () => Assert.Equal(2, result.ErrorCount),
            () => Assert.Equal(2, result.WarningCount));
    }

    /// <summary>
    ///     Validates that the remaining problems of all files are flattened in file order and keep their order within a file.
    /// </summary>
    [Fact]
    public void FixResult_RemainingProblems_AreFlattenedInFileOrder()
    {
        // Arrange: two files with two problems and one problem
        var first = Problem("a.yaml", RuleLevel.Error, 7);
        var second = Problem("a.yaml", RuleLevel.Warning, 3);
        var third = Problem("b.yaml", RuleLevel.Error, 1);

        // Act: create the result with the files in that order
        var result = new FixResult([File("a.yaml", false, 0, first, second), File("b.yaml", false, 0, third)], []);

        // Assert: the problems come in processing order, not sorted
        Assert.Equal([first, second, third], result.RemainingProblems);
    }

    /// <summary>
    ///     Validates that failures are kept and do not count as files or problems.
    /// </summary>
    [Fact]
    public void FixResult_Constructor_Failures_AreKeptAndNotCounted()
    {
        // Arrange: a failure and no files
        var failure = new FileFailure("missing.yaml", "the path does not exist");

        // Act: create the result
        var result = new FixResult([], [failure]);

        // Assert: the failure is listed and nothing is counted
        Assert.Multiple(
            () => Assert.Equal([failure], result.Failures),
            () => Assert.Equal(0, result.FilesChecked),
            () => Assert.Equal(0, result.ErrorCount));
    }

    /// <summary>
    ///     Validates that a file without a change and without a problem counts as checked only.
    /// </summary>
    [Fact]
    public void FixResult_Constructor_CleanUnchangedFile_IsOnlyChecked()
    {
        // Arrange: a clean file
        // Act: create the result
        var result = new FixResult([File("a.yaml", false, 0)], []);

        // Assert: it is checked and nothing else
        Assert.Multiple(
            () => Assert.Equal(1, result.FilesChecked),
            () => Assert.Equal(0, result.FilesChanged),
            () => Assert.Equal(0, result.AppliedCount),
            () => Assert.Empty(result.RemainingProblems));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void FixResult_Constructor_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: no preparation is needed
        // Act and assert: both lists are required
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => new FixResult(null!, [])),
            () => Assert.Throws<ArgumentNullException>(() => new FixResult([], null!)));
    }

    /// <summary>
    ///     Validates that null elements are rejected.
    /// </summary>
    [Fact]
    public void FixResult_Constructor_NullElements_ThrowArgumentNullException()
    {
        // Arrange: no preparation is needed
        // Act and assert: a null file and a null failure are rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => new FixResult([null!], [])),
            () => Assert.Throws<ArgumentNullException>(() => new FixResult([], [null!])));
    }

    /// <summary>
    ///     Validates that the lists are copies that cannot be changed.
    /// </summary>
    [Fact]
    public void FixResult_Lists_AreReadOnlyCopies()
    {
        // Arrange: mutable lists and a result made from them
        var files = new List<FixedFile> { File("a.yaml", true, 1) };
        var failures = new List<FileFailure> { new("b.yaml", "cannot read the file") };
        var result = new FixResult(files, failures);

        // Act: change the source lists
        files.Clear();
        failures.Clear();

        // Assert: the result is unchanged and its lists cannot be changed through a cast
        Assert.Multiple(
            () => Assert.Single(result.Files),
            () => Assert.Single(result.Failures),
            () => Assert.Equal(1, result.FilesChecked),
            () => Assert.Throws<NotSupportedException>(() => ((IList<FixedFile>)result.Files).Clear()),
            () => Assert.Throws<NotSupportedException>(() => ((IList<FileFailure>)result.Failures).Clear()),
            () => Assert.Throws<NotSupportedException>(() => ((IList<LintProblem>)result.RemainingProblems).Clear()));
    }
}
