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
///     Unit tests for <see cref="PyYamlStrictness"/>.
/// </summary>
/// <remarks>
///     The expected positions and reasons are those that PyYAML gives for the same text (the problem text of the
///     scanner or parser error, and the 1-based line and column of its mark), which is what Python yamllint reports.
///     The scanner failures are read from the token view of the document, which applies them, and the parser failures
///     from <see cref="PyYamlStrictness.FindParserFailure"/>.
/// </remarks>
public class PyYamlStrictnessTests
{
    /// <summary>
    ///     The reason that PyYAML gives for a tab that cannot start a token.
    /// </summary>
    private const string TabReason = "found character '\\t' that cannot start any token";

    /// <summary>
    ///     The reason that PyYAML gives for a colon without a key in a block mapping.
    /// </summary>
    private const string BlockEndReason = "expected <block end>, but found ':'";

    /// <summary>
    ///     The reason that PyYAML gives for a colon where it expects the content of a node.
    /// </summary>
    private const string NodeContentReason = "expected the node content, but found ':'";

    /// <summary>
    ///     Finds the first failure, of the scanner or the parser, that PyYAML reports for a text.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <returns>The failure of the parser when it comes first, otherwise the failure of the scanner.</returns>
    private static TokenFailure? Find(string text)
    {
        var document = SourceDocument.Create(text);
        var parser = PyYamlStrictness.FindParserFailure(document);
        var scanner = document.Tokens.Failure;
        return parser is not null && (scanner is null || parser.Position.Index <= scanner.Position.Index) ? parser : scanner;
    }

    /// <summary>
    ///     Asserts the position and the reason of the failure of a text.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="line">The expected line.</param>
    /// <param name="column">The expected column.</param>
    /// <param name="reason">The expected reason.</param>
    private static void AssertFailure(string text, int line, int column, string reason)
    {
        var failure = Find(text);
        Assert.NotNull(failure);
        Assert.Multiple(
            () => Assert.Equal((line, column), (failure.Position.Line, failure.Position.Column)),
            () => Assert.Equal(reason, failure.Message));
    }

    /// <summary>
    ///     Validates that a tab between tokens, after a value, inside a plain scalar, or in the indentation is a
    ///     failure at the tab, and that the token view stops there.
    /// </summary>
    [Theory]
    [InlineData("[ots]\t\n", 1, 6)]
    [InlineData("a:\tb\n", 1, 3)]
    [InlineData("a: b\t\n", 1, 5)]
    [InlineData("a: b\t# c\n", 1, 5)]
    [InlineData("a: b\tc\n", 1, 5)]
    [InlineData("-\t-1\n", 1, 2)]
    [InlineData("- a\n-\tb\n", 2, 2)]
    [InlineData("?\ta\n:\tb\n", 1, 2)]
    [InlineData("---\tscalar\n", 1, 4)]
    [InlineData("a: 'x'\t\n", 1, 7)]
    [InlineData("a: [1,\t2]\n", 1, 7)]
    [InlineData("key:\n  value\n  with\n  \t\n  tabs\n", 4, 3)]
    public void PyYamlStrictness_FindScannerFailure_TabOutsideTokens_ReportsTheTab(string text, int line, int column)
    {
        // Arrange: a text with a tab that is not inside a quoted scalar, a block scalar, or a comment

        // Act and assert: the failure is the tab, with the reason of PyYAML
        AssertFailure(text, line, column, TabReason);
    }

