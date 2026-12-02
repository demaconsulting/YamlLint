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

using DemaConsulting.YamlLint.Verify.Checks;

namespace DemaConsulting.YamlLint.Verify.Tests.Checks;

/// <summary>
///     Unit tests for <see cref="CommentWords"/>.
/// </summary>
public class CommentWordsTests
{
    /// <summary>
    ///     Validates that the words of full-line and trailing comments are collected and sorted.
    /// </summary>
    [Fact]
    public void CommentWords_Of_FullLineAndTrailingComments_ReturnsSortedWords()
    {
        // Arrange: a text with a full-line comment and a trailing comment
        const string text = "# zebra apple\na: 1 # mango\n";

        // Act: read the words
        var words = CommentWords.Of(text);

        // Assert: all words, sorted
        Assert.Equal(["apple", "mango", "zebra"], words);
    }

    /// <summary>
    ///     Validates that re-wrapping a comment over several lines keeps the words.
    /// </summary>
    [Fact]
    public void CommentWords_Of_RewrappedComment_HasTheSameWords()
    {
        // Arrange: a comment on one line and the same comment wrapped
        var oneLine = CommentWords.Of("# alpha beta gamma delta\na: 1\n");
        var wrapped = CommentWords.Of("# alpha beta\n# gamma delta\na: 1\n");

        // Act: compare
        var difference = CommentWords.Difference(oneLine!, wrapped!);

        // Assert: no difference
        Assert.Null(difference);
    }

    /// <summary>
    ///     Validates that a missing space after the number sign does not change the words.
    /// </summary>
    [Fact]
    public void CommentWords_Of_SpaceAfterNumberSign_DoesNotChangeTheWords()
    {
        // Arrange: a comment without and with the space
        var without = CommentWords.Of("#note\na: 1\n");
        var with = CommentWords.Of("# note\na: 1\n");

        // Act and assert: the same
        Assert.Equal(with, without);
    }

    /// <summary>
    ///     Validates that a number sign inside a quoted scalar is not a comment.
    /// </summary>
    [Fact]
    public void CommentWords_Of_NumberSignInQuotedScalar_IsNotAComment()
    {
        // Arrange: a quoted value that contains a number sign
        var words = CommentWords.Of("a: \"x # y\"\nb: 'z # w'\n");

        // Act and assert: no comment
        Assert.Empty(words!);
    }

    /// <summary>
    ///     Validates that a bare number sign (a paragraph separator) has no words.
    /// </summary>
    [Fact]
    public void CommentWords_Of_BareNumberSign_HasNoWords()
    {
        // Arrange: comments that are only number signs
        var words = CommentWords.Of("#\n##\n# text\na: 1\n");

        // Act and assert: only the text
        Assert.Equal(["text"], words);
    }

    /// <summary>
    ///     Validates that a text the scanner cannot read has no words.
    /// </summary>
    [Fact]
    public void CommentWords_Of_ScannerError_ReturnsNull()
    {
        // Arrange and act: a tab where a token must start
        var words = CommentWords.Of("a:\t- b\n\t- c\n# note\n");

        // Assert: unreadable
        Assert.Null(words);
    }

    /// <summary>
    ///     Validates that the difference names lost and added words.
    /// </summary>
    [Fact]
    public void CommentWords_Difference_LostAndAddedWords_AreNamed()
    {
        // Arrange: a word was lost, another added and a third duplicated
        string[] before = ["a", "b", "c"];
        string[] after = ["a", "c", "c", "d"];

        // Act: describe
        var difference = CommentWords.Difference(before, after);

        // Assert: the lost word, the added word and the duplicate
        Assert.NotNull(difference);
        Assert.Contains("lost [b]", difference, StringComparison.Ordinal);
        Assert.Contains("c", difference, StringComparison.Ordinal);
        Assert.Contains("d", difference, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that equal lists have no difference.
    /// </summary>
    [Fact]
    public void CommentWords_Difference_EqualLists_IsNull()
    {
        // Arrange and act: two equal lists
        var difference = CommentWords.Difference(["a", "b"], ["a", "b"]);

        // Assert: none
        Assert.Null(difference);
    }

    /// <summary>
    ///     Validates that a repeated word that lost one occurrence is reported with its count.
    /// </summary>
    [Fact]
    public void CommentWords_Difference_RepeatedWordLost_ReportsCount()
    {
        // Arrange and act: the word 'x' was there three times and is there once
        var difference = CommentWords.Difference(["x", "x", "x"], ["x"]);

        // Assert: the count of the lost occurrences
        Assert.Contains("x x2", difference, StringComparison.Ordinal);
    }
}
