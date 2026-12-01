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

using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="GreedyBreaker"/> and <see cref="BreakPoint"/>.
/// </summary>
/// <remarks>
///     The candidates of the tests are the single spaces of the text, given as pairs of the start and the end of the
///     characters that a break replaces.
/// </remarks>
public class GreedyBreakerTests
{
    /// <summary>
    ///     Gets the candidates for a text: every single space is a place where a break may replace it.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The candidates in order.</returns>
    private static List<BreakPoint> Spaces(string text) =>
        [.. Enumerable.Range(0, text.Length).Where(i => text[i] == ' ').Select(i => new BreakPoint(i, i + 1))];

    /// <summary>
    ///     Cuts a text at breaks and returns the pieces.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="breaks">The breaks.</param>
    /// <returns>The pieces between the breaks.</returns>
    private static List<string> Pieces(string text, IReadOnlyList<BreakPoint> breaks)
    {
        var pieces = new List<string>();
        var from = 0;
        foreach (var point in breaks)
        {
            pieces.Add(text[from..point.Start]);
            from = point.End;
        }

        pieces.Add(text[from..]);
        return pieces;
    }

    /// <summary>
    ///     Validates that a line that fits is not broken.
    /// </summary>
    [Theory]
    [InlineData("aaaa bbbb", 9)]
    [InlineData("aaaa bbbb", 10)]
    [InlineData("a", 1)]
    [InlineData("", 1)]
    public void GreedyBreaker_Break_EverythingFits_ReturnsNoBreaks(string line, int max)
    {
        // Arrange: a line whose width is not above the limit, with all its spaces as candidates
        var candidates = Spaces(line);

        // Act: break it
        var breaks = GreedyBreaker.Break(line, candidates, max, 2);

        // Assert: no break
        Assert.Empty(breaks);
    }

    /// <summary>
    ///     Validates that a line one character over the limit is broken once, at the last candidate that keeps the
    ///     first piece within the limit.
    /// </summary>
    [Fact]
    public void GreedyBreaker_Break_OneCharacterOver_BreaksAtTheLastCandidateThatFits()
    {
        // Arrange: eleven characters and a limit of eight
        const string line = "aaa bbb ccc";

        // Act: break it
        var breaks = GreedyBreaker.Break(line, Spaces(line), 8, 0);

        // Assert: the second space is the last place where the first piece is at most eight wide
        Assert.Equal([new BreakPoint(7, 8)], breaks);
        Assert.Equal(["aaa bbb", "ccc"], Pieces(line, breaks));
    }

    /// <summary>
    ///     Validates that the first piece may be exactly as wide as the limit.
    /// </summary>
    [Fact]
    public void GreedyBreaker_Break_PieceExactlyAsWideAsLimit_IsAllowed()
    {
        // Arrange: two words of four characters and a limit of four
        const string line = "aaaa bbbb";

        // Act: break it
        var breaks = GreedyBreaker.Break(line, Spaces(line), 4, 0);

        // Assert: broken at the space, because four fits
        Assert.Equal([new BreakPoint(4, 5)], breaks);
    }

    /// <summary>
    ///     Validates that the indentation of the continuation lines is counted in their width, and not that of the
    ///     first line.
    /// </summary>
    [Fact]
    public void GreedyBreaker_Break_ManyBreaks_CountsTheIndentOfTheContinuationLines()
    {
        // Arrange: four words of four characters, a limit of ten and an indent of two
        const string line = "aaaa bbbb cccc dddd eeee";

        // Act: break it with the indent and without
        var withIndent = GreedyBreaker.Break(line, Spaces(line), 10, 2);
        var withoutIndent = GreedyBreaker.Break(line, Spaces(line), 10, 0);

        // Assert: with the indent one word per continuation line; without it, two words fit
        Assert.Equal(["aaaa bbbb", "cccc", "dddd", "eeee"], Pieces(line, withIndent));
        Assert.Equal(["aaaa bbbb", "cccc dddd", "eeee"], Pieces(line, withoutIndent));
    }

    /// <summary>
    ///     Validates that the indent is not counted for the first piece.
    /// </summary>
    [Fact]
    public void GreedyBreaker_Break_Indent_IsNotCountedForTheFirstPiece()
    {
        // Arrange: a first piece of nine characters and a big indent
        const string line = "aaaa bbbb cc";

        // Act: break with a limit of nine and an indent of five
        var breaks = GreedyBreaker.Break(line, Spaces(line), 9, 5);

        // Assert: the first piece uses the whole width
        Assert.Equal(["aaaa bbbb", "cc"], Pieces(line, breaks));
    }

    /// <summary>
    ///     Validates that a break replaces all the characters of a candidate, and that the next piece starts at its
    ///     end.
    /// </summary>
    [Fact]
    public void GreedyBreaker_Break_CandidateOfSeveralCharacters_NextPieceStartsAtItsEnd()
    {
        // Arrange: words separated by a comma and a space, with the pair as the candidate
        const string line = "aaa, bbb, ccc";
        List<BreakPoint> candidates = [new(3, 5), new(8, 10)];

        // Act: break it with a limit of eight
        var breaks = GreedyBreaker.Break(line, candidates, 8, 0);

        // Assert: broken after the second entry, which is where "aaa, bbb" still fits
        Assert.Equal([new BreakPoint(8, 10)], breaks);
    }