    /// <summary>
    ///     Validates that a tab inside a quoted scalar, the content of a block scalar, a comment, or a directive that is
    ///     skipped is not a failure.
    /// </summary>
    [Theory]
    [InlineData("a: \"x\ty\"\n")]
    [InlineData("a: 'x\ty'\n")]
    [InlineData("a: |\n  x\ty\n")]
    [InlineData("a: |\n  one\n  \ttwo\n")]
    [InlineData("a: \"x\n \t y\"\n")]
    [InlineData("# a\tb\n")]
    [InlineData("a: b # c\td\n")]
    [InlineData("%FOO \t bar\n--- \"foo\"\n")]
    public void PyYamlStrictness_FindScannerFailure_TabInsideTokens_ReportsNothing(string text)
    {
        // Arrange: a text with a tab inside a token that PyYAML reads as a whole

        // Act and assert: neither the scanner nor the parser fails
        Assert.Null(Find(text));
    }

    /// <summary>
    ///     Validates that a tab in the header of a block scalar, and a tab that starts the content of a block scalar at
    ///     the top level, are failures with the reasons of PyYAML.
    /// </summary>
    [Theory]
    [InlineData("a: |\t\n  x\n", 1, 5, "expected chomping or indentation indicators, but found '\\t'")]
    [InlineData("a: |2\t\n  x\n", 1, 6, "expected chomping or indentation indicators, but found '\\t'")]
    [InlineData("--- |\n\tfolded\n", 2, 1, TabReason)]
    public void PyYamlStrictness_FindScannerFailure_TabInBlockScalar_ReportsTheReasonOfPyYaml(string text, int line, int column, string reason)
    {
        // Arrange: a block scalar with a tab where PyYAML expects a space, a comment, or a line break

        // Act and assert: the failure is at the tab
        AssertFailure(text, line, column, reason);
    }

    /// <summary>
    ///     Validates that a token stream stops at the failure of the scanner of PyYAML: the tokens before it are kept, the
    ///     others dropped, and the failure is given.
    /// </summary>
    [Fact]
    public void PyYamlStrictness_FindScannerFailure_Failure_StopsTheTokenStream()
    {
        // Arrange: a mapping whose second entry has a tab after the colon
        var stream = SourceDocument.Create("a: 1\nb:\t2\nc: 3\n").Tokens;

        // Act: read the failure and the last token
        var failure = stream.Failure;

        // Assert: the failure is at the tab, and no token starts at or after it
        Assert.NotNull(failure);
        Assert.Multiple(
            () => Assert.Equal((2, 3), (failure.Position.Line, failure.Position.Column)),
            () => Assert.Equal(TabReason, failure.Message),
            () => Assert.All(stream.Tokens, token => Assert.True(token.Start.Index < failure.Position.Index)),
            () => Assert.Contains(stream.Tokens, token => token.Kind == TokenKind.Value && token.Start.Line == 2));
    }

    /// <summary>
    ///     Validates that an anchor or alias name with a character that PyYAML does not allow, and an empty name, are
    ///     failures at that character.
    /// </summary>
    [Theory]
    [InlineData("- &\u00e9 x\n", 1, 4, "expected alphabetic or numeric character, but found '\u00e9'")]
    [InlineData("- &a.b x\n", 1, 5, "expected alphabetic or numeric character, but found '.'")]
    [InlineData("- *a.b\n", 1, 5, "expected alphabetic or numeric character, but found '.'")]
    [InlineData("a: &:x b\n", 1, 5, "expected alphabetic or numeric character, but found ':'")]
    public void PyYamlStrictness_FindScannerFailure_AnchorName_ReportsTheCharacter(string text, int line, int column, string reason)
    {
        // Arrange: an anchor or alias whose name is not made of letters, digits, hyphens, and underscores

        // Act and assert: the failure is at the character that ends the name
        AssertFailure(text, line, column, reason);
    }

    /// <summary>
    ///     Validates that a malformed <c>%YAML</c> directive, and a directive name that is followed by a tab, are
    ///     failures with the reasons of PyYAML, and that a good directive is not.
    /// </summary>
    [Theory]
    [InlineData("%YAML 1.1#x\n---\n", 1, 10, "expected a digit or ' ', but found '#'")]
    [InlineData("%YAML\t1.2\n---\n", 1, 6, "expected alphabetic or numeric character, but found '\\t'")]
    [InlineData("%FOO\tbar\n---\na\n", 1, 5, "expected alphabetic or numeric character, but found '\\t'")]
    public void PyYamlStrictness_FindScannerFailure_Directive_ReportsTheReasonOfPyYaml(string text, int line, int column, string reason)
    {
        // Arrange: a directive that PyYAML does not read

        // Act and assert: the failure is where the reading stops
        AssertFailure(text, line, column, reason);
    }

