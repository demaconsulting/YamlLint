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
    ///     Validates that a block scalar followed by a token on the line after it is never reported, because the
    ///     block scalar takes the indentation of that line.
    /// </summary>
    [Theory]
    [InlineData("x:\n  ? |\n    a\n  :\n")]
    [InlineData("x:\n  ? >\n    a\n  :  b\n")]
    public void TokenSpacing_Between_BlockScalarBeforeToken_ReportsNothing(string text)
    {
        // Arrange: a block scalar key and the value indicator on the line after it, with spaces before it
        var tokens = SourceDocument.Create(text).Tokens.Tokens;
        var index = tokens.ToList().FindIndex(t => t.IsBlockScalar);
        var (first, second) = (tokens[index], tokens[index + 1]);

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

    /// <summary>
    ///     Validates that a gap within the limits has no fix.
    /// </summary>
    [Theory]
    [InlineData("[a, b]\n", 0, 1)]
    [InlineData("[a, b]\n", 1, 1)]
    [InlineData("[a,  b]\n", 1, 2)]
    [InlineData("[a,\tb]\n", 1, 1)]
    [InlineData("[a,b]\n", TokenSpacing.Off, TokenSpacing.Off)]
    public void TokenSpacing_Evaluate_GapWithinLimits_ReturnsNull(string text, int minimum, int maximum)
    {
        // Arrange: a comma and the entry after it
        var document = SourceDocument.Create(text);
        var (first, second) = Pair(text, TokenKind.FlowEntry);

        // Act: evaluate the gap
        var fix = TokenSpacing.Evaluate(document, first, second, minimum, maximum, TooFew, TooMany);

        // Assert: nothing to report
        Assert.Null(fix);
    }

    /// <summary>
    ///     Validates that a gap that is too wide is replaced by exactly the maximum number of spaces, and that the
    ///     finding is the one of <see cref="TokenSpacing.Between"/>.
    /// </summary>
    [Theory]
    [InlineData("[a,  b]\n", 1, "[a, b]\n")]
    [InlineData("[a,     b]\n", 1, "[a, b]\n")]
    [InlineData("[a,  b]\n", 0, "[a,b]\n")]
    [InlineData("[a,    b]\n", 2, "[a,  b]\n")]
    [InlineData("[a,\t b]\n", 1, "[a, b]\n")]
    public void TokenSpacing_Evaluate_MoreThanMaximum_ReplacesTheGapByTheMaximum(string text, int maximum, string expected)
    {
        // Arrange: a comma and the entry after it, with a gap that is wider than the maximum
        var document = SourceDocument.Create(text);
        var (first, second) = Pair(text, TokenKind.FlowEntry);

        // Act: evaluate the gap
        var fix = TokenSpacing.Evaluate(document, first, second, TokenSpacing.Off, maximum, TooFew, TooMany);

        // Assert: one edit that leaves the maximum, with the finding of Between
        Assert.NotNull(fix);
        Assert.Equal(TokenSpacing.Between(first, second, TokenSpacing.Off, maximum, TooFew, TooMany), fix.Value.Finding);
        Assert.Equal(expected, RuleFixing.Apply(text, [fix.Value]));
        Assert.Single(fix.Value.Edits);
    }

    /// <summary>
    ///     Validates that a gap that is too narrow is widened to exactly the minimum, that is, exactly the missing
    ///     spaces are added.
    /// </summary>
    [Theory]
    [InlineData("[a,b]\n", 1, "[a, b]\n")]
    [InlineData("[a,b]\n", 3, "[a,   b]\n")]
    [InlineData("[a, b]\n", 3, "[a,   b]\n")]
    [InlineData("[a,  b]\n", 3, "[a,   b]\n")]
    public void TokenSpacing_Evaluate_FewerThanMinimum_WidensTheGapToTheMinimum(string text, int minimum, string expected)
    {
        // Arrange: a comma and the entry after it, with a gap that is narrower than the minimum
        var document = SourceDocument.Create(text);
        var (first, second) = Pair(text, TokenKind.FlowEntry);

        // Act: evaluate the gap
        var fix = TokenSpacing.Evaluate(document, first, second, minimum, TokenSpacing.Off, TooFew, TooMany);

        // Assert: the finding of Between and an edit that leaves the minimum
        Assert.NotNull(fix);
        Assert.Equal(TokenSpacing.Between(first, second, minimum, TokenSpacing.Off, TooFew, TooMany), fix.Value.Finding);
        Assert.Equal(expected, RuleFixing.Apply(text, [fix.Value]));
    }

    /// <summary>
    ///     Validates that, when both limits are given, a gap above the maximum goes to the maximum and a gap below
    ///     the minimum goes to the minimum.
    /// </summary>
    [Theory]
    [InlineData("[a,    b]\n", "[a,  b]\n")]
    [InlineData("[a,b]\n", "[a, b]\n")]
    public void TokenSpacing_Evaluate_BothLimits_TargetsTheViolatedLimit(string text, string expected)
    {
        // Arrange: limits of one to two spaces
        var document = SourceDocument.Create(text);
        var (first, second) = Pair(text, TokenKind.FlowEntry);

        // Act: evaluate the gap with a minimum of one and a maximum of two
        var fix = TokenSpacing.Evaluate(document, first, second, 1, 2, TooFew, TooMany);

        // Assert: the nearest allowed gap
        Assert.NotNull(fix);
        Assert.Equal(expected, RuleFixing.Apply(text, [fix.Value]));
    }

    /// <summary>
    ///     Validates that a gap that contains something other than spaces and tabs gets a finding but no edit, so
    ///     that a fix can never delete content.
    /// </summary>
    [Fact]
    public void TokenSpacing_Evaluate_GapThatIsNotBlank_ReturnsFindingWithoutEdits()
    {
        // Arrange: the opening and the closing bracket, with entries between them
        const string text = "[a, b]\n";
        var document = SourceDocument.Create(text);
        var tokens = document.Tokens.Tokens;
        var first = tokens.First(t => t.Kind == TokenKind.FlowSequenceStart);
        var second = tokens.First(t => t.Kind == TokenKind.FlowSequenceEnd);

        // Act: evaluate the gap with a maximum of zero
        var fix = TokenSpacing.Evaluate(document, first, second, TokenSpacing.Off, 0, TooFew, TooMany);

        // Assert: the finding is reported and cannot be fixed
        Assert.NotNull(fix);
        Assert.Equal(TokenSpacing.Between(first, second, TokenSpacing.Off, 0, TooFew, TooMany), fix.Value.Finding);
        Assert.False(fix.Value.IsFixable);
    }

    /// <summary>
    ///     Validates that tokens in the wrong order get a finding but no edit.
    /// </summary>
    [Fact]
    public void TokenSpacing_Evaluate_SecondTokenBeforeFirst_ReturnsFindingWithoutEdits()
    {
        // Arrange: the closing bracket given as first and the opening bracket as second token
        const string text = "[a]\n";
        var document = SourceDocument.Create(text);
        var tokens = document.Tokens.Tokens;
        var first = tokens.First(t => t.Kind == TokenKind.FlowSequenceEnd);
        var second = tokens.First(t => t.Kind == TokenKind.FlowSequenceStart);

        // Act: evaluate with a minimum of one
        var fix = TokenSpacing.Evaluate(document, first, second, 1, TokenSpacing.Off, TooFew, TooMany);

        // Assert: reported, not fixable
        Assert.NotNull(fix);
        Assert.False(fix.Value.IsFixable);
    }

    /// <summary>
    ///     Validates that tokens on different lines are not evaluated: a line break is not a gap.
    /// </summary>
    [Fact]
    public void TokenSpacing_Evaluate_TokensOnDifferentLines_ReturnsNull()
    {
        // Arrange: a comma at the end of a line and the entry on the next line
        const string text = "[a,\n b]\n";
        var document = SourceDocument.Create(text);
        var (first, second) = Pair(text, TokenKind.FlowEntry);

        // Act: evaluate with strict limits
        var fix = TokenSpacing.Evaluate(document, first, second, 3, 0, TooFew, TooMany);

        // Assert: nothing
        Assert.Null(fix);
    }

    /// <summary>
    ///     Validates that the offsets of the edit are those of a text with carriage returns, and that a
    ///     character outside the basic plane before the gap shifts them by two units.
    /// </summary>
    [Theory]
    [InlineData("[a,   b]\r\n", "[a, b]\r\n")]
    [InlineData("[\U0001F600,   b]\n", "[\U0001F600, b]\n")]
    public void TokenSpacing_Evaluate_CarriageReturnsAndSurrogatePairs_KeepOffsetsRight(string text, string expected)
    {
        // Arrange: a document with a line terminator of two characters or a surrogate pair before the gap
        var document = SourceDocument.Create(text);
        var (first, second) = Pair(text, TokenKind.FlowEntry);

        // Act: evaluate with a maximum of one
        var fix = TokenSpacing.Evaluate(document, first, second, TokenSpacing.Off, 1, TooFew, TooMany);

        // Assert: the edit is at the UTF-16 offsets of the gap
        Assert.NotNull(fix);
        Assert.Equal(expected, RuleFixing.Apply(text, [fix.Value]));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void TokenSpacing_Evaluate_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a document and two tokens
        const string text = "[a, b]\n";
        var document = SourceDocument.Create(text);
        var (first, second) = Pair(text, TokenKind.FlowEntry);

        // Act and assert: every null argument is rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => TokenSpacing.Evaluate(null!, first, second, 0, 1, TooFew, TooMany)),
            () => Assert.Throws<ArgumentNullException>(() => TokenSpacing.Evaluate(document, null!, second, 0, 1, TooFew, TooMany)),
            () => Assert.Throws<ArgumentNullException>(() => TokenSpacing.Evaluate(document, first, null!, 0, 1, TooFew, TooMany)),
            () => Assert.Throws<ArgumentNullException>(() => TokenSpacing.Evaluate(document, first, second, 0, 1, null!, TooMany)),
            () => Assert.Throws<ArgumentNullException>(() => TokenSpacing.Evaluate(document, first, second, 0, 1, TooFew, null!)));
    }
}
