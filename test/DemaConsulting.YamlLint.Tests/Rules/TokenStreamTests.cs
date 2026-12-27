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
///     Unit tests for <see cref="TokenStream"/>, <see cref="SourceToken"/>, <see cref="SourceComment"/>,
///     <see cref="TokenFailure"/>, and <see cref="SourcePosition"/>.
/// </summary>
/// <remarks>
///     The documents are built from lines so that line endings and a missing final line feed are explicit. The
///     expected extents follow the facts about the YAML scanner that the OTS tests pin: marks are recomputed
///     from offsets, and the extents of brackets, braces, document end markers, and directives are normalized.
/// </remarks>
public class TokenStreamTests
{
    /// <summary>
    ///     Reads the token view of a text.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <returns>The token stream.</returns>
    private static TokenStream Read(string text) => TokenStream.Read(SourceDocument.Create(text));

    /// <summary>
    ///     Describes a token as its kind and its extent in lines and columns.
    /// </summary>
    /// <param name="token">The token.</param>
    /// <returns>For example <c>Value 1:2-1:3</c>.</returns>
    private static string Describe(SourceToken token) =>
        $"{token.Kind} {token.Start.Line}:{token.Start.Column}-{token.End.Line}:{token.End.Column}";

    /// <summary>
    ///     Selects the tokens of a kind.
    /// </summary>
    /// <param name="stream">The token stream.</param>
    /// <param name="kind">The kind to select.</param>
    /// <returns>The tokens of the kind, in stream order.</returns>
    private static List<SourceToken> Of(TokenStream stream, TokenKind kind) =>
        [.. stream.Tokens.Where(t => t.Kind == kind)];

    /// <summary>
    ///     Validates that a null document is rejected.
    /// </summary>
    [Fact]
    public void TokenStream_Read_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: no document
        SourceDocument? document = null;