    /// <summary>
    ///     Validates that a percent sign and an at sign cannot start a plain scalar of a flow collection (in a block
    ///     collection, and for a backtick anywhere, the reader rejects them itself).
    /// </summary>
    [Theory]
    [InlineData("[%x]\n", 1, 2, '%')]
    [InlineData("[a, @b]\n", 1, 5, '@')]
    [InlineData("[a, %b]\n", 1, 5, '%')]
    public void PyYamlStrictness_FindScannerFailure_ReservedCharacterStartsScalar_ReportsTheCharacter(string text, int line, int column, char character)
    {
        // Arrange: a plain scalar that starts with a reserved character

        // Act and assert: the failure names the character
        AssertFailure(text, line, column, $"found character '{character}' that cannot start any token");
    }

    /// <summary>
    ///     Validates that a reserved character inside a plain scalar, or the percent sign of a directive, is not a
    ///     failure.
    /// </summary>
    [Theory]
    [InlineData("a: b%c\n")]
    [InlineData("a: b @c\n")]
    [InlineData("%FOO bar\n---\na\n")]
    [InlineData("%YAML 1.1\n--- a\n")]
    public void PyYamlStrictness_FindScannerFailure_ReservedCharacterInside_ReportsNothing(string text)
    {
        // Arrange: a text with a reserved character that PyYAML accepts

        // Act and assert: no failure
        Assert.Null(Find(text));
    }

    /// <summary>
    ///     Validates that the content of a block scalar at the top level of a document that starts in column 1 is a
    ///     failure, as PyYAML ends the scalar before it, and that a directive name in that place is checked.
    /// </summary>
    [Theory]
    [InlineData("--- >\nline1\nline2\n", 2, 1)]
    [InlineData("--- |\nfoo\n", 2, 1)]
    [InlineData("--- |\n# c\n  x\n", 3, 3)]
    [InlineData("--- >\n\n\nfoo\n", 4, 1)]
    [InlineData("--- &a1 |\nfoo\n", 2, 1)]
    [InlineData("--- !t1 >\nfoo\n", 2, 1)]
    public void PyYamlStrictness_FindParserFailure_TopLevelBlockScalarNotIndented_ReportsTheFirstLine(string text, int line, int column)
    {
        // Arrange: a block scalar that is the whole document, with content in column 1

        // Act and assert: the failure is at the first line that the scalar does not take
        var failure = Find(text);
        Assert.NotNull(failure);
        Assert.Equal((line, column), (failure.Position.Line, failure.Position.Column));
    }

    /// <summary>
    ///     Validates that a line of a top-level block scalar that PyYAML reads as a directive with a bad name is a
    ///     scanner failure at the end of the name.
    /// </summary>
    [Fact]
    public void PyYamlStrictness_FindScannerFailure_TopLevelBlockScalarLooksLikeDirective_ReportsTheName()
    {
        // Arrange: a literal scalar whose content line is %!PS

        // Act and assert: PyYAML reads %!PS as a directive and stops at the exclamation mark
        AssertFailure("--- |\n%!PS\n", 2, 2, "expected alphabetic or numeric character, but found '!'");
    }