    /// <summary>
    ///     Validates that a line that is too long but has no candidate is not broken.
    /// </summary>
    [Theory]
    [InlineData("abcdefghijklmnop")]
    [InlineData("aaa bbb ccc")]
    public void GreedyBreaker_Break_NoCandidates_ReturnsNoBreaks(string line)
    {
        // Arrange: an empty list of candidates and a limit of five

        // Act: break it
        var breaks = GreedyBreaker.Break(line, [], 5, 2);

        // Assert: no break is possible
        Assert.Empty(breaks);
    }

    /// <summary>
    ///     Validates that a single word that is too long is put on a line of its own.
    /// </summary>
    [Fact]
    public void GreedyBreaker_Break_SingleLongWord_IsIsolatedOnALine()
    {
        // Arrange: a word of sixteen characters in the middle, and a limit of eight
        const string line = "aa bbbbbbbbbbbbbbbb cc";

        // Act: break it
        var breaks = GreedyBreaker.Break(line, Spaces(line), 8, 0);

        // Assert: the word is on a line of its own, and the rest is cut around it
        Assert.Equal(["aa", "bbbbbbbbbbbbbbbb", "cc"], Pieces(line, breaks));
    }

    /// <summary>
    ///     Validates that a long single word as the first piece is cut off from the rest when the rest fits.
    /// </summary>
    [Fact]
    public void GreedyBreaker_Break_LongFirstWord_IsCutOffFromTheRest()
    {
        // Arrange: a first word that is longer than the limit, followed by a short word
        const string line = "aaaaaaaaaa bb";

        // Act: break it with a limit of five
        var breaks = GreedyBreaker.Break(line, Spaces(line), 5, 0);

        // Assert: the long word stays alone on its line
        Assert.Equal(["aaaaaaaaaa", "bb"], Pieces(line, breaks));
    }

    /// <summary>
    ///     Validates that a first piece of several words is not broken when no candidate lies inside it.
    /// </summary>
    [Fact]
    public void GreedyBreaker_Break_MultiWordFirstPieceWithoutCandidate_IsNotBroken()
    {
        // Arrange: only the second space is a candidate, so the first two words stay together
        const string line = "aaa bbb ccc";
        List<BreakPoint> candidates = [new(7, 8)];

        // Act: break it with a limit of five
        var breaks = GreedyBreaker.Break(line, candidates, 5, 0);

        // Assert: nothing is done, because breaking at the candidate would not help
        Assert.Empty(breaks);
    }

    /// <summary>
    ///     Validates that leading spaces of a piece do not make a single word look like several words.
    /// </summary>
    [Fact]
    public void GreedyBreaker_Break_SingleWordWithLeadingSpaces_IsStillASingleWord()
    {
        // Arrange: a piece that has two leading spaces and one long word
        const string line = "  bbbbbbbbbbbbbbbb cc";
        List<BreakPoint> candidates = [new(18, 19)];

        // Act: break it with a limit of eight
        var breaks = GreedyBreaker.Break(line, candidates, 8, 0);

        // Assert: broken after the word
        Assert.Equal([new BreakPoint(18, 19)], breaks);
    }

    /// <summary>
    ///     Validates that the width of a piece is counted in code points, so that a pair of surrogates counts once.
    /// </summary>
    [Theory]
    [InlineData(7, 0)]
    [InlineData(6, 1)]
    public void GreedyBreaker_Break_SurrogatePairs_AreCountedOnce(int max, int expectedBreaks)
    {
        // Arrange: two words of three characters outside the basic plane; seven code points, thirteen UTF-16 units
        const string line = "\U0001F600\U0001F600\U0001F600 \U0001F600\U0001F600\U0001F600";

        // Act: break it
        var breaks = GreedyBreaker.Break(line, Spaces(line), max, 0);

        // Assert: the line fits in seven code points; at six it breaks at the space
        Assert.Equal(expectedBreaks, breaks.Count);
    }

    /// <summary>
    ///     Validates that the pieces of a long text are all within the limit when the words allow it.
    /// </summary>
    [Fact]
    public void GreedyBreaker_Break_Sentence_AllPiecesFitTheLimit()
    {
        // Arrange: a sentence of short words and a limit of twenty with an indent of four
        const string line = "the quick brown fox jumps over the lazy dog and runs away from the farmer";

        // Act: break it
        var breaks = GreedyBreaker.Break(line, Spaces(line), 20, 4);

        // Assert: the first piece fits twenty, the others four plus their width fit twenty
        var pieces = Pieces(line, breaks);
        Assert.True(pieces.Count > 1);
        Assert.True(pieces[0].Length <= 20);
        Assert.All(pieces.Skip(1), piece => Assert.True(piece.Length + 4 <= 20));
        Assert.Equal(line, string.Join(' ', pieces));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void GreedyBreaker_Break_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: no line and no candidates

        // Act and assert: each is named
        Assert.Equal("line", Assert.Throws<ArgumentNullException>(() => GreedyBreaker.Break(null!, [], 5, 0)).ParamName);
        Assert.Equal("candidates", Assert.Throws<ArgumentNullException>(() => GreedyBreaker.Break("a", null!, 5, 0)).ParamName);
    }

