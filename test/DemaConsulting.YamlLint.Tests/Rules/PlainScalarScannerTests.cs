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
///     Unit tests for <see cref="PlainScalarScanner"/>, <see cref="PlainScalar"/>, <see cref="ValueEdit"/>, and
///     <see cref="ValueFinding"/>.
/// </summary>
public class PlainScalarScannerTests
{
    /// <summary>
    ///     Scans a text.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <returns>The plain scalars.</returns>
    private static IReadOnlyList<PlainScalar> Scan(string text) => PlainScalarScanner.Scan(SourceDocument.Create(text));

    /// <summary>
    ///     Validates that the plain scalars of block and flow collections are returned in document order, with
    ///     their text and exact extent.
    /// </summary>
    [Fact]
    public void PlainScalarScanner_Scan_PlainScalars_ReturnsTextAndExtent()
    {
        // Arrange: plain scalars as keys and values, in a flow sequence, and with spaces inside
        var text = Yaml.Lines("a: yes", "b: [1, x y]");

        // Act: scan
        var scalars = Scan(text);

        // Assert: five scalars with their text and where they start and end
        Assert.Equal(["a", "yes", "b", "1", "x y"], scalars.Select(s => s.Text));
        Assert.Equal(
            [(1, 1, 1, 2), (1, 4, 1, 7), (2, 1, 2, 2), (2, 5, 2, 6), (2, 8, 2, 11)],
            scalars.Select(s => (s.Token.Start.Line, s.Token.Start.Column, s.Token.End.Line, s.Token.End.Column)));
        Assert.All(scalars, s => Assert.Equal(s.Text, text[s.Token.Start.Index..s.Token.End.Index]));
    }

    /// <summary>
    ///     Validates that quoted and block scalars are not returned.
    /// </summary>
    [Fact]
    public void PlainScalarScanner_Scan_QuotedAndBlockScalars_AreNotReturned()
    {
        // Arrange: single quoted, double quoted, literal, and folded scalars
        var text = Yaml.Lines("- 'a'", "- \"b\"", "---", "c: |", "  d", "e: >", "  f");

        // Act: scan
        var scalars = Scan(text);

        // Assert: only the plain keys are returned
        Assert.Equal(["c", "e"], scalars.Select(s => s.Text));
    }

    /// <summary>
    ///     Validates that a scalar is marked when a tag stands before it and not when an anchor does.
    /// </summary>
    [Fact]
    public void PlainScalarScanner_Scan_TagBeforeScalar_SetsFollowsTag()
    {
        // Arrange: a plain scalar, one after a tag, one after a non-specific tag, one after an anchor, and one after
        // an anchor and a tag, and one after a tag and an anchor
        var text = Yaml.Lines("- a", "- !!str b", "- ! c", "- &x d", "- &y !!str e", "- !!str &z f", "- !!bool &w g");

        // Act: scan
        var scalars = Scan(text);

        // Assert: the scalars after a tag, with or without an anchor in either order, are marked
        Assert.Equal(
            [("a", false), ("b", true), ("c", true), ("d", false), ("e", true), ("f", true), ("g", true)],
            scalars.Select(s => (s.Text, s.FollowsTag)));
    }

    /// <summary>
    ///     Validates that a scalar is marked as a key when the key indicator stands directly before it.
    /// </summary>
    [Fact]
    public void PlainScalarScanner_Scan_KeyIndicator_SetsIsKey()
    {
        // Arrange: simple keys in a block and a flow mapping, an explicit key, a value, and a key after an anchor
        var text = Yaml.Lines("a: b", "---", "{c: d}", "---", "? e", ": f", "---", "&x g: h");

        // Act: scan
        var scalars = Scan(text);

        // Assert: only the keys that have the key indicator directly before them are marked
        Assert.Equal(
            [("a", true), ("b", false), ("c", true), ("d", false), ("e", true), ("f", false), ("g", false), ("h", false)],
            scalars.Select(s => (s.Text, s.IsKey)));
    }

    /// <summary>
    ///     Validates that the version directive for YAML 1.2 marks the scalars of the document, that another version
    ///     and other directives do not, and that the mark ends at a document end marker but not at a document start
    ///     marker.
    /// </summary>
    [Fact]
    public void PlainScalarScanner_Scan_VersionDirective_SetsIsYaml12UntilDocumentEnd()
    {
        // Arrange: a document declared as YAML 1.2, a second document of the stream, an end marker, a document
        // without directive, a document declared as YAML 1.1, and one with a tag directive
        var text = Yaml.Lines(
            "%YAML 1.2",
            "---",
            "a",
            "---",
            "b",
            "...",
            "c",
            "...",
            "%YAML 1.1",
            "---",
            "d",
            "...",
            "%YAML 1.2",
            "---",
            "e",
            "...",
            "%TAG ! tag:example.com,2000:",
            "---",
            "f");

        // Act: scan
        var scalars = Scan(text);

        // Assert: the declaration holds for the second document and ends at the end marker
        Assert.Equal(
            [("a", true), ("b", true), ("c", false), ("d", false), ("e", true), ("f", false)],
            scalars.Select(s => (s.Text, s.IsYaml12)));
    }