    /// <summary>
    ///     Validates that a top-level block scalar that is indented, has an indentation indicator, is followed by a
    ///     document marker, or is nested, is not a failure.
    /// </summary>
    [Theory]
    [InlineData("--- |\n  ok\n")]
    [InlineData("--- |2\n  ok\n")]
    [InlineData("--- |-2\n  ok\n")]
    [InlineData("--- >2+\n  ok\n")]
    [InlineData("|\n  ok\n")]
    [InlineData("--- |\n--- ab\n")]
    [InlineData("a: |\n  ok\n")]
    public void PyYamlStrictness_FindParserFailure_TopLevelBlockScalarAccepted_ReportsNothing(string text)
    {
        // Arrange: a block scalar that PyYAML reads the same way as the reader does

        // Act and assert: no failure
        Assert.Null(Find(text));
    }

    /// <summary>
    ///     Validates that a document after a document end marker without a start marker, a document end marker with no
    ///     content before it, and a document after a directive without a start marker are failures.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n...\nb: 2\n", 3, 1, "expected '<document start>', but found '<block mapping start>'")]
    [InlineData("---\nscalar\n...\nkey: value\n", 4, 1, "expected '<document start>', but found '<block mapping start>'")]
    [InlineData("a\n...\nb\n", 3, 1, "expected '<document start>', but found '<scalar>'")]
    [InlineData("...\n", 1, 1, "expected the node content, but found '<document end>'")]
    [InlineData("# c\n...\n", 2, 1, "expected the node content, but found '<document end>'")]
    [InlineData("%FOO bar\na\n", 2, 1, "expected '<document start>', but found '<scalar>'")]
    [InlineData("%FOO bar\n", 2, 1, "expected '<document start>', but found '<stream end>'")]
    [InlineData("a\n...\n%FOO bar\n", 4, 1, "expected '<document start>', but found '<stream end>'")]
    public void PyYamlStrictness_FindParserFailure_DocumentMarkerOutOfPlace_ReportsTheMarkerOrContent(string text, int line, int column, string reason)
    {
        // Arrange: a text whose document markers PyYAML does not accept

        // Act and assert: the failure is at the content or the end of the stream that PyYAML meets
        AssertFailure(text, line, column, reason);
    }

    /// <summary>
    ///     Validates that document markers that PyYAML accepts are not failures.
    /// </summary>
    [Theory]
    [InlineData("a\n...\n")]
    [InlineData("a\n...\n---\nb\n")]
    [InlineData("a\n...\n...\n")]
    [InlineData("---\n...\n")]
    [InlineData("a\n---\n...\n")]
    [InlineData("%YAML 1.1\n---\n")]
    [InlineData("%YAML  1.1\n---\n")]
    [InlineData("%YAML 1.1 # c\n---\n")]
    public void PyYamlStrictness_FindParserFailure_DocumentMarkersAccepted_ReportsNothing(string text)
    {
        // Arrange: a text whose document markers are in place

        // Act and assert: no failure
        Assert.Null(Find(text));
    }

    /// <summary>
    ///     Validates that a colon without a key in a block mapping, and a second colon for one key, are failures at the
    ///     colon.
    /// </summary>
    [Theory]
    [InlineData(": a\n", 1, 1)]
    [InlineData("a:\n  : b\n", 2, 3)]
    [InlineData("- : a\n", 1, 3)]
    [InlineData("? : x\n", 1, 3)]
    [InlineData("- ? : x\n", 1, 5)]
    [InlineData("a: b\n: c\n", 2, 1)]
    public void PyYamlStrictness_FindParserFailure_BlockColonWithoutKey_ReportsTheColon(string text, int line, int column)
    {
        // Arrange: a block mapping with a colon that has no key

        // Act and assert: the failure is at the colon
        AssertFailure(text, line, column, BlockEndReason);
    }

    /// <summary>
    ///     Validates that a block mapping with explicit keys, empty explicit keys, and keys that have no value is not a
    ///     failure.
    /// </summary>
    [Theory]
    [InlineData("? a\n: b\n")]
    [InlineData("?\n: b\n")]
    [InlineData("a: 1\n? b\n")]
    [InlineData("a:\n  - b\n  - c\n")]
    [InlineData("? - a\n: - b\n")]
    [InlineData("? a\n? b\n")]
    public void PyYamlStrictness_FindParserFailure_BlockKeysAccepted_ReportsNothing(string text)
    {
        // Arrange: a block mapping that PyYAML reads

        // Act and assert: no failure
        Assert.Null(Find(text));
    }

