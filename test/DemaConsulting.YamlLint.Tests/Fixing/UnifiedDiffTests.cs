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

using System.Globalization;
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Unit tests for <see cref="UnifiedDiff"/>.
/// </summary>
public class UnifiedDiffTests
{
    /// <summary>
    ///     The path that the tests use in the header.
    /// </summary>
    private const string Path = "a.yaml";

    /// <summary>
    ///     Builds a text of numbered lines.
    /// </summary>
    /// <param name="count">The number of lines.</param>
    /// <param name="prefix">The text that starts each line.</param>
    /// <returns>The lines, each followed by a line feed.</returns>
    private static string Numbered(int count, string prefix = "l") =>
        string.Concat(Enumerable.Range(1, count).Select(i => prefix + i.ToString(CultureInfo.InvariantCulture) + "\n"));

    /// <summary>
    ///     Replaces one numbered line of a text.
    /// </summary>
    /// <param name="text">The text built by <see cref="Numbered"/>.</param>
    /// <param name="number">The 1-based number of the line to replace.</param>
    /// <returns>The text with the line replaced by <c>X</c> and its number.</returns>
    private static string WithChanged(string text, int number) =>
        text.Replace(
            "l" + number.ToString(CultureInfo.InvariantCulture) + "\n",
            "X" + number.ToString(CultureInfo.InvariantCulture) + "\n",
            StringComparison.Ordinal);

    /// <summary>
    ///     Counts the hunks of a diff.
    /// </summary>
    /// <param name="diff">The diff.</param>
    /// <returns>The number of hunk headers.</returns>
    private static int HunkCount(string diff) => diff.Split('\n').Count(line => line.StartsWith("@@ ", StringComparison.Ordinal));

    /// <summary>
    ///     Validates that equal texts give an empty diff.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_EqualTexts_ReturnsEmptyString()
    {
        // Arrange: one text twice

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, "a: 1\n", "a: 1\n");

