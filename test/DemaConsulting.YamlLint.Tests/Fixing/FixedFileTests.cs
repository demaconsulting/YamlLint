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
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Unit tests for <see cref="FixedFile"/>.
/// </summary>
public class FixedFileTests
{
    /// <summary>
    ///     An applied fix for the tests.
    /// </summary>
    private static readonly AppliedFix Applied = new("trailing-spaces", 1, 5, "trailing spaces", 1);

    /// <summary>
    ///     A refused fix for the tests.
    /// </summary>
    private static readonly RefusedFix Refused = new("document-start", 2, 1, "found forbidden document start", "the fix would change the data that the file loads to");

    /// <summary>
    ///     A problem for the tests.
    /// </summary>
    private static readonly LintProblem Problem = new("a.yaml", 3, 1, RuleLevel.Warning, "braces", "too many spaces inside braces", true);

    /// <summary>
    ///     Validates that the constructor stores every value.
    /// </summary>
    [Fact]
    public void FixedFile_Constructor_ValidArguments_StoresEveryValue()
    {
        // Arrange: values for every parameter
        // Act: create the file
        var file = new FixedFile("dir/a.yaml", "a: 1  \n", "a: 1\n", 2, true, [Applied], [Refused], [Problem], true);

        // Assert: every property has its value
        Assert.Multiple(
            () => Assert.Equal("dir/a.yaml", file.DisplayPath),
            () => Assert.Equal("a: 1  \n", file.OriginalText),
            () => Assert.Equal("a: 1\n", file.FixedText),
            () => Assert.Equal(2, file.PassCount),
            () => Assert.True(file.ReachedPassLimit),
            () => Assert.Equal([Applied], file.AppliedFixes),
            () => Assert.Equal([Refused], file.RefusedFixes),
            () => Assert.Equal([Problem], file.RemainingProblems),
            () => Assert.True(file.WasWritten));
    }

    /// <summary>
    ///     Validates that a file is not written unless it is said to be.
    /// </summary>
    [Fact]
    public void FixedFile_Constructor_WasWrittenOmitted_IsFalse()
    {
        // Arrange: no preparation is needed
        // Act: create the file without the last argument
        var file = new FixedFile("a.yaml", "a\n", "b\n", 1, false, [], [], []);

        // Assert: it was not written
        Assert.False(file.WasWritten);
    }

    /// <summary>
    ///     Validates that empty texts, an empty path, and no fixes are accepted.
    /// </summary>
    [Fact]
    public void FixedFile_Constructor_EmptyValues_AreAccepted()
    {
        // Arrange: no preparation is needed
        // Act: create the file from empty values
        var file = new FixedFile(string.Empty, string.Empty, string.Empty, 0, false, [], [], []);

        // Assert: the file is empty and unchanged
        Assert.Multiple(
            () => Assert.False(file.IsChanged),
            () => Assert.Empty(file.AppliedFixes),
            () => Assert.Empty(file.RefusedFixes),
            () => Assert.Empty(file.RemainingProblems));
    }