    /// <summary>
    ///     Validates that a colon in a flow collection that has no key on its line, that starts an entry, or that follows
    ///     a colon is a failure with the reason of PyYAML.
    /// </summary>
    [Theory]
    [InlineData("{\"a\"\n: b}\n", 2, 1, "expected ',' or '}', but got ':'")]
    [InlineData("{ \"a\"\n  :b }\n", 2, 3, "expected ',' or '}', but got ':'")]
    [InlineData("{ \"multi\n  line\": v }\n", 2, 8, "expected ',' or '}', but got ':'")]
    [InlineData("{ multi\n  line: v }\n", 2, 7, "expected ',' or '}', but got ':'")]
    [InlineData("{x: :x}\n", 1, 5, NodeContentReason)]
    [InlineData("[:x]\n", 1, 2, NodeContentReason)]
    [InlineData("[ : x ]\n", 1, 3, NodeContentReason)]
    [InlineData("{ : x }\n", 1, 3, NodeContentReason)]
    [InlineData("{a: b, : c}\n", 1, 8, NodeContentReason)]
    [InlineData("{\"a\"::b}\n", 1, 6, NodeContentReason)]
    [InlineData("[a, :b]\n", 1, 5, NodeContentReason)]
    public void PyYamlStrictness_FindParserFailure_FlowColonWithoutKey_ReportsTheColon(string text, int line, int column, string reason)
    {
        // Arrange: a flow collection with a colon that PyYAML cannot attach to a key

        // Act and assert: the failure is at the colon
        AssertFailure(text, line, column, reason);
    }

    /// <summary>
    ///     Validates that a question mark inside a plain scalar of a flow collection, and one after a colon, are
    ///     failures, and that one that starts an entry is an explicit key.
    /// </summary>
    [Theory]
    [InlineData("[a?b]\n", 1, 3, "expected ',' or ']', but got '?'")]
    [InlineData("[a ?b]\n", 1, 4, "expected ',' or ']', but got '?'")]
    [InlineData("{a?b: c}\n", 1, 3, "expected ',' or '}', but got '?'")]
    [InlineData("{a: ?b}\n", 1, 5, "expected the node content, but found '?'")]
    public void PyYamlStrictness_FindParserFailure_FlowQuestionMark_ReportsTheQuestionMark(string text, int line, int column, string reason)
    {
        // Arrange: a flow collection with a question mark that PyYAML reads as a key indicator

        // Act and assert: the failure is at the question mark
        AssertFailure(text, line, column, reason);
    }

    /// <summary>
    ///     Validates that a second node in one entry of a flow collection, and a tag that ends with a comma, are
    ///     failures with the reason of PyYAML.
    /// </summary>
    [Theory]
    [InlineData("{a: [d, e] f}\n", 1, 12, "expected ',' or '}', but got '<scalar>'")]
    [InlineData("[!!str,\nfoo: bar\n]\n", 2, 4, "expected ',' or ']', but got ':'")]
    [InlineData("{ foo : !!str,\n  !!str : bar,\n}\n", 2, 3, "expected ',' or '}', but got '<tag>'")]
    public void PyYamlStrictness_FindParserFailure_FlowEntryNodes_ReportsTheSecondNode(string text, int line, int column, string reason)
    {
        // Arrange: a flow collection whose entry does not end where the reader thinks it does

        // Act and assert: the failure is where PyYAML expects a comma or the closing character
        AssertFailure(text, line, column, reason);
    }

