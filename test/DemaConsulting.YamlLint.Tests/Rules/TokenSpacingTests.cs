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
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="TokenSpacing"/>.
/// </summary>
/// <remarks>
///     The tests read the tokens of small documents through <see cref="SourceDocument"/> and pick two neighbors by
///     kind, so the spaces between them are exactly those of the text.
/// </remarks>
public class TokenSpacingTests
{
    /// <summary>
    ///     The message that stands for too few characters.
    /// </summary>
    private const string TooFew = "too few";

    /// <summary>
    ///     The message that stands for too many characters.
    /// </summary>
    private const string TooMany = "too many";

    /// <summary>
    ///     Gets the first token of a kind and its successor in a document.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="kind">The kind of the first token.</param>
    /// <returns>The token and the token after it.</returns>
    private static (SourceToken First, SourceToken Second) Pair(string text, TokenKind kind)
    {
        var tokens = SourceDocument.Create(text).Tokens.Tokens;
        var index = tokens.ToList().FindIndex(t => t.Kind == kind);
        return (tokens[index], tokens[index + 1]);
    }

    /// <summary>
    ///     Validates that more characters than the maximum are reported at the last character before the second
    ///     token, with the message for too many.
    /// </summary>
    [Theory]
    [InlineData("[a,  b]\n", 1, 5)]
    [InlineData("[a,   b]\n", 1, 6)]
    [InlineData("\n[a,    b]\n", 2, 7)]
    [InlineData("[\U0001F600,  b]\n", 1, 5)]
    public void TokenSpacing_Between_MoreThanMaximum_ReportsAtLastSpace(string text, int line, int column)
    {
        // Arrange: a comma and the entry after it, with more spaces than the maximum of one
        var (first, second) = Pair(text, TokenKind.FlowEntry);

        // Act: check the gap with a maximum of one
        var finding = TokenSpacing.Between(first, second, TokenSpacing.Off, 1, TooFew, TooMany);

        // Assert: reported with the message for too many, one column before the second token
        Assert.Equal(new RuleFinding(line, column, TooMany), finding);
    }

    /// <summary>
    ///     Validates that fewer characters than the minimum are reported at the second token, with the message
    ///     for too few.
    /// </summary>
    [Theory]
    [InlineData("[a,b]\n", 1, 4)]
    [InlineData("[a, b]\n", 1, 5)]
    [InlineData("[\U0001F600,b]\n", 1, 4)]
    public void TokenSpacing_Between_FewerThanMinimum_ReportsAtSecondToken(string text, int line, int column)
    {
        // Arrange: a comma and the entry after it, with fewer spaces than the minimum of two
        var (first, second) = Pair(text, TokenKind.FlowEntry);

        // Act: check the gap with a minimum of two
        var finding = TokenSpacing.Between(first, second, 2, TokenSpacing.Off, TooFew, TooMany);

        // Assert: reported with the message for too few, at the second token
        Assert.Equal(new RuleFinding(line, column, TooFew), finding);
    }