    /// <summary>
    ///     Validates that a null argument is rejected.
    /// </summary>
    [Fact]
    public void FixedFile_Constructor_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: no preparation is needed
        // Act and assert: each reference argument is checked
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => new FixedFile(null!, "a", "a", 0, false, [], [], [])),
            () => Assert.Throws<ArgumentNullException>(() => new FixedFile("a", null!, "a", 0, false, [], [], [])),
            () => Assert.Throws<ArgumentNullException>(() => new FixedFile("a", "a", null!, 0, false, [], [], [])),
            () => Assert.Throws<ArgumentNullException>(() => new FixedFile("a", "a", "a", 0, false, null!, [], [])),
            () => Assert.Throws<ArgumentNullException>(() => new FixedFile("a", "a", "a", 0, false, [], null!, [])),
            () => Assert.Throws<ArgumentNullException>(() => new FixedFile("a", "a", "a", 0, false, [], [], null!)));
    }

    /// <summary>
    ///     Validates that a null element of a list is rejected.
    /// </summary>
    [Fact]
    public void FixedFile_Constructor_NullListElements_ThrowArgumentNullException()
    {
        // Arrange: no preparation is needed
        // Act and assert: a null element of each list is checked
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => new FixedFile("a", "a", "a", 0, false, [null!], [], [])),
            () => Assert.Throws<ArgumentNullException>(() => new FixedFile("a", "a", "a", 0, false, [], [null!], [])),
            () => Assert.Throws<ArgumentNullException>(() => new FixedFile("a", "a", "a", 0, false, [], [], [null!])));
    }

    /// <summary>
    ///     Validates that a negative number of passes is rejected and zero is accepted.
    /// </summary>
    [Fact]
    public void FixedFile_Constructor_NegativePassCount_ThrowsArgumentOutOfRangeException()
    {
        // Arrange: no preparation is needed
        // Act and assert: -1 is rejected, 0 is accepted
        Assert.Multiple(
            () => Assert.Throws<ArgumentOutOfRangeException>(() => new FixedFile("a", "a", "a", -1, false, [], [], [])),
            () => Assert.Equal(0, new FixedFile("a", "a", "a", 0, false, [], [], []).PassCount));
    }

    /// <summary>
    ///     Validates that the lists are copies: changing the source list afterwards does not change the file.
    /// </summary>
    [Fact]
    public void FixedFile_Lists_AreCopiesOfTheSource()
    {
        // Arrange: three mutable lists
        var applied = new List<AppliedFix> { Applied };
        var refused = new List<RefusedFix> { Refused };
        var problems = new List<LintProblem> { Problem };
        var file = new FixedFile("a.yaml", "a", "b", 1, false, applied, refused, problems);

        // Act: change the source lists
        applied.Clear();
        refused.Add(Refused);
        problems.Clear();

        // Assert: the file still has what it was given
        Assert.Multiple(
            () => Assert.Single(file.AppliedFixes),
            () => Assert.Single(file.RefusedFixes),
            () => Assert.Single(file.RemainingProblems));
    }

    /// <summary>
    ///     Validates that the lists cannot be changed through a cast.
    /// </summary>
    [Fact]
    public void FixedFile_Lists_AreReadOnly()
    {
        // Arrange: a file with one entry in each list
        var file = new FixedFile("a.yaml", "a", "b", 1, false, [Applied], [Refused], [Problem]);

        // Act and assert: the lists are not lists that can be cast and changed
        Assert.Multiple(
            () => Assert.IsNotType<List<AppliedFix>>(file.AppliedFixes),
            () => Assert.Throws<NotSupportedException>(() => ((IList<AppliedFix>)file.AppliedFixes).Add(Applied)),
            () => Assert.Throws<NotSupportedException>(() => ((IList<RefusedFix>)file.RefusedFixes).Clear()),
            () => Assert.Throws<NotSupportedException>(() => ((IList<LintProblem>)file.RemainingProblems)[0] = Problem));
    }

    /// <summary>
    ///     Validates that a file whose fixed text equals the original is not changed, and that the comparison is ordinal.
    /// </summary>
    [Fact]
    public void FixedFile_IsChanged_EqualTexts_IsFalse()
    {
        // Arrange: a file whose fixed text is a copy of the original
        var original = new string("a: 1\n".AsSpan());
        var copy = new string("a: 1\n".AsSpan());
        var file = new FixedFile("a.yaml", original, copy, 0, false, [], [], []);

        // Act and assert: the texts are equal by value
        Assert.False(file.IsChanged);
    }

    /// <summary>
    ///     Validates that any difference of the texts makes the file changed, line endings and case included.
    /// </summary>
    /// <param name="original">The original text.</param>
    /// <param name="fixedText">The fixed text.</param>
    [Theory]
    [InlineData("a: 1\n", "a: 2\n")]
    [InlineData("a: 1\r\n", "a: 1\n")]
    [InlineData("a: 1", "a: 1\n")]
    [InlineData("A: 1\n", "a: 1\n")]
    [InlineData("a: 1\n", "")]
    [InlineData("", "a: 1\n")]
    public void FixedFile_IsChanged_DifferentTexts_IsTrue(string original, string fixedText)
    {
        // Arrange: a file with different texts
        var file = new FixedFile("a.yaml", original, fixedText, 1, false, [], [], []);

        // Act and assert: it is changed
        Assert.True(file.IsChanged);
    }

    /// <summary>
    ///     Validates that the diff is the unified diff of the two texts under the display path.
    /// </summary>
    [Fact]
    public void FixedFile_ToUnifiedDiff_ChangedFile_ReturnsDiffWithDisplayPath()
    {
        // Arrange: a file with one changed line
        var file = new FixedFile("src/a.yaml", "a: 1  \n", "a: 1\n", 1, false, [], [], []);

        // Act: create the diff
        var diff = file.ToUnifiedDiff();

        // Assert: the header names the display path and the hunk shows the change
        Assert.Equal("--- a/src/a.yaml\n+++ b/src/a.yaml\n@@ -1,1 +1,1 @@\n-a: 1  \n+a: 1\n", diff);
    }

    /// <summary>
    ///     Validates that an unchanged file has an empty diff.
    /// </summary>
    [Fact]
    public void FixedFile_ToUnifiedDiff_UnchangedFile_ReturnsEmptyString()
    {
        // Arrange: an unchanged file
        var file = new FixedFile("a.yaml", "a: 1\n", "a: 1\n", 0, false, [], [], []);

        // Act and assert: the diff is empty
        Assert.Equal(string.Empty, file.ToUnifiedDiff());
    }
}