        // Assert: nothing is shown
        Assert.Equal(string.Empty, diff);
    }

    /// <summary>
    ///     Validates that two empty texts give an empty diff.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_BothTextsEmpty_ReturnsEmptyString()
    {
        // Arrange: two empty texts

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, string.Empty, string.Empty);

        // Assert: nothing is shown
        Assert.Equal(string.Empty, diff);
    }

    /// <summary>
    ///     Validates that one changed line is shown with three lines of context on each side.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_OneChangedLine_ShowsThreeLinesOfContext()
    {
        // Arrange: ten lines of which the fifth changes
        var original = Numbered(10);
        var modified = WithChanged(original, 5);

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: the header, the hunk with three lines of context, the removal, and the addition
        Assert.Equal(
            "--- a/a.yaml\n+++ b/a.yaml\n@@ -2,7 +2,7 @@\n l2\n l3\n l4\n-l5\n+X5\n l6\n l7\n l8\n",
            diff);
    }

    /// <summary>
    ///     Validates that the context stops at the start and at the end of the text.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_ChangeNearTheEdges_ContextStopsAtTheText()
    {
        // Arrange: three lines of which the first, and then the last, change
        const string original = "l1\nl2\nl3\n";

        // Act: create both diffs
        var first = UnifiedDiff.Create(Path, original, "X1\nl2\nl3\n");
        var last = UnifiedDiff.Create(Path, original, "l1\nl2\nX3\n");

        // Assert: each hunk covers the whole text
        Assert.Multiple(
            () => Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,3 +1,3 @@\n-l1\n+X1\n l2\n l3\n", first),
            () => Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,3 +1,3 @@\n l1\n l2\n-l3\n+X3\n", last));
    }

    /// <summary>
    ///     Validates that two changes that are far apart give two hunks with their own line numbers.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_TwoDistantChanges_ShowsTwoHunks()
    {
        // Arrange: twenty lines of which the third and the eighteenth change
        var original = Numbered(20);
        var modified = WithChanged(WithChanged(original, 3), 18);

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: two hunks, the second one starting three lines before its change
        Assert.Multiple(
            () => Assert.Equal(2, HunkCount(diff)),
            () => Assert.Contains("@@ -1,6 +1,6 @@\n", diff, StringComparison.Ordinal),
            () => Assert.Contains("@@ -15,6 +15,6 @@\n", diff, StringComparison.Ordinal),
            () => Assert.DoesNotContain(" l10\n", diff, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that two changes with six unchanged lines between them are merged into one hunk.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_ChangesSixLinesApart_AreMergedIntoOneHunk()
    {
        // Arrange: lines 3 and 10 change, with six lines between them
        var original = Numbered(14);
        var modified = WithChanged(WithChanged(original, 3), 10);

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: one hunk that contains the lines between the changes
        Assert.Multiple(
            () => Assert.Equal(1, HunkCount(diff)),
            () => Assert.Contains(" l6\n", diff, StringComparison.Ordinal),
            () => Assert.Contains("@@ -1,13 +1,13 @@\n", diff, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that two changes with seven unchanged lines between them are not merged, because their contexts do not touch.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_ChangesSevenLinesApart_AreTwoHunks()
    {
        // Arrange: lines 3 and 11 change, with seven lines between them
        var original = Numbered(14);
        var modified = WithChanged(WithChanged(original, 3), 11);

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: two hunks, and the line in the middle is not shown
        Assert.Multiple(
            () => Assert.Equal(2, HunkCount(diff)),
            () => Assert.DoesNotContain(" l7\n", diff, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that adjacent changed lines form one block of removals followed by additions.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_SeveralAdjacentChangedLines_ShowsRemovalsBeforeAdditions()
    {
        // Arrange: two adjacent lines that change
        const string original = "a\nb\nc\nd\ne\n";
        const string modified = "a\nX\nY\nd\ne\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: the removals come first
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,5 +1,5 @@\n a\n-b\n-c\n+X\n+Y\n d\n e\n", diff);
    }

    /// <summary>
    ///     Validates that an inserted line is shown as an addition.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_InsertionInTheMiddle_ShowsAddition()
    {
        // Arrange: a text and the same text with a line inserted
        const string original = "a\nb\n";
        const string modified = "a\nX\nb\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: one addition between the context lines
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,2 +1,3 @@\n a\n+X\n b\n", diff);
    }

    /// <summary>
    ///     Validates that a line inserted at the start is shown with the following lines as context.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_InsertionAtStart_ShowsAdditionBeforeContext()
    {
        // Arrange: a text and the same text with the document start marker added
        const string original = "a: 1\nb: 2\n";
        const string modified = "---\na: 1\nb: 2\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: the addition comes first
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,2 +1,3 @@\n+---\n a: 1\n b: 2\n", diff);
    }

    /// <summary>
    ///     Validates that a line inserted at the end is shown after its context.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_InsertionAtEnd_ShowsAdditionAfterContext()
    {
        // Arrange: a text and the same text with a line added
        const string original = "a: 1\nb: 2\n";
        const string modified = "a: 1\nb: 2\n...\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: the addition comes last
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,2 +1,3 @@\n a: 1\n b: 2\n+...\n", diff);
    }

    /// <summary>
    ///     Validates that a line deleted at the start is shown before its context.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_DeletionAtStart_ShowsRemovalBeforeContext()
    {
        // Arrange: a text and the same text without its first line
        const string original = "---\na: 1\nb: 2\n";
        const string modified = "a: 1\nb: 2\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: the removal comes first
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,3 +1,2 @@\n----\n a: 1\n b: 2\n", diff);
    }

    /// <summary>
    ///     Validates that a line deleted at the end is shown after its context.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_DeletionAtEnd_ShowsRemovalAfterContext()
    {
        // Arrange: a text and the same text without its last line
        const string original = "a: 1\nb: 2\nc: 3\n";
        const string modified = "a: 1\nb: 2\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: the removal comes last
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,3 +1,2 @@\n a: 1\n b: 2\n-c: 3\n", diff);
    }

    /// <summary>
    ///     Validates that a text that becomes empty starts its new range at line 0.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_ModifiedTextEmpty_ShowsOnlyRemovals()
    {
        // Arrange: a text and an empty text
        const string original = "a\nb\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, string.Empty);

        // Assert: the new range is empty and starts at line 0
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,2 +0,0 @@\n-a\n-b\n", diff);
    }

    /// <summary>
    ///     Validates that an original text that was empty starts its old range at line 0.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_OriginalTextEmpty_ShowsOnlyAdditions()
    {
        // Arrange: an empty text and a text of two lines
        const string modified = "a\nb\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, string.Empty, modified);

        // Assert: the old range is empty and starts at line 0
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -0,0 +1,2 @@\n+a\n+b\n", diff);
    }

    /// <summary>
    ///     Validates that a last line without a terminator is followed by the marker line, on the side that lacks the terminator.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_FinalNewlineAdded_MarksTheOldLineWithoutNewline()
    {
        // Arrange: a text without final line feed and the same text with one
        const string original = "a\nb";
        const string modified = "a\nb\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: the removed line is marked
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,2 +1,2 @@\n a\n-b\n\\ No newline at end of file\n+b\n", diff);
    }

    /// <summary>
    ///     Validates that a final line feed that is removed marks the new line.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_FinalNewlineRemoved_MarksTheNewLineWithoutNewline()
    {
        // Arrange: a text with a final line feed and the same text without
        const string original = "a\nb\n";
        const string modified = "a\nb";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: the added line is marked
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,2 +1,2 @@\n a\n-b\n+b\n\\ No newline at end of file\n", diff);
    }

    /// <summary>
    ///     Validates that a context line without a terminator at the end of both texts is marked too.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_CommonLastLineWithoutNewline_IsMarkedAsContext()
    {
        // Arrange: two texts that differ in the first line and share a last line without terminator
        const string original = "a\nb";
        const string modified = "X\nb";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: the context line is followed by the marker
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,2 +1,2 @@\n-a\n+X\n b\n\\ No newline at end of file\n", diff);
    }

    /// <summary>
    ///     Validates that a change of the line ending style shows every line as changed, and keeps the carriage returns in the lines.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_CrlfVersusLf_ShowsEveryLineAsChanged()
    {
        // Arrange: a text with CRLF and the same text with LF
        const string original = "a\r\nb\r\n";
        const string modified = "a\nb\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: both lines are removed and added again, each with its own terminator
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,2 +1,2 @@\n-a\r\n-b\r\n+a\n+b\n", diff);
    }

    /// <summary>
    ///     Validates that a single line whose terminator changes is the only changed line.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_OneLineEndingChanged_ShowsOnlyThatLine()
    {
        // Arrange: a text in which the second line ends with CRLF instead of LF
        const string original = "a\nb\nc\n";
        const string modified = "a\nb\r\nc\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: only the second line is changed
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,3 +1,3 @@\n a\n-b\n+b\r\n c\n", diff);
    }

    /// <summary>
    ///     Validates that the header uses the path as given, below <c>a/</c> and <c>b/</c>.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_Path_IsUsedInBothHeaderLines()
    {
        // Arrange: a path with directories and a space
        const string path = "dir/sub dir/file.yaml";

        // Act: create the diff
        var diff = UnifiedDiff.Create(path, "a\n", "b\n");

        // Assert: the header names the path twice
        Assert.StartsWith("--- a/dir/sub dir/file.yaml\n+++ b/dir/sub dir/file.yaml\n@@ ", diff, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the diff is deterministic.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_SameInputTwice_GivesSameDiff()
    {
        // Arrange: two texts with several changes
        var original = Numbered(30);
        var modified = WithChanged(WithChanged(original, 4), 25);

        // Act: create the diff twice
        var first = UnifiedDiff.Create(Path, original, modified);
        var second = UnifiedDiff.Create(Path, original, modified);

        // Assert: both are equal
        Assert.Equal(first, second);
    }

    /// <summary>
    ///     Validates that texts with many changed lines are compared exactly up to the limit of four million cells and shown as common lines.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_MiddleAtTheLimit_FindsCommonLine()
    {
        // Arrange: 2000 lines on each side, of which only the one in the middle is common (2000 x 2000 cells)
        var original = BigMiddle(2000, "o");
        var modified = BigMiddle(2000, "n");

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: the common line is shown as context
        Assert.Multiple(
            () => Assert.Contains("\n common\n", diff, StringComparison.Ordinal),
            () => Assert.Contains("\n-o0\n", diff, StringComparison.Ordinal),
            () => Assert.Contains("\n+n1998\n", diff, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that a middle of more than four million cells falls back to one block of removals and one of additions.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_MiddleAboveTheLimit_ShowsOneRemovalBlockAndOneAdditionBlock()
    {
        // Arrange: 2001 lines on each side, of which only the one in the middle is common (2001 x 2001 cells)
        var original = BigMiddle(2001, "o");
        var modified = BigMiddle(2001, "n");

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: one hunk that removes every old line, including the common one, and then adds every new line
        var lines = diff.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var body = lines.Skip(3).ToList();
        Assert.Multiple(
            () => Assert.Equal(1, HunkCount(diff)),
            () => Assert.Equal("@@ -1,2001 +1,2001 @@", lines[2]),
            () => Assert.Equal(2001, body.Count(line => line[0] == '-')),
            () => Assert.Equal(2001, body.Count(line => line[0] == '+')),
            () => Assert.DoesNotContain(" common\n", diff, StringComparison.Ordinal),
            () => Assert.Equal(Enumerable.Repeat('-', 2001).Concat(Enumerable.Repeat('+', 2001)), body.Select(line => line[0])));
    }

    /// <summary>
    ///     Validates that the common lines at both ends are not part of the fallback block.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_FallbackWithCommonEnds_KeepsContextAroundTheBlocks()
    {
        // Arrange: a large middle surrounded by two common lines on each side
        var original = "s1\ns2\n" + BigMiddle(2001, "o") + "e1\ne2\n";
        var modified = "s1\ns2\n" + BigMiddle(2001, "n") + "e1\ne2\n";

        // Act: create the diff
        var diff = UnifiedDiff.Create(Path, original, modified);

        // Assert: the common ends appear as context, once each
        Assert.Multiple(
            () => Assert.Contains("\n s1\n s2\n-o0\n", diff, StringComparison.Ordinal),
            () => Assert.EndsWith("+n1999\n e1\n e2\n", diff, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void UnifiedDiff_Create_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: no preparation is needed

        // Act and assert: each null argument is rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => UnifiedDiff.Create(null!, "a", "b")),
            () => Assert.Throws<ArgumentNullException>(() => UnifiedDiff.Create(Path, null!, "b")),
            () => Assert.Throws<ArgumentNullException>(() => UnifiedDiff.Create(Path, "a", null!)));
    }

    /// <summary>
    ///     Validates that the diff of a fixed file is the diff of its two texts under its display path.
    /// </summary>
    [Fact]
    public void UnifiedDiff_ThroughFixedFile_ShowsDisplayPathAndChange()
    {
        // Arrange: a fixed file that changed one line
        var file = new FixedFile("src/a.yaml", "a: 1\n", "a: 2\n", 1, false, [], [], []);

        // Act: create the diff
        var diff = file.ToUnifiedDiff();

        // Assert: the diff is the same as for the texts
        Assert.Multiple(
            () => Assert.Equal("--- a/src/a.yaml\n+++ b/src/a.yaml\n@@ -1,1 +1,1 @@\n-a: 1\n+a: 2\n", diff),
            () => Assert.Equal(UnifiedDiff.Create("src/a.yaml", "a: 1\n", "a: 2\n"), diff));
    }

    /// <summary>
    ///     Validates that the diff of an unchanged fixed file is empty.
    /// </summary>
    [Fact]
    public void UnifiedDiff_ThroughFixedFile_Unchanged_IsEmpty()
    {
        // Arrange: a fixed file whose text did not change
        var file = new FixedFile("a.yaml", "a: 1\n", "a: 1\n", 0, false, [], [], []);

        // Act: create the diff
        var diff = file.ToUnifiedDiff();

        // Assert: nothing is shown
        Assert.Equal(string.Empty, diff);
    }

    /// <summary>
    ///     Validates that fixing a text gives a diff that shows the fix.
    /// </summary>
    [Fact]
    public void UnifiedDiff_ThroughFixText_ShowsTheFix()
    {
        // Arrange: a text with trailing spaces
        var text = Yaml.Lines("a: 1" + Yaml.Spaces(2), "b: 2");

        // Act: fix it and create the diff
        var diff = FixSupport.FixOnly(text, "trailing-spaces").ToUnifiedDiff();

        // Assert: the line with the spaces is replaced by the one without
        Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,2 +1,2 @@\n-a: 1  \n+a: 1\n b: 2\n", diff);
    }

    /// <summary>
    ///     Builds a text of numbered lines with one common line in the middle.
    /// </summary>
    /// <param name="count">The number of lines, the common one included.</param>
    /// <param name="prefix">The prefix of the numbered lines.</param>
    /// <returns>The text; the first line is the prefix and 0.</returns>
    private static string BigMiddle(int count, string prefix)
    {
        var lines = Enumerable.Range(0, count).Select(i => LineOf(i, count / 2, prefix));
        return string.Concat(lines.Select(line => line + "\n"));
    }

    /// <summary>
    ///     Gets one line of <see cref="BigMiddle"/>.
    /// </summary>
    /// <param name="index">The 0-based index of the line.</param>
    /// <param name="middle">The index of the common line.</param>
    /// <param name="prefix">The prefix of the numbered lines.</param>
    /// <returns>The common line, or the prefix and the number of the line among the others.</returns>
    private static string LineOf(int index, int middle, string prefix)
    {
        if (index == middle)
        {
            return "common";
        }

        var number = index < middle ? index : index - 1;
        return prefix + number.ToString(CultureInfo.InvariantCulture);
    }
}