    /// <summary>
    ///     Validates that a plain scalar of several lines has a line break in its text.
    /// </summary>
    [Fact]
    public void PlainScalarScanner_Scan_MultiLineScalar_TextHasLineBreak()
    {
        // Arrange: a plain scalar that continues on the next line
        var text = Yaml.Lines("a: b", "  c");

        // Act: scan
        var scalars = Scan(text);

        // Assert: the key and one scalar that spans both lines
        Assert.Equal(2, scalars.Count);
        Assert.Contains('\n', scalars[1].Text);
        Assert.Equal((1, 4, 2, 4), (scalars[1].Token.Start.Line, scalars[1].Token.Start.Column, scalars[1].Token.End.Line, scalars[1].Token.End.Column));
    }

    /// <summary>
    ///     Validates that the colon that the YAML scanner reads as the last character of a plain key before the closing
    ///     brace or bracket of a flow collection is not part of the scalar.
    /// </summary>
    [Fact]
    public void PlainScalarScanner_Scan_KeyBeforeClosingBracket_ExcludesColon()
    {
        // Arrange: keys with a colon directly before a closing brace and bracket, and scalars that keep their colon
        var text = Yaml.Lines("{a:}", "---", "{b: 1, c:}", "---", "[d:]", "---", "{e:f}", "---", "{g::}");

        // Act: scan
        var scalars = Scan(text);

        // Assert: the colon is left to the value indicator, and the extent ends before it
        Assert.Equal(["a", "b", "1", "c", "d", "e:f", "g:"], scalars.Select(s => s.Text));
        Assert.Equal(
            [(1, 2, 1, 3), (3, 2, 3, 3), (3, 5, 3, 6), (3, 8, 3, 9), (5, 2, 5, 3), (7, 2, 7, 5), (9, 2, 9, 4)],
            scalars.Select(s => (s.Token.Start.Line, s.Token.Start.Column, s.Token.End.Line, s.Token.End.Column)));
        Assert.All(scalars, s => Assert.Equal(s.Text, text[s.Token.Start.Index..s.Token.End.Index]));
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same scalars as line feed endings, apart from
    ///     the line breaks inside scalars.
    /// </summary>
    [Fact]
    public void PlainScalarScanner_Scan_CrlfAndLf_GiveSamePositions()
    {
        // Arrange: the same lines with both endings
        string[] lines = ["a: b", "c: [d, e]"];

        // Act: scan both
        var lf = Scan(Yaml.Lines(lines));
        var crlf = Scan(Yaml.LinesCrlf(lines));

        // Assert: the same text and the same lines and columns
        Assert.Equal(lf.Select(s => s.Text), crlf.Select(s => s.Text));
        Assert.Equal(
            lf.Select(s => (s.Token.Start.Line, s.Token.Start.Column)),
            crlf.Select(s => (s.Token.Start.Line, s.Token.Start.Column)));
    }

    /// <summary>
    ///     Validates that an empty text, and a text without scalars, gives no scalar.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("# a\n")]
    [InlineData("---\n...\n")]
    [InlineData("[]\n")]
    public void PlainScalarScanner_Scan_NoScalars_ReturnsEmpty(string text)
    {
        // Arrange: a text without a plain scalar

        // Act: scan
        var scalars = Scan(text);

        // Assert: nothing is returned
        Assert.Empty(scalars);
    }

    /// <summary>
    ///     Validates that a syntax error leaves the scalars before the error and that a failure before any token was
    ///     settled gives none.
    /// </summary>
    [Fact]
    public void PlainScalarScanner_Scan_SyntaxError_ReturnsOnlySettledScalars()
    {
        // Arrange: a text with a scalar before an unclosed quoted scalar, and a text that fails at the start
        var failing = Yaml.Lines("a: b", "c: 'x");
        var early = Yaml.Lines("'x");
        Assert.NotNull(SourceDocument.Create(failing).Tokens.Failure);
        Assert.NotNull(SourceDocument.Create(early).Tokens.Failure);

        // Act: scan both
        var failingScalars = Scan(failing);
        var earlyScalars = Scan(early);

        // Assert: the scalars of the first line are returned, and none for the early failure
        Assert.Equal(["a", "b"], failingScalars.Select(s => s.Text));
        Assert.Empty(earlyScalars);
    }

    /// <summary>
    ///     Validates that the returned list cannot be changed by casting it.
    /// </summary>
    [Fact]
    public void PlainScalarScanner_Scan_Result_IsReadOnly()
    {
        // Arrange: a text with a scalar

        // Act: scan and treat the result as a mutable list
        var scalars = Scan(Yaml.Lines("a: b"));

        // Assert: the list refuses changes
        Assert.True(((IList<PlainScalar>)scalars).IsReadOnly);
    }

    /// <summary>
    ///     Validates that a null document is rejected.
    /// </summary>
    [Fact]
    public void PlainScalarScanner_Scan_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: no document

        // Act and assert: the call throws and names the parameter
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => PlainScalarScanner.Scan(null!)).ParamName);
    }

    /// <summary>
    ///     Validates that an edit and a finding with an edit compare by their values.
    /// </summary>
    [Fact]
    public void ValueEdit_Equality_ComparesSpanAndReplacement()
    {
        // Arrange: two equal edits, one with another replacement, and findings that carry them
        var edit = new ValueEdit(3, 6, "true");
        var same = new ValueEdit(3, 6, "true");
        var other = new ValueEdit(3, 6, "false");
        var finding = new RuleFinding(1, 4, "message");

        // Act and assert: equal values are equal, and a finding without an edit differs from one with it
        Assert.Equal(edit, same);
        Assert.NotEqual(edit, other);
        Assert.Equal(new ValueFinding(finding, edit), new ValueFinding(finding, same));
        Assert.NotEqual(new ValueFinding(finding, edit), new ValueFinding(finding, null));
    }
}