    /// <summary>
    ///     Validates that a gap equal to a limit is accepted, for both limits.
    /// </summary>
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 1, 1)]
    [InlineData(2, 2, 2)]
    [InlineData(1, 0, 3)]
    [InlineData(3, 0, 3)]
    public void TokenSpacing_Between_GapWithinLimits_ReportsNothing(int spaces, int minimum, int maximum)
    {
        // Arrange: a comma followed by the given number of spaces and an entry
        var (first, second) = Pair("[a," + Yaml.Spaces(spaces) + "b]\n", TokenKind.FlowEntry);

        // Act: check the gap
        var finding = TokenSpacing.Between(first, second, minimum, maximum, TooFew, TooMany);

        // Assert: nothing is reported
        Assert.Null(finding);
    }

    /// <summary>
    ///     Validates that a limit of -1 switches that direction off.
    /// </summary>
    [Fact]
    public void TokenSpacing_Between_LimitsOff_ReportsNothing()
    {
        // Arrange: a comma with no space after it and a comma with many spaces after it
        var (none, noneNext) = Pair("[a,b]\n", TokenKind.FlowEntry);
        var (many, manyNext) = Pair("[a,         b]\n", TokenKind.FlowEntry);

        // Act: check each gap with both limits off
        var tooFew = TokenSpacing.Between(none, noneNext, TokenSpacing.Off, TokenSpacing.Off, TooFew, TooMany);
        var tooMany = TokenSpacing.Between(many, manyNext, TokenSpacing.Off, TokenSpacing.Off, TooFew, TooMany);

        // Assert: nothing is reported for either
        Assert.Multiple(() => Assert.Null(tooFew), () => Assert.Null(tooMany));
    }

    /// <summary>
    ///     Validates that two tokens that are not on the same line are never reported.
    /// </summary>
    [Theory]
    [InlineData("[a,\nb]\n")]
    [InlineData("[a,   \n   b]\n")]
    [InlineData("[a, # comment\n b]\n")]
    public void TokenSpacing_Between_TokensOnDifferentLines_ReportsNothing(string text)
    {
        // Arrange: a comma and the entry after it on another line
        var (first, second) = Pair(text, TokenKind.FlowEntry);

        // Act: check the gap with limits that every gap violates
        var finding = TokenSpacing.Between(first, second, 99, 0, TooFew, TooMany);

        // Assert: nothing is reported
        Assert.Null(finding);
    }

    /// <summary>
    ///     Validates that, when the gap violates both limits, the maximum is reported.
    /// </summary>
    [Fact]
    public void TokenSpacing_Between_BothLimitsViolated_ReportsTooMany()
    {
        // Arrange: two spaces after a comma, with a minimum of five and a maximum of one
        var (first, second) = Pair("[a,  b]\n", TokenKind.FlowEntry);

        // Act: check the gap
        var finding = TokenSpacing.Between(first, second, 5, 1, TooFew, TooMany);

        // Assert: the finding is the one for too many
        Assert.Equal(new RuleFinding(1, 5, TooMany), finding);
    }

    /// <summary>
    ///     Validates that a null argument is rejected.
    /// </summary>
    [Fact]
    public void TokenSpacing_Between_NullArgument_ThrowsArgumentNullException()
    {
        // Arrange: two real tokens
        var (first, second) = Pair("[a, b]\n", TokenKind.FlowEntry);

        // Act and assert: each null argument is rejected, naming the parameter
        Assert.Multiple(
            () => Assert.Equal("first", Assert.Throws<ArgumentNullException>(() => TokenSpacing.Between(null!, second, 0, 1, TooFew, TooMany)).ParamName),
            () => Assert.Equal("second", Assert.Throws<ArgumentNullException>(() => TokenSpacing.Between(first, null!, 0, 1, TooFew, TooMany)).ParamName),
            () => Assert.Equal("tooFew", Assert.Throws<ArgumentNullException>(() => TokenSpacing.Between(first, second, 0, 1, null!, TooMany)).ParamName),
            () => Assert.Equal("tooMany", Assert.Throws<ArgumentNullException>(() => TokenSpacing.Between(first, second, 0, 1, TooFew, null!)).ParamName));
    }

    /// <summary>
    ///     Validates that the neighbors of a token are the tokens next to it, and that the ends have none.
    /// </summary>
    [Fact]
    public void TokenSpacing_PreviousAndNext_GiveTheNeighbors()
    {
        // Arrange: the token stream of a small document
        var stream = SourceDocument.Create("[a]\n").Tokens;
        var last = stream.Tokens.Count - 1;

        // Act: ask for the neighbors of the first, a middle, and the last token
        var beforeFirst = TokenSpacing.Previous(stream, 0);
        var afterFirst = TokenSpacing.Next(stream, 0);
        var beforeMiddle = TokenSpacing.Previous(stream, 2);
        var afterMiddle = TokenSpacing.Next(stream, 2);
        var beforeLast = TokenSpacing.Previous(stream, last);
        var afterLast = TokenSpacing.Next(stream, last);

        // Assert: the neighbors are the adjacent tokens, and the ends have none
        Assert.Multiple(
            () => Assert.Null(beforeFirst),
            () => Assert.Same(stream.Tokens[1], afterFirst),
            () => Assert.Same(stream.Tokens[1], beforeMiddle),
            () => Assert.Same(stream.Tokens[3], afterMiddle),
            () => Assert.Same(stream.Tokens[last - 1], beforeLast),
            () => Assert.Null(afterLast));
    }

    /// <summary>
    ///     Validates that a null stream or an index outside the tokens is rejected.
    /// </summary>
    [Fact]
    public void TokenSpacing_PreviousAndNext_InvalidArguments_Throw()
    {
        // Arrange: the token stream of a small document
        var stream = SourceDocument.Create("a: 1\n").Tokens;
        var count = stream.Tokens.Count;

        // Act and assert: null and out-of-range arguments are rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => TokenSpacing.Previous(null!, 0)),
            () => Assert.Throws<ArgumentNullException>(() => TokenSpacing.Next(null!, 0)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => TokenSpacing.Previous(stream, -1)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => TokenSpacing.Next(stream, -1)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => TokenSpacing.Previous(stream, count)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => TokenSpacing.Next(stream, count)));
    }
}
