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
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Unit tests of the stability of the fixing loop: a fixed text is a fixed point, and the loop does not need
///     more passes than the work asks for, whatever the length of a run of related problems is.
/// </summary>
/// <remarks>
///     The cases are the ones that the corpus run of the verifier found: runs of comments whose indentation depends on
///     each other, a trailing comma that two rules treated differently, and paragraphs that are wrapped line by line.
/// </remarks>
public class FixStabilityTests
{
    /// <summary>
    ///     Fixes a text with the default settings and a limit of eighty characters, and checks that the result is stable.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The first and the second fix of the text.</returns>
    private static (FixedFile First, FixedFile Second) FixTwice(string text)
    {
        var settings = YamlLintSettings.Default;
        var first = YamlFixer.FixText(text, "a.yaml", settings);
        var second = YamlFixer.FixText(first.FixedText, "a.yaml", settings);
        return (first, second);
    }

    /// <summary>
    ///     Validates that a long run of comments with the wrong indentation is fixed in one pass, not one comment per pass.
    /// </summary>
    [Theory]
    [InlineData(3)]
    [InlineData(25)]
    [InlineData(120)]
    public void FixStability_CommentsOfWrongIndentation_AreFixedInOnePass(int count)
    {
        // Arrange: a mapping with a run of comments that are indented too far, in front of the next key
        var comments = string.Concat(Enumerable.Range(1, count).Select(i => $"    # comment {i}\n"));
        var text = "---\na:\n  b: 1\n" + comments + "c: 2\n";

        // Act: fix twice
        var (first, second) = FixTwice(text);

        // Assert: one pass was enough, the pass limit was not the reason to stop, and the second fix has nothing to do
        Assert.Equal(1, first.PassCount);
        Assert.False(first.ReachedPassLimit);
        Assert.Equal(first.FixedText, second.FixedText);
        Assert.Equal(0, second.PassCount);
        Assert.Empty(first.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a run of comments that is nested under a deeper key is moved as a whole.
    /// </summary>
    [Fact]
    public void FixStability_CommentsBeforeDeeperContent_MoveTogether()
    {
        // Arrange: three comments that are indented less than the key that follows them
        var text = "---\na:\n# one\n# two\n# three\n  b: 1\n";

        // Act: fix twice
        var (first, second) = FixTwice(text);

        // Assert: the comments are at the indentation of the key, and the result is stable
        Assert.Equal("---\na:\n  # one\n  # two\n  # three\n  b: 1\n", first.FixedText);
        Assert.Equal(first.FixedText, second.FixedText);
    }

    /// <summary>
    ///     Validates that a trailing comma in a flow collection ends in one state that no rule objects to, and that a
    ///     second fix does not move it back.
    /// </summary>
    [Theory]
    [InlineData("---\nsequence: [one, two, ]\n", "---\nsequence: [one, two]\n")]
    [InlineData("---\nsequence: [one, two,]\n", "---\nsequence: [one, two]\n")]
    [InlineData("---\n- {one: two, three: four, }\n", "---\n- {one: two, three: four}\n")]
    [InlineData("---\n- {one: two, three: four,}\n", "---\n- {one: two, three: four}\n")]
    [InlineData("---\n- [one, [two, three, ], ]\n", "---\n- [one, [two, three]]\n")]
    public void FixStability_TrailingCommaInFlowCollection_ConvergesAndStays(string text, string expected)
    {
        // Arrange: a flow collection with a trailing comma, with and without a space before the closing token

        // Act: fix twice
        var (first, second) = FixTwice(text);

        // Assert: the comma is gone, nothing remains, and the second fix is a no-op
        Assert.Equal(expected, first.FixedText);
        Assert.Empty(first.RemainingProblems);
        Assert.Equal(first.FixedText, second.FixedText);
        Assert.False(first.ReachedPassLimit);
    }

    /// <summary>
    ///     Validates that a long paragraph of comments is wrapped in one pass and stays as it is when fixed again.
    /// </summary>
    [Fact]
    public void FixStability_LongCommentParagraph_IsWrappedOnce()
    {
        // Arrange: a paragraph of comments with several lines that are too long
        var words = string.Join(' ', Enumerable.Range(1, 40).Select(i => $"word{i}"));
        var text = "---\n" + string.Concat(Enumerable.Repeat($"# {words}\n", 6)) + "a: 1\n";

        // Act: fix twice
        var (first, second) = FixTwice(text);

        // Assert: every line fits, the loop ended on its own, and a second fix changes nothing
        Assert.All(first.FixedText.Split('\n'), line => Assert.True(line.Length <= 80, line));
        Assert.False(first.ReachedPassLimit);
        Assert.Equal(first.FixedText, second.FixedText);
        Assert.Empty(first.RemainingProblems);
    }

    /// <summary>
    ///     Validates that comments with URLs, list items, and commented-out YAML are wrapped within the limit and that
    ///     the result is stable.
    /// </summary>
    [Fact]
    public void FixStability_CommentsWithUrlsListsAndCode_AreWrappedAndStable()
    {
        // Arrange: comments of the kinds that the verifier found too long in real files
        var text = Yaml.Lines(
            "---",
            "# see https://example.com/a/very/long/path/that/goes/on/and/on/and/on/and/on/and/on/forever for details",
            "# - first item that is long enough to need a second line because it has so many words in it",
            "# 1. numbered item that is long enough to need a second line because it has so many words",
            "#   key: \"a quoted value that is long enough to need a second line because it has many words\"",
            "#       https://example.com/a/very/long/path/that/goes/on/and/on/and/on/and/on/and/on/forever/and/ever",
            "a: 1");

        // Act: fix twice
        var (first, second) = FixTwice(text);

        // Assert: every line fits or is one word, nothing remains, and the second fix changes nothing
        Assert.All(first.FixedText.Split('\n'), line => Assert.True(line.Length <= 80 || !line.TrimStart('#', ' ').Contains(' ', StringComparison.Ordinal), line));
        Assert.Empty(first.RemainingProblems);
        Assert.Equal(first.FixedText, second.FixedText);
        Assert.Equal(0, second.PassCount);
    }

    /// <summary>
    ///     Validates that a long value with a comment behind it keeps the comment on its line, so the line stays as
    ///     it is and is reported with the reason, and that the result is stable.
    /// </summary>
    [Fact]
    public void FixStability_LongValueWithCommentBehindIt_KeepsTheCommentAndIsStable()
    {
        // Arrange: a value that does not fit on one line, with a comment behind it
        var value = "projects/123456789/locations/global/workloadIdentityPools/my-pool/providers/my-provider";
        var text = Yaml.Lines("---", "env:", $"  PROVIDER: '{value}' # update to your provider");

        // Act: fix twice
        var (first, second) = FixTwice(text);

        // Assert: only the space before the comment changed, the line is reported with the comment reason, and the
        // second fix changes nothing
        var refused = Assert.Single(first.RefusedFixes);
        Assert.Equal(Yaml.Lines("---", "env:", $"  PROVIDER: '{value}'  # update to your provider"), first.FixedText);
        Assert.Equal(("line-length", 3), (refused.RuleId, refused.Line));
        Assert.Equal(LineWrapPlanner.ReasonComment, refused.Reason);
        Assert.Equal(first.FixedText, second.FixedText);
    }

    /// <summary>
    ///     Validates that a document of block scalars with trailing spaces and blank lines in their values is
    ///     fixed to a text that is stable, that the trailing spaces of text lines of a block scalar are left as
    ///     they are and stay reported with a reason, and that the block scalars that need no other fix stay block scalars.
    /// </summary>
    [Fact]
    public void FixStability_BlockScalarsWithSpacesAndBlankLines_AreLeftAndStay()
    {
        // Arrange: scripts with trailing spaces and a blank line
        var text = Yaml.Lines(
            "---",
            "script: |",
            "  #!/bin/bash -xe   ",
            "  yum update ",
            string.Empty,
            "  echo done",
            "folded: >",
            "  one ",
            "  two",
            "last: 1");

        // Act: fix twice
        var (first, second) = FixTwice(text);

        // Assert: the block scalars are as they were, the trailing spaces are reported and refused with the reason,
        // and the second fix changes nothing
        Assert.Equal(text, first.FixedText);
        Assert.Equal([3, 4, 8], first.RemainingProblems.Where(p => p.RuleId == "trailing-spaces").Select(p => p.Line));
        Assert.Equal([3, 4, 8], first.RefusedFixes.Where(r => r.RuleId == "trailing-spaces").Select(r => r.Line));
        Assert.All(first.RefusedFixes, r => Assert.Equal(ScalarTextFixer.ReasonBlockSpaces, r.Reason));
        Assert.Equal(first.FixedText, second.FixedText);
        Assert.False(first.ReachedPassLimit);
    }
}
