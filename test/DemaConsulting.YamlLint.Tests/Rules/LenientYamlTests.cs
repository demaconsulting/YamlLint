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
using SharpYaml;
using SharpYaml.Events;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="ParsedEvents"/> and <see cref="RelaxedText"/>, the layer that lets the strict reader of
///     SharpYaml accept the layouts that PyYAML, and the reader that the library used before, accept.
/// </summary>
/// <remarks>
///     Each test reads a small text and checks whether it is accepted, which layouts stay errors, and that every mark
///     that the parser reports maps back to the position in the text that was given.
/// </remarks>
public class LenientYamlTests
{
    /// <summary>
    ///     Gets the scalar events of a parse.
    /// </summary>
    /// <param name="parsed">The parse.</param>
    /// <returns>The scalars in stream order.</returns>
    private static List<Scalar> Scalars(ParsedEvents parsed) => [.. parsed.Events.OfType<Scalar>()];

    /// <summary>
    ///     Validates that a closing bracket at the indentation of its block is accepted and that every mark maps back
    ///     to the text that was given.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_FlowClosingBracketAtBlockIndent_IsAcceptedWithMarksMappedBack()
    {
        // Arrange: a flow sequence whose closing bracket is at column 0, which SharpYaml rejects
        const string text = "key: [\n  1,\n  2\n]\nnext: x\n";

        // Act: parse it
        var parsed = ParsedEvents.Read(text);
        var scalars = Scalars(parsed);

        // Assert: accepted through a relaxed copy, and every scalar is at its place in the original text
        Assert.Null(parsed.Failure);
        Assert.True(parsed.Relaxed.IsRelaxed);
        Assert.Equal(["key", "1", "2", "next", "x"], scalars.Select(s => s.Value));
        var starts = scalars.Select(s => parsed.Relaxed.ToOriginal(s.Start)).ToList();
        Assert.Equal([(0, 0), (1, 2), (2, 2), (4, 0), (4, 6)], starts.Select(m => (m.Line, m.Column)));
        Assert.All(starts, m => Assert.Equal(text.IndexOf(scalars[starts.IndexOf(m)].Value, m.Index, StringComparison.Ordinal), m.Index));
    }

    /// <summary>
    ///     Validates that the content of a flow collection that starts with a quoted scalar, an alias, an anchor, a tag, or
    ///     a comma at the indentation of its block is accepted.
    /// </summary>
    [Theory]
    [InlineData("key: [ &x a,\n\"b\",\n  c\n  ]\n")]
    [InlineData("key: [ &x a,\n'b',\n  c\n  ]\n")]
    [InlineData("key: [ &x a,\n*x,\n  c\n  ]\n")]
    [InlineData("key: [ a,\n&y b,\n  c\n  ]\n")]
    [InlineData("key: [ a,\n!!str b,\n  c\n  ]\n")]
    [InlineData("key: [ a\n, b\n  ]\n")]
    [InlineData("key: {\n  a: 1\n}\n")]
    public void ParsedEvents_Read_FlowContentAtBlockIndent_IsAccepted(string text)
    {
        // Act: parse it
        var parsed = ParsedEvents.Read(text);

        // Assert: accepted, with the relaxed copy
        Assert.Null(parsed.Failure);
        Assert.True(parsed.Relaxed.IsRelaxed);
    }

    /// <summary>
    ///     Validates that a plain scalar of a flow collection at the indentation of its block stays an error, because the
    ///     readers that yamllint is compared with reject it too.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_FlowPlainScalarAtBlockIndent_StaysAnError()
    {
        // Arrange: a plain scalar on a line that is not indented more than the block
        const string text = "key: [ &x a,\nb\n  ]\n";

        // Act: parse it
        var parsed = ParsedEvents.Read(text);

        // Assert: the failure of the reader is kept, with its reason
        var failure = Assert.IsAssignableFrom<YamlException>(parsed.Failure);
        Assert.Equal(RelaxedText.FlowIndentReason, failure.Reason);
    }