    /// <summary>
    ///     Validates that a second key on the line of an anchor whose name ends with a colon is a failure, as PyYAML ends
    ///     the name before the colon.
    /// </summary>
    [Theory]
    [InlineData("- &a: key: v\n", 1, 10)]
    [InlineData("&a: key: &a value\n", 1, 8)]
    public void PyYamlStrictness_FindParserFailure_AnchorEndsWithColon_ReportsTheSecondKey(string text, int line, int column)
    {
        // Arrange: an anchor name that the reader ends after the colon

        // Act and assert: the second key is a mapping value where none is allowed
        AssertFailure(text, line, column, "mapping values are not allowed here");
    }

    /// <summary>
    ///     Validates that flow collections, explicit keys, and anchors that PyYAML reads are not failures.
    /// </summary>
    [Theory]
    [InlineData("{a: b}\n")]
    [InlineData("{a: b, c: d}\n")]
    [InlineData("{a, b}\n")]
    [InlineData("{a: , b}\n")]
    [InlineData("[a: b]\n")]
    [InlineData("[a, b: c]\n")]
    [InlineData("{\"a\":b}\n")]
    [InlineData("{\"a\": b}\n")]
    [InlineData("{ ? a : b }\n")]
    [InlineData("{? a}\n")]
    [InlineData("{? a, b: c}\n")]
    [InlineData("{a::b}\n")]
    [InlineData("[?x]\n")]
    [InlineData("{?foo: 1}\n")]
    [InlineData("[a, ?x]\n")]
    [InlineData("[a, ? b]\n")]
    [InlineData("[[a], [b]: c]\n")]
    [InlineData("{[a, b]: c}\n")]
    [InlineData("[a b]\n")]
    [InlineData("[a: b, c: d]\n")]
    [InlineData("[&a b, *a]\n")]
    [InlineData("[!!str a, !!int 1]\n")]
    [InlineData("[!!str a: b]\n")]
    [InlineData("[&a a: b]\n")]
    [InlineData("[&a ,b]\n")]
    [InlineData("[&a, b]\n")]
    [InlineData("&a: b\n")]
    [InlineData("&a:b c\n")]
    [InlineData("- &a b\n- *a\n")]
    [InlineData("- &a-b_c1 x\n")]
    [InlineData("- &a?b x\n")]
    [InlineData("a: {b: [c, {d: e}]}\n")]
    [InlineData("[]\n")]
    [InlineData("{}\n")]
    [InlineData("[a,]\n")]
    [InlineData("{a: b,}\n")]
    public void PyYamlStrictness_FindParserFailure_FlowCollectionsAccepted_ReportsNothing(string text)
    {
        // Arrange: a text that PyYAML reads without error

        // Act and assert: no failure
        Assert.Null(Find(text));
    }

    /// <summary>
    ///     Validates that the column of a failure counts code points and that the failure of an empty text is none.
    /// </summary>
    [Fact]
    public void PyYamlStrictness_FindScannerFailure_AfterSupplementaryCharacter_CountsCodePoints()
    {
        // Arrange: a key with a character outside the Basic Multilingual Plane, then a value after a tab
        const string text = "\U0001F600: a\tb\n";

        // Act and assert: the tab is in column 5, as the code points are counted
        AssertFailure(text, 1, 5, TabReason);
        Assert.Null(Find(string.Empty));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void PyYamlStrictness_FindFailure_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a document

        // Act and assert: every method rejects a null argument
        var document = SourceDocument.Create("a: 1\n");
        Assert.Throws<ArgumentNullException>(() => PyYamlStrictness.FindParserFailure(null!));
        Assert.Throws<ArgumentNullException>(() => PyYamlStrictness.FindScannerFailure(null!, [], []));
        Assert.Throws<ArgumentNullException>(() => PyYamlStrictness.FindScannerFailure(document, null!, []));
        Assert.Throws<ArgumentNullException>(() => PyYamlStrictness.FindScannerFailure(document, [], null!));
    }
}