    /// <summary>
    ///     Validates that the number of code points of a range is counted, and that a pair of surrogates counts once.
    /// </summary>
    [Theory]
    [InlineData("abc", 0, 3, 3)]
    [InlineData("abc", 1, 2, 1)]
    [InlineData("abc", 2, 2, 0)]
    [InlineData("", 0, 0, 0)]
    [InlineData("a\U0001F600b", 0, 4, 3)]
    [InlineData("\U0001F600\U0001F600", 0, 4, 2)]
    [InlineData("a\U0001F600b", 1, 3, 1)]
    public void GreedyBreaker_CodePoints_Range_CountsCodePoints(string text, int start, int end, int expected)
    {
        // Arrange: a text and a range of UTF-16 offsets

        // Act: count
        var count = GreedyBreaker.CodePoints(text, start, end);

        // Assert: the expected number of code points
        Assert.Equal(expected, count);
    }

    /// <summary>
    ///     Builds a text from UTF-16 code units, so that lone surrogates survive the data of a theory.
    /// </summary>
    /// <param name="units">The code units.</param>
    /// <returns>The text.</returns>
    private static string Units(params int[] units) => string.Concat(units.Select(unit => (char)unit));

    /// <summary>
    ///     Validates that surrogates that are not a pair each count as one.
    /// </summary>
    [Fact]
    public void GreedyBreaker_CodePoints_LoneSurrogates_CountOneEach()
    {
        // Arrange: texts of a lone high surrogate, a lone low surrogate, a low before a high, and two highs
        var cases = new[]
        {
            (Text: Units(0xD83D), Expected: 1),
            (Text: Units(0xDE00), Expected: 1),
            (Text: Units(0xDE00, 0xD83D), Expected: 2),
            (Text: Units(0xD83D, 0xD83D), Expected: 2)
        };

        // Act and assert: each surrogate is one
        Assert.Multiple([.. cases.Select(c => (Action)(() => Assert.Equal(c.Expected, GreedyBreaker.CodePoints(c.Text, 0, c.Text.Length))))]);
    }

    /// <summary>
    ///     Validates that a range that starts in the middle of a pair counts the low surrogate as a character.
    /// </summary>
    [Fact]
    public void GreedyBreaker_CodePoints_RangeStartsInsideAPair_CountsTheLowSurrogate()
    {
        // Arrange: a pair and a range that starts at its second unit
        const string text = "\U0001F600";

        // Act: count from the second unit
        var count = GreedyBreaker.CodePoints(text, 1, 2);

        // Assert: the low surrogate stands alone in the range
        Assert.Equal(1, count);
    }

    /// <summary>
    ///     Validates that the UTF-16 index after a number of code points is found.
    /// </summary>
    [Theory]
    [InlineData("abc", 0, 0)]
    [InlineData("abc", 2, 2)]
    [InlineData("abc", 3, 3)]
    [InlineData("abc", 9, 3)]
    [InlineData("", 4, 0)]
    [InlineData("\U0001F600b", 1, 2)]
    [InlineData("\U0001F600b", 2, 3)]
    [InlineData("a\U0001F600\U0001F600b", 3, 5)]
    public void GreedyBreaker_IndexOfCodePoint_CodePointCount_ReturnsTheUtf16Index(string text, int codePoints, int expected)
    {
        // Arrange: a text and a number of code points

        // Act: find the index
        var index = GreedyBreaker.IndexOfCodePoint(text, codePoints);

        // Assert: the index after that many code points, clamped to the length
        Assert.Equal(expected, index);
    }

    /// <summary>
    ///     Validates that a lone surrogate is one code point, also at the end of the text.
    /// </summary>
    [Fact]
    public void GreedyBreaker_IndexOfCodePoint_LoneSurrogate_IsOneCodePoint()
    {
        // Arrange: a lone high surrogate, alone and after a letter
        var alone = Units(0xD83D);
        var afterLetter = "a" + Units(0xD83D);

        // Act and assert: each is skipped as one code point
        Assert.Equal(1, GreedyBreaker.IndexOfCodePoint(alone, 1));
        Assert.Equal(2, GreedyBreaker.IndexOfCodePoint(afterLetter, 2));
    }

    /// <summary>
    ///     Validates that a break point exposes its two offsets and compares by value.
    /// </summary>
    [Fact]
    public void BreakPoint_Constructor_Offsets_AreKeptAndCompareByValue()
    {
        // Arrange and act: create two equal break points
        var first = new BreakPoint(3, 5);
        var second = new BreakPoint(3, 5);

        // Assert: the values are kept and equal
        Assert.Equal(3, first.Start);
        Assert.Equal(5, first.End);
        Assert.Equal(first, second);
        Assert.NotEqual(first, new BreakPoint(3, 6));
    }
}