    /// <summary>
    ///     Validates that a single-quoted scalar whose continuation line is not indented is accepted, and keeps its folded
    ///     value.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_SingleQuotedContinuationNotIndented_IsAccepted()
    {
        // Arrange: a single-quoted scalar that continues at column 0
        const string text = "a: 'x\ny'\nb: 1\n";

        // Act: parse it
        var parsed = ParsedEvents.Read(text);

        // Assert: accepted, with the folded value, and the next key where it is written
        Assert.Null(parsed.Failure);
        var scalars = Scalars(parsed);
        Assert.Equal(["a", "x y", "b", "1"], scalars.Select(s => s.Value));
        Assert.Equal((2, 0), (parsed.Relaxed.ToOriginal(scalars[2].Start).Line, parsed.Relaxed.ToOriginal(scalars[2].Start).Column));
    }

    /// <summary>
    ///     Validates that a double-quoted scalar whose continuation line is not indented stays an error, which is the
    ///     reason that the syntax check words in its own way.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_DoubleQuotedContinuationNotIndented_StaysAnError()
    {
        // Arrange: a double-quoted scalar that continues at column 0
        const string text = "a: \"x\ny\"\n";

        // Act: parse it
        var parsed = ParsedEvents.Read(text);

        // Assert: the reason of the reader, at the start of the scalar
        var failure = Assert.IsAssignableFrom<YamlException>(parsed.Failure);
        Assert.Equal(RelaxedText.QuotedIndentReason, failure.Reason);
        Assert.Equal(3, parsed.Relaxed.ToOriginal(failure.Start.Index));
    }

    /// <summary>
    ///     Validates that a double-quoted continuation line that is indented with a tab is accepted, because a tab counts
    ///     as a column for the readers that yamllint is compared with.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_DoubleQuotedContinuationIndentedWithTab_IsAccepted()
    {
        // Arrange: a double-quoted scalar of a top-level key whose continuation line starts with a tab
        const string text = "a: \"x\n\ty\"\n";

        // Act: parse it
        var parsed = ParsedEvents.Read(text);

        // Assert: accepted with the folded value
        Assert.Null(parsed.Failure);
        Assert.Equal(["a", "x y"], Scalars(parsed).Select(s => s.Value));
    }

    /// <summary>
    ///     Validates that a comment glued to the closing brace of a flow mapping or to a single-quoted scalar is accepted,
    ///     and one glued to anything else stays an error.
    /// </summary>
    [Theory]
    [InlineData("a: {b: 1}# c\nd: 2\n", true)]
    [InlineData("a: 'b'# c\nd: 2\n", true)]
    [InlineData("a: [b]# c\nd: 2\n", false)]
    [InlineData("a: \"b\"# c\nd: 2\n", false)]
    public void ParsedEvents_Read_CommentGluedToToken_IsAcceptedOnlyAfterBraceAndSingleQuote(string text, bool accepted)
    {
        // Act: parse it
        var parsed = ParsedEvents.Read(text);

        // Assert: accepted, or the failure of the reader with the reason for the comment
        if (accepted)
        {
            Assert.Null(parsed.Failure);
        }
        else
        {
            Assert.Equal(RelaxedText.GluedCommentReason, Assert.IsAssignableFrom<YamlException>(parsed.Failure).Reason);
        }
    }

    /// <summary>
    ///     Validates that an alias that is a key and is followed directly by its colon is read as the alias and a colon,
    ///     as PyYAML does.
    /// </summary>
    [Theory]
    [InlineData("x: &a 1\n*a: 2\nz: 3\n")]
    [InlineData("x: &a 1\n*a: {b: 1}\nz: 3\n")]
    [InlineData("x: &a 1\n*a:\n  b: 1\n")]
    public void ParsedEvents_Read_AliasKeyWithColonAtOnce_IsAcceptedAsAliasAndColon(string text)
    {
        // Act: parse it
        var parsed = ParsedEvents.Read(text);

        // Assert: accepted, and the alias is named without the colon
        Assert.Null(parsed.Failure);
        Assert.Equal("a", Assert.Single(parsed.Events.OfType<AnchorAlias>()).Value);
    }

    /// <summary>
    ///     Validates that text that no relaxation cures keeps the failure of the reader, and that the copy is then not
    ///     relaxed.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_ErrorThatNoSpaceCures_KeepsTheFailure()
    {
        // Arrange: a key that is followed by a second colon where no alias is
        const string text = "a: b: c\n";

        // Act: parse it
        var parsed = ParsedEvents.Read(text);

        // Assert: the failure, no relaxed copy, and the events before the failure
        Assert.IsAssignableFrom<YamlException>(parsed.Failure);
        Assert.False(parsed.Relaxed.IsRelaxed);
        Assert.NotEmpty(parsed.Events);
    }