        // Act and Assert: reading throws, naming the argument
        var exception = Assert.Throws<ArgumentNullException>(() => TokenStream.Read(document!));
        Assert.Equal("document", exception.ParamName);
    }

    /// <summary>
    ///     Validates that the empty text has only the start and the end of the stream.
    /// </summary>
    [Fact]
    public void TokenStream_Read_EmptyText_HasOnlyStreamStartAndEnd()
    {
        // Arrange: the empty text
        const string text = "";

        // Act: read the token view
        var stream = Read(text);

        // Assert: two tokens at line 1, column 1, no comment, and no failure
        Assert.Equal(["StreamStart 1:1-1:1", "StreamEnd 1:1-1:1"], stream.Tokens.Select(Describe));
        Assert.Empty(stream.Comments);
        Assert.Null(stream.Failure);
        Assert.Equal(2, stream.CheckedCount);
    }

    /// <summary>
    ///     Validates that a text of only comments has the comments but no content tokens.
    /// </summary>
    [Fact]
    public void TokenStream_Read_CommentOnlyText_HasCommentsBetweenStreamStartAndEnd()
    {
        // Arrange: two comment lines
        var text = Yaml.Lines("# one", "# two");

        // Act: read the token view
        var stream = Read(text);

        // Assert: the stream tokens only, with both comments between them
        Assert.Equal(["StreamStart 1:1-1:1", "StreamEnd 3:1-3:1"], stream.Tokens.Select(Describe));
        Assert.Equal(["# one", "# two"], stream.Comments.Select(c => c.Text));
        Assert.All(stream.Comments, c => Assert.Equal((0, 1), (c.TokenBefore, c.TokenAfter)));
    }

    /// <summary>
    ///     Validates the kinds and the order of the tokens of a document that uses every kind of token.
    /// </summary>
    [Fact]
    public void TokenStream_Read_MixedDocument_ReportsKindsInStreamOrder()
    {
        // Arrange: a directive, a document start, flow and block collections, an explicit key, an alias, a
        // tag, an anchor, and a document end
        var text = Yaml.Lines(
            "%YAML 1.2",
            "---",
            "a: [b, {c: d}]",
            "? e",
            ": - f",
            "  - *x",
            "g: !!str &y \"h\"",
            "...");

        // Act: read the token view
        var stream = Read(text);

        // Assert: the kinds in stream order, with the synthetic block tokens and the keys in place
        TokenKind[] expected =
        [
            TokenKind.StreamStart, TokenKind.Directive, TokenKind.DocumentStart,
            TokenKind.BlockMappingStart, TokenKind.Key, TokenKind.Scalar, TokenKind.Value,
            TokenKind.FlowSequenceStart, TokenKind.Scalar, TokenKind.FlowEntry,
            TokenKind.FlowMappingStart, TokenKind.Key, TokenKind.Scalar, TokenKind.Value, TokenKind.Scalar,
            TokenKind.FlowMappingEnd, TokenKind.FlowSequenceEnd,
            TokenKind.Key, TokenKind.Scalar, TokenKind.Value,
            TokenKind.BlockSequenceStart, TokenKind.BlockEntry, TokenKind.Scalar,
            TokenKind.BlockEntry, TokenKind.Alias, TokenKind.BlockEnd,
            TokenKind.Key, TokenKind.Scalar, TokenKind.Value, TokenKind.Tag, TokenKind.Anchor, TokenKind.Scalar,
            TokenKind.BlockEnd, TokenKind.DocumentEnd, TokenKind.StreamEnd
        ];
        Assert.Equal(expected, stream.Tokens.Select(t => t.Kind));
        Assert.Null(stream.Failure);
        Assert.Equal(stream.Tokens.Count, stream.CheckedCount);
    }

    /// <summary>
    ///     Validates that the style of every scalar token is reported.
    /// </summary>
    [Fact]
    public void TokenStream_Read_Scalars_ReportTheirStyle()
    {
        // Arrange: a plain, a single-quoted, a double-quoted, a literal, and a folded scalar value
        var text = Yaml.Lines("a: plain", "b: 'single'", "c: \"double\"", "d: |", "  lit", "e: >", "  fold");

        // Act: read the token view and keep the value scalars, which follow the value indicators
        var stream = Read(text);
        var values = stream.Tokens.Where((t, i) => t.Kind == TokenKind.Scalar && stream.Tokens[i - 1].Kind == TokenKind.Value);

        // Assert: one style each, and the non-scalar tokens have none
        Assert.Equal(
            [TokenScalarStyle.Plain, TokenScalarStyle.SingleQuoted, TokenScalarStyle.DoubleQuoted, TokenScalarStyle.Literal, TokenScalarStyle.Folded],
            values.Select(t => t.ScalarStyle));
        Assert.All(stream.Tokens.Where(t => t.Kind != TokenKind.Scalar), t => Assert.Equal(TokenScalarStyle.None, t.ScalarStyle));
        Assert.Equal([false, false, false, true, true], values.Select(t => t.IsBlockScalar));
    }

    /// <summary>
    ///     Validates that brackets and braces are one character wide.
    /// </summary>
    [Fact]
    public void TokenStream_Read_FlowBracketsAndBraces_AreOneCharacterWide()
    {
        // Arrange: a flow sequence in a flow mapping
        var text = Yaml.Lines("{a: [b]}");

        // Act: read the token view
        var stream = Read(text);

        // Assert: all four brackets and braces span exactly one character
        Assert.Equal(
            ["FlowMappingStart 1:1-1:2", "FlowSequenceStart 1:5-1:6", "FlowSequenceEnd 1:7-1:8", "FlowMappingEnd 1:8-1:9"],
            stream.Tokens
                .Where(t => t.Kind is TokenKind.FlowMappingStart or TokenKind.FlowMappingEnd or TokenKind.FlowSequenceStart or TokenKind.FlowSequenceEnd)
                .Select(Describe));
    }

    /// <summary>
    ///     Validates that a document end marker is three characters wide.
    /// </summary>
    [Fact]
    public void TokenStream_Read_DocumentEnd_IsThreeCharactersWide()
    {
        // Arrange: a document that ends with a marker, and one that ends with a marker at the end of the text
        var withLineFeed = Yaml.Lines("a: 1", "...");
        var withoutLineFeed = Yaml.LinesWithoutFinalNewline("a: 1", "...");

        // Act: read both
        var first = Of(Read(withLineFeed), TokenKind.DocumentEnd);
        var second = Of(Read(withoutLineFeed), TokenKind.DocumentEnd);

        // Assert: the marker covers its three characters in both
        Assert.Equal(["DocumentEnd 2:1-2:4"], first.Select(Describe));
        Assert.Equal(["DocumentEnd 2:1-2:4"], second.Select(Describe));
        Assert.Equal(3, second[0].End.Index - second[0].Start.Index);
    }

    /// <summary>
    ///     Validates that a directive covers its text and not a trailing comment.
    /// </summary>
    [Fact]
    public void TokenStream_Read_Directives_CoverTheirTextWithoutTrailingComment()
    {
        // Arrange: a version directive and a tag directive, both with a trailing comment
        var text = Yaml.Lines("%YAML 1.2 # version", "%TAG !e! tag:x,2000:  # tag", "---", "a: 1");

        // Act: read the token view
        var stream = Read(text);

        // Assert: the directives end before the spaces that precede the comment, and the comments are separate
        Assert.Equal(["Directive 1:1-1:10", "Directive 2:1-2:21"], Of(stream, TokenKind.Directive).Select(Describe));
        Assert.Equal(["# version", "# tag"], stream.Comments.Select(c => c.Text));
        Assert.Equal([true, true], stream.Comments.Select(c => c.IsInline));
    }

    /// <summary>
    ///     Validates the width of the indicator tokens and the difference between a simple and an explicit key.
    /// </summary>
    [Fact]
    public void TokenStream_Read_Indicators_HaveTheirWidth()
    {
        // Arrange: a simple key, an explicit key, a block entry, and a flow entry
        var text = Yaml.Lines("a: [b, c]", "? d", ": - e");

        // Act: read the token view
        var stream = Read(text);
        var keys = Of(stream, TokenKind.Key);

        // Assert: the simple key is empty, the explicit key is the question mark, and the others are one wide
        Assert.Equal(["Key 1:1-1:1", "Key 2:1-2:2"], keys.Select(Describe));
        Assert.Equal([false, true], keys.Select(k => k.IsExplicitKey));
        Assert.Equal(["Value 1:2-1:3", "Value 3:1-3:2"], Of(stream, TokenKind.Value).Select(Describe));
        Assert.Equal(["FlowEntry 1:6-1:7"], Of(stream, TokenKind.FlowEntry).Select(Describe));
        Assert.Equal(["BlockEntry 3:3-3:4"], Of(stream, TokenKind.BlockEntry).Select(Describe));
        Assert.All(stream.Tokens.Where(t => t.Kind != TokenKind.Key), t => Assert.False(t.IsExplicitKey));
    }

    /// <summary>
    ///     Validates that anchors, aliases, and tags cover their text.
    /// </summary>
    [Fact]
    public void TokenStream_Read_AnchorAliasAndTag_CoverTheirText()
    {
        // Arrange: an anchor, an alias, and a tag
        var text = Yaml.Lines("a: &anchor x", "b: *anchor", "c: !!str y");

        // Act: read the token view
        var stream = Read(text);

        // Assert: the extents are the written text
        Assert.Equal(["Anchor 1:4-1:11"], Of(stream, TokenKind.Anchor).Select(Describe));
        Assert.Equal(["Alias 2:4-2:11"], Of(stream, TokenKind.Alias).Select(Describe));
        Assert.Equal(["Tag 3:4-3:9"], Of(stream, TokenKind.Tag).Select(Describe));
    }

    /// <summary>
    ///     Validates that the offset counts UTF-16 units and the column counts code points.
    /// </summary>
    [Fact]
    public void TokenStream_Read_AstralCharacter_OffsetsCountUnitsAndColumnsCountCodePoints()
    {
        // Arrange: a quoted scalar that holds a character outside the Basic Multilingual Plane
        var text = Yaml.Lines("\"\U0001F600\": b");

        // Act: read the token view
        var stream = Read(text);
        var scalar = Of(stream, TokenKind.Scalar)[0];
        var value = Of(stream, TokenKind.Value)[0];

        // Assert: the quoted scalar is four units but three code points wide, and what follows is shifted by one
        Assert.Equal(["Scalar 1:1-1:4", "Value 1:4-1:5"], new[] { scalar, value }.Select(Describe));
        Assert.Equal((0, 4), (scalar.Start.Index, scalar.End.Index));
        Assert.Equal((4, 5), (value.Start.Index, value.End.Index));
    }

    /// <summary>
    ///     Validates that carriage-return line feed text gives the same lines and columns as line feed text, with
    ///     offsets that count the carriage returns.
    /// </summary>
    [Fact]
    public void TokenStream_Read_Crlf_GivesSameLinesAndColumnsAsLf()
    {
        // Arrange: the same document with both line endings
        string[] lines = ["a: 1  # c", "b: [x, y]", "c: 2"];

        // Act: read both
        var lf = Read(Yaml.Lines(lines));
        var crlf = Read(Yaml.LinesCrlf(lines));

        // Assert: the extents and the comment text are the same, and the offsets shift by one per line
        Assert.Equal(lf.Tokens.Select(Describe), crlf.Tokens.Select(Describe));
        Assert.Equal(lf.Comments.Select(c => c.Text), crlf.Comments.Select(c => c.Text));
        var lastLf = Of(lf, TokenKind.Scalar)[^1].Start.Index;
        var lastCrlf = Of(crlf, TokenKind.Scalar)[^1].Start.Index;
        Assert.Equal(lastLf + 2, lastCrlf);
    }

    /// <summary>
    ///     Validates that the end of the stream is on the last line when the text has no final line break, and on
    ///     the next line when it has one.
    /// </summary>
    [Fact]
    public void TokenStream_Read_StreamEnd_FollowsTheFinalLineBreak()
    {
        // Arrange: the same line with and without a final line feed
        var withLineFeed = Yaml.Lines("a: 1");
        var withoutLineFeed = Yaml.LinesWithoutFinalNewline("a: 1");

        // Act: read both
        var first = Read(withLineFeed).Tokens[^1];
        var second = Read(withoutLineFeed).Tokens[^1];

        // Assert: the end is at line 2 column 1 after a line feed, and just after the text otherwise
        Assert.Equal("StreamEnd 2:1-2:1", Describe(first));
        Assert.Equal("StreamEnd 1:5-1:5", Describe(second));
        Assert.Equal(4, second.Start.Index);
    }

    /// <summary>
    ///     Validates the text, the position, the neighbors, and the grouping of comments.
    /// </summary>
    [Fact]
    public void TokenStream_Read_Comments_ReportTextPositionAndNeighbors()
    {
        // Arrange: a leading comment, a trailing comment, and two comments on their own lines
        var text = Yaml.Lines("# first", "a: 1  # trailing", "# one", "# two", "b: 2");

        // Act: read the token view
        var stream = Read(text);

        // Assert: the texts and positions
        Assert.Equal(["# first", "# trailing", "# one", "# two"], stream.Comments.Select(c => c.Text));
        Assert.Equal([(1, 1), (2, 7), (3, 1), (4, 1)], stream.Comments.Select(c => (c.Start.Line, c.Start.Column)));
        Assert.Equal([(1, 8), (2, 17), (3, 6), (4, 6)], stream.Comments.Select(c => (c.End.Line, c.End.Column)));
        Assert.Equal([false, true, false, false], stream.Comments.Select(c => c.IsInline));

        // Assert: the tokens around each comment and the previous comment of the same gap
        Assert.Equal([0, 5, 5, 5], stream.Comments.Select(c => c.TokenBefore));
        Assert.Equal([1, 6, 6, 6], stream.Comments.Select(c => c.TokenAfter));
        Assert.Equal([-1, -1, 1, 2], stream.Comments.Select(c => c.PreviousInGap));
        Assert.Equal(TokenKind.Scalar, stream.Tokens[stream.Comments[1].TokenBefore].Kind);
        Assert.Equal(TokenKind.Key, stream.Tokens[stream.Comments[1].TokenAfter].Kind);
    }

    /// <summary>
    ///     Validates that the text of a comment keeps its trailing spaces but not the line terminator.
    /// </summary>
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void TokenStream_Read_CommentText_KeepsTrailingSpacesWithoutTerminator(string terminator)
    {
        // Arrange: a comment with trailing spaces and the terminator under test
        var text = "a: 1 # c  " + terminator + "b: 2" + terminator;

        // Act: read the token view
        var comment = Assert.Single(Read(text).Comments);

        // Assert: the text ends with the spaces, and the end is after them on the same line
        Assert.Equal("# c  ", comment.Text);
        Assert.Equal((1, 11), (comment.End.Line, comment.End.Column));
        Assert.Equal(comment.Start.Index + comment.Text.Length, comment.End.Index);
    }

    /// <summary>
    ///     Validates that a number sign inside a quoted, plain, or block scalar is not a comment.
    /// </summary>
    [Fact]
    public void TokenStream_Read_HashInsideScalars_IsNotAComment()
    {
        // Arrange: number signs in every kind of scalar
        var text = Yaml.Lines("a: 'x # y'", "b: \"x # y\"", "c: x#y", "d: |", "  x # y", "e: >", "  # z");

        // Act: read the token view
        var stream = Read(text);

        // Assert: no comment at all
        Assert.Empty(stream.Comments);
        Assert.Null(stream.Failure);
    }

    /// <summary>
    ///     Validates that a comment in the header of a block scalar is dropped, and that a comment after the
    ///     scalar is kept and marked as following a block scalar.
    /// </summary>
    [Theory]
    [InlineData("|")]
    [InlineData(">")]
    [InlineData("|-")]
    [InlineData(">+")]
    public void TokenStream_Read_BlockScalarHeaderComment_IsDroppedAndFollowingCommentIsMarked(string indicator)
    {
        // Arrange: a block scalar whose header has a comment, followed by a comment at the start of a line
        var text = Yaml.Lines("k: " + indicator + " # header", "  text", "  # content", "# after", "z: 1");

        // Act: read the token view
        var stream = Read(text);

        // Assert: only the comment after the scalar remains, and it follows a block scalar
        var comment = Assert.Single(stream.Comments);
        Assert.Equal("# after", comment.Text);
        Assert.True(comment.FollowsBlockScalar);
        Assert.False(comment.IsInline);
        Assert.Equal(TokenKind.Scalar, stream.Tokens[comment.TokenBefore].Kind);
        Assert.True(stream.Tokens[comment.TokenBefore].IsBlockScalar);
    }

    /// <summary>
    ///     Validates that a comment after a plain scalar is not marked as following a block scalar.
    /// </summary>
    [Fact]
    public void TokenStream_Read_CommentAfterPlainScalar_DoesNotFollowBlockScalar()
    {
        // Arrange: a comment after a plain scalar
        var text = Yaml.Lines("a: 1", "# c");

        // Act: read the token view
        var comment = Assert.Single(Read(text).Comments);

        // Assert: the flag is off
        Assert.False(comment.FollowsBlockScalar);
    }

    /// <summary>
    ///     Validates that a comment on the same line as a line start marker and one after a hyphen are inline.
    /// </summary>
    [Fact]
    public void TokenStream_Read_CommentsAfterMarkers_AreInline()
    {
        // Arrange: comments after a document start, a hyphen, and an indented comment on its own line
        var text = Yaml.Lines("--- # a", "- # b", "  x", "  # c");

        // Act: read the token view
        var stream = Read(text);

        // Assert: the first two have content before them, the indented one has only white space
        Assert.Equal([true, true, false], stream.Comments.Select(c => c.IsInline));
    }

    /// <summary>
    ///     Validates that the column of a comment counts code points.
    /// </summary>
    [Fact]
    public void TokenStream_Read_CommentAfterAstralCharacter_ColumnCountsCodePoints()
    {
        // Arrange: a comment after a character outside the Basic Multilingual Plane
        var text = Yaml.Lines("a: \U0001F600 # c");

        // Act: read the token view
        var comment = Assert.Single(Read(text).Comments);

        // Assert: five code points before the comment, but six UTF-16 units
        Assert.Equal(6, comment.Start.Column);
        Assert.Equal(6, comment.Start.Index);
    }

    /// <summary>
    ///     Validates that a text with an unclosed quote ends the stream with a positioned failure and keeps the
    ///     tokens that were read.
    /// </summary>
    [Fact]
    public void TokenStream_Read_UnterminatedQuote_ReportsFailureAndKeepsEarlierTokens()
    {
        // Arrange: a quoted scalar that is never closed
        var text = Yaml.Lines("a: 'x");

        // Act: read the token view
        var stream = Read(text);

        // Assert: the failure is at the quote, the earlier tokens are kept, and the last two are not checked
        Assert.NotNull(stream.Failure);
        Assert.Equal((1, 4), (stream.Failure.Position.Line, stream.Failure.Position.Column));
        Assert.NotEmpty(stream.Failure.Message);
        Assert.Equal(["StreamStart", "BlockMappingStart", "Key", "Scalar", "Value"], stream.Tokens.Select(t => t.Kind.ToString()));
        Assert.Equal(stream.Tokens.Count - 2, stream.CheckedCount);
    }

    /// <summary>
    ///     Validates that a failure without a position is reported at the end of the last token that was read.
    /// </summary>
    [Fact]
    public void TokenStream_Read_FailureWithoutPosition_ReportsFailureAtEndOfLastToken()
    {
        // Arrange: a flow sequence with a verbatim tag that is not a URI, which the scanner rejects without a position
        var text = Yaml.Lines("a: [1, !<$:?> 2", "b: c");

        // Act: read the token view
        var stream = Read(text);

        // Assert: the failure is where the last token ends, and the tokens before it are kept
        Assert.NotNull(stream.Failure);
        Assert.Equal(stream.Tokens[^1].End, stream.Failure.Position);
        Assert.Equal(TokenKind.FlowEntry, stream.Tokens[^1].Kind);
        Assert.Equal(stream.Tokens.Count - 2, stream.CheckedCount);
    }

    /// <summary>
    ///     Validates that an error token that the scanner repeats forever ends the stream at its first
    ///     occurrence.
    /// </summary>
    [Fact]
    public void TokenStream_Read_RepeatedErrorToken_StopsAtTheFirst()
    {
        // Arrange: a plain scalar followed on the next line by a mapping key, which the scanner reports
        // as an error token again and again
        var text = Yaml.Lines("# first", "word", "key: value");

        // Act: read the token view, which must return
        var stream = Read(text);

        // Assert: the failure is at the key, and no token was read after the stream start
        Assert.NotNull(stream.Failure);
        Assert.Equal((3, 4), (stream.Failure.Position.Line, stream.Failure.Position.Column));
        Assert.Equal(["StreamStart 1:1-1:1"], stream.Tokens.Select(Describe));
        Assert.Equal(0, stream.CheckedCount);
    }

    /// <summary>
    ///     Validates that tab indentation, which the scanner rejects, gives a failure and not an exception.
    /// </summary>
    [Fact]
    public void TokenStream_Read_TabIndentation_ReportsFailure()
    {
        // Arrange: a line indented with a tab
        var text = Yaml.Lines("a: 1", "\tb: 2");

        // Act: read the token view
        var stream = Read(text);

        // Assert: the stream has a failure and the first tokens
        Assert.NotNull(stream.Failure);
        Assert.Equal(TokenKind.StreamStart, stream.Tokens[0].Kind);
    }

    /// <summary>
    ///     Validates that a tab between tokens, which the scanner of this library reads but the scanner of PyYAML does
    ///     not, stops the token stream there as a failure does: the tokens and comments before the tab are kept, the
    ///     last two tokens are not checked, and nothing after the tab is read.
    /// </summary>
    [Fact]
    public void TokenStream_Read_TabBetweenTokens_StopsLikeAScannerFailureOfPyYaml()
    {
        // Arrange: comments before and after a mapping entry with a tab after the colon
        var text = Yaml.Lines("# early", "a: 1", "b:\t2 # late", "c: 3");

        // Act: read the token view
        var stream = Read(text);

        // Assert: the failure is at the tab, the tokens end before it, and only the early comment is kept
        Assert.NotNull(stream.Failure);
        Assert.Multiple(
            () => Assert.Equal((3, 3), (stream.Failure.Position.Line, stream.Failure.Position.Column)),
            () => Assert.All(stream.Tokens, token => Assert.True(token.Start.Index < stream.Failure.Position.Index)),
            () => Assert.Equal(stream.Tokens.Count - 2, stream.CheckedCount),
            () => Assert.Equal(["# early"], stream.Comments.Select(c => c.Text)));
    }

    /// <summary>
    ///     Validates that a tab that PyYAML accepts (inside a quoted scalar, a block scalar, or a comment) does not stop
    ///     the token stream.
    /// </summary>
    [Fact]
    public void TokenStream_Read_TabInsideTokens_HasNoFailure()
    {
        // Arrange: a tab in a quoted scalar, a block scalar, and a comment
        var text = Yaml.Lines("a: \"x\ty\"", "b: |", "  p\tq", "c: d # e\tf");

        // Act: read the token view
        var stream = Read(text);

        // Assert: no failure, and every token is checked
        Assert.Null(stream.Failure);
        Assert.Equal(stream.Tokens.Count, stream.CheckedCount);
    }

    /// <summary>
    ///     Validates that a failure leaves out the last two tokens and the comments that follow them, and keeps
    ///     the earlier comments.
    /// </summary>
    [Fact]
    public void TokenStream_Read_Failure_LimitsCheckedTokensAndComments()
    {
        // Arrange: comments before the failure and one after the last tokens that were read (the quote is never closed)
        var text = Yaml.Lines("# early", "a: [1, 2, # late", "  'x");

        // Act: read the token view
        var stream = Read(text);

        // Assert: the early comment is kept and the late one, after the held-back tokens, is not
        Assert.NotNull(stream.Failure);
        Assert.Equal(["# early"], stream.Comments.Select(c => c.Text));
        Assert.All(stream.Comments, c => Assert.True(c.TokenBefore < stream.CheckedCount));
    }

    /// <summary>
    ///     Validates that a stream without failure has no failure and checks every token.
    /// </summary>
    [Fact]
    public void TokenStream_Read_WellFormedText_HasNoFailureAndChecksEveryToken()
    {
        // Arrange: a well-formed document
        var text = Yaml.Lines("a: [1, 2]", "b:", "  - c");

        // Act: read the token view
        var stream = Read(text);

        // Assert: no failure, all tokens checked
        Assert.Null(stream.Failure);
        Assert.Equal(stream.Tokens.Count, stream.CheckedCount);
    }

    /// <summary>
    ///     Validates that the empty key of a mapping entry without a key does not start before the token that precedes
    ///     it, and sits where the entry starts.
    /// </summary>
    [Theory]
    [InlineData(": a\n: b\n")]
    [InlineData("a: 1\n: b\n")]
    [InlineData("- : a\n  : b\n")]
    public void TokenStream_Read_EntriesWithoutKey_KeepStartOffsetsOrdered(string text)
    {
        // Arrange: a mapping whose entries have an empty key (YAML 1.2)

        // Act: read the token view
        var stream = Read(text);

        // Assert: the offsets never decrease, and a key without text sits at the start of its value indicator
        Assert.Null(stream.Failure);
        for (var i = 1; i < stream.Tokens.Count; i++)
        {
            Assert.True(stream.Tokens[i - 1].Start.Index <= stream.Tokens[i].Start.Index, $"token {i} of {stream.Tokens.Count}");
        }

        foreach (var (token, index) in stream.Tokens.Select((t, i) => (t, i)).Where(p => p.t.Kind == TokenKind.Key && !p.t.IsExplicitKey && p.i + 1 < stream.Tokens.Count))
        {
            Assert.True(token.Start.Index <= stream.Tokens[index + 1].Start.Index);
            Assert.Equal(token.Start.Index, token.End.Index);
        }
    }

    /// <summary>
    ///     Validates that the start offsets of the tokens never decrease and every offset is the same as its
    ///     line and column, for every YAML file of the repository.
    /// </summary>
    [Fact]
    public void TokenStream_Read_RepositoryYamlFiles_StartOffsetsNeverDecrease()
    {
        // Arrange: every YAML file of the repository, outside the build output and the git-ignored verification corpus
        // (the corpus holds deliberately invalid YAML and is the subject of tools/YamlLint.Verify)
        var root = FindRepositoryRoot();
        var files = Directory.EnumerateFiles(root, "*.yaml", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(root, "*.yml", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}.corpus{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}.venv{Path.DirectorySeparatorChar}"))
            .ToList();
        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            // Act: read the token view of the file
            var document = SourceDocument.Create(File.ReadAllText(file).TrimStart((char)0xFEFF));
            var stream = document.Tokens;

            // Assert: the offsets never decrease, every extent is ordered, and the positions follow the offsets
            for (var i = 1; i < stream.Tokens.Count; i++)
            {
                Assert.True(
                    stream.Tokens[i - 1].Start.Index <= stream.Tokens[i].Start.Index,
                    $"{file}: token {i} starts before token {i - 1}");
            }

            Assert.All(stream.Tokens, t =>
            {
                Assert.True(t.Start.Index <= t.End.Index, $"{file}: {Describe(t)}");
                Assert.Equal(document.GetPosition(t.Start.Index), t.Start);
            });
        }
    }

    /// <summary>
    ///     Validates that the lists of tokens and comments cannot be changed by casting them.
    /// </summary>
    [Fact]
    public void TokenStream_Lists_CastToMutableCollection_CannotChangeStream()
    {
        // Arrange: a stream with tokens and a comment
        var stream = Read(Yaml.Lines("a: 1 # c"));
        var tokenCount = stream.Tokens.Count;
        var token = stream.Tokens[0];

        // Act: try to change both lists through the mutable interfaces they offer
        Assert.IsNotType<List<SourceToken>>(stream.Tokens);
        Assert.IsNotType<List<SourceComment>>(stream.Comments);
        var tokens = Assert.IsType<IList<SourceToken>>(stream.Tokens, exactMatch: false);
        var comments = Assert.IsType<IList<SourceComment>>(stream.Comments, exactMatch: false);
        Assert.True(tokens.IsReadOnly);
        Assert.True(comments.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => tokens.Clear());
        Assert.Throws<NotSupportedException>(() => tokens.Add(token));
        Assert.Throws<NotSupportedException>(() => comments.Clear());

        // Assert: the stream is unchanged
        Assert.Equal(tokenCount, stream.Tokens.Count);
        Assert.Single(stream.Comments);
    }

    /// <summary>
    ///     Validates that reading the same document on many threads at once gives equal streams.
    /// </summary>
    [Fact]
    public void TokenStream_Read_ManyThreads_GiveEqualStreams()
    {
        // Arrange: one document that is read by many threads
        var document = SourceDocument.Create(Yaml.Lines("# c", "a: [1, 2]  # d", "b:", "  - x"));
        var expected = TokenStream.Read(document).Tokens.Select(Describe).ToList();

        // Act: read it in parallel
        var results = new List<string>[16];
        Parallel.For(0, results.Length, i => results[i] = [.. TokenStream.Read(document).Tokens.Select(Describe)]);

        // Assert: every thread saw the same tokens
        Assert.All(results, r => Assert.Equal(expected, r));
    }

    /// <summary>
    ///     Validates that a token whose end is before its start is rejected.
    /// </summary>
    [Fact]
    public void SourceToken_Constructor_EndBeforeStart_ThrowsArgumentException()
    {
        // Arrange: an end offset before the start offset
        var start = new SourcePosition(5, 1, 6);
        var end = new SourcePosition(4, 1, 5);

        // Act and Assert: construction throws, naming the end
        var exception = Assert.Throws<ArgumentException>(() => new SourceToken(TokenKind.Scalar, start, end));
        Assert.Equal("end", exception.ParamName);
    }

    /// <summary>
    ///     Validates that a comment without text is rejected.
    /// </summary>
    [Fact]
    public void SourceComment_Constructor_NullText_ThrowsArgumentNullException()
    {
        // Arrange: a position for the comment
        var position = new SourcePosition(0, 1, 1);

        // Act and Assert: construction throws, naming the text
        var exception = Assert.Throws<ArgumentNullException>(() => new SourceComment(position, position, null!, false, 0, 1, -1, false));
        Assert.Equal("text", exception.ParamName);
    }

    /// <summary>
    ///     Validates that a failure without a message is rejected.
    /// </summary>
    [Fact]
    public void TokenFailure_Constructor_NullMessage_ThrowsArgumentNullException()
    {
        // Arrange: a position for the failure
        var position = new SourcePosition(0, 1, 1);

        // Act and Assert: construction throws, naming the message
        var exception = Assert.Throws<ArgumentNullException>(() => new TokenFailure(position, null!));
        Assert.Equal("message", exception.ParamName);
    }

    /// <summary>
    ///     Validates which exceptions of the YAML library count as a failure of the text.
    /// </summary>
    [Theory]
    [InlineData(typeof(InvalidOperationException), true)]
    [InlineData(typeof(ArgumentException), true)]
    [InlineData(typeof(FormatException), true)]
    [InlineData(typeof(IndexOutOfRangeException), true)]
    [InlineData(typeof(NullReferenceException), true)]
    [InlineData(typeof(OutOfMemoryException), false)]
    [InlineData(typeof(AccessViolationException), false)]
    [InlineData(typeof(OperationCanceledException), false)]
    public void TokenFailure_IsParserFailure_ExceptionType_DecidesWhetherItIsATextFailure(Type type, bool expected)
    {
        // Arrange: an exception of the type
        var exception = (Exception)Activator.CreateInstance(type)!;

        // Act: ask
        var isFailure = TokenFailure.IsParserFailure(exception);

        // Assert: only the exceptions that say the process is in trouble are not failures of the text
        Assert.Equal(expected, isFailure);
    }

    /// <summary>
    ///     Validates that a missing exception is rejected.
    /// </summary>
    [Fact]
    public void TokenFailure_IsParserFailure_NullException_ThrowsArgumentNullException()
    {
        // Arrange and act: ask about no exception
        var exception = Assert.Throws<ArgumentNullException>(() => TokenFailure.IsParserFailure(null!));

        // Assert: the parameter is named
        Assert.Equal("exception", exception.ParamName);
    }

    /// <summary>
    ///     Validates that scalars, anchors, aliases, and tags carry their value and that other tokens carry none.
    /// </summary>
    [Fact]
    public void TokenStream_Read_ScalarAnchorAliasAndTag_CarryTheirValue()
    {
        // Arrange: an anchored scalar, an alias, a tagged scalar, escapes in a double-quoted scalar, and a folded line
        var stream = Read(Yaml.Lines("a: &x 1", "b: *x", "c: !!str \"t\\tu\"", "d: 'it''s'", "e: p", "  q"));

        // Act: select the tokens that carry a value
        var scalars = Of(stream, TokenKind.Scalar).Select(t => t.Value);
        var anchors = Of(stream, TokenKind.Anchor).Select(t => t.Value);
        var aliases = Of(stream, TokenKind.Alias).Select(t => t.Value);
        var tags = Of(stream, TokenKind.Tag).Select(t => t.Value);

        // Assert: the decoded values, the names without the sigils, the tag with its handle, and no value elsewhere
        Assert.Multiple(
            () => Assert.Equal(["a", "1", "b", "c", "t\tu", "d", "it's", "e", "p q"], scalars),
            () => Assert.Equal(["x"], anchors),
            () => Assert.Equal(["x"], aliases),
            () => Assert.Equal(["!!str"], tags),
            () => Assert.All(
                stream.Tokens.Where(t => t.Kind is not (TokenKind.Scalar or TokenKind.Anchor or TokenKind.Alias or TokenKind.Tag)),
                t => Assert.Equal(string.Empty, t.Value)));
    }

    /// <summary>
    ///     Validates that a token cannot be created with a null value.
    /// </summary>
    [Fact]
    public void SourceToken_Constructor_NullValue_ThrowsArgumentNullException()
    {
        // Arrange: a position for the token
        var position = new SourcePosition(0, 1, 1);

        // Act and Assert: construction throws, naming the value
        var exception = Assert.Throws<ArgumentNullException>(
            () => new SourceToken(TokenKind.Scalar, position, position, TokenScalarStyle.Plain, null!));
        Assert.Equal("value", exception.ParamName);
    }

    /// <summary>
    ///     Finds the root folder of the repository, which holds the solution file.
    /// </summary>
    /// <returns>The path of the repository root.</returns>
    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "DemaConsulting.YamlLint.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