    /// <summary>
    ///     Validates that a text that the reader accepts is not copied.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_WellFormedText_IsNotRelaxed()
    {
        // Act: parse a text without a problem
        var parsed = ParsedEvents.Read("a: 1\nb: [x, y]\n");

        // Assert: no failure and every mark maps to itself
        Assert.Null(parsed.Failure);
        Assert.False(parsed.Relaxed.IsRelaxed);
        Assert.Equal(7, parsed.Relaxed.ToOriginal(7));
    }

    /// <summary>
    ///     Validates that a verbatim tag that is not a URI is a failure without a position, and that a local tag is not.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_Tags_RejectGlobalTagsThatAreNotUris()
    {
        // Act: parse a global tag that is not a URI, and a local tag with colons
        var bad = ParsedEvents.Read("- !<$:?> foo\n");
        var local = ParsedEvents.Read("- !Rain::Embed bar\n");

        // Assert: the first fails with the words of the former reader, the second is read
        var failure = Assert.IsType<InvalidOperationException>(bad.Failure);
        Assert.Equal(ParsedEvents.InvalidTagMessage, failure.Message);
        Assert.Null(local.Failure);
        Assert.True(ParsedEvents.IsValidTag("tag:yaml.org,2002:str"));
        Assert.True(ParsedEvents.IsValidTag("!local"));
        Assert.True(ParsedEvents.IsValidTag(string.Empty));
        Assert.False(ParsedEvents.IsValidTag("$:?"));
    }

    /// <summary>
    ///     Validates that the nesting limit is 1,000 levels: a document at the limit is read, and a deeper one fails
    ///     with a positioned exception.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_NestingBeyondTheLimit_FailsWithAYamlException()
    {
        // Arrange: a flow sequence nested at the limit, and one level deeper
        var atLimit = "a: " + new string('[', TokenFailure.MaxNestingDepth - 1) + new string(']', TokenFailure.MaxNestingDepth - 1) + "\n";
        var beyond = "a: " + new string('[', TokenFailure.MaxNestingDepth + 1) + new string(']', TokenFailure.MaxNestingDepth + 1) + "\n";

        // Act: parse both
        var accepted = ParsedEvents.Read(atLimit);
        var refused = ParsedEvents.Read(beyond);

        // Assert: the first is read to its end, the second is a YAML exception
        Assert.Null(accepted.Failure);
        Assert.IsAssignableFrom<YamlException>(refused.Failure);
    }

    /// <summary>
    ///     Validates that the errors that the relaxation can cure are told from the others by their reason.
    /// </summary>
    [Fact]
    public void RelaxedText_IsCurableError_TellsTheCurableReasonsFromTheOthers()
    {
        // Arrange: the error for a double-quoted continuation that stays an error (its reason is a curable one), and
        // an error that has nothing to do with the layout
        var indentation = Assert.IsAssignableFrom<YamlException>(ParsedEvents.Read("a: \"x\ny\"\n").Failure);
        var other = Assert.IsAssignableFrom<YamlException>(ParsedEvents.Read("a: b: c\n").Failure);

        // Act and Assert: the first is curable by its reason, the second is not
        Assert.True(RelaxedText.IsCurableError(indentation));
        Assert.False(RelaxedText.IsCurableError(other));
    }

    /// <summary>
    ///     Validates that the copy that is not relaxed maps every offset to itself, and that a null text is refused.
    /// </summary>
    [Fact]
    public void RelaxedText_None_MapsEveryOffsetToItself()
    {
        // Act: make the copy of a text to which nothing was added
        var none = RelaxedText.None("abc\ndef\n");

        // Assert: nothing was added, and offsets and marks are the same
        Assert.False(none.IsRelaxed);
        Assert.Equal("abc\ndef\n", none.Text);
        Assert.Equal(5, none.ToOriginal(5));
        Assert.Throws<ArgumentNullException>(() => RelaxedText.None(null!));
        Assert.Throws<ArgumentNullException>(() => RelaxedText.Create(null!));
        Assert.Throws<ArgumentNullException>(() => ParsedEvents.Read(null!));
    }
}
