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
///     Unit tests for <see cref="ParsedEvents"/>, which reads the events of a text once, as YAML 1.2, and keeps the few
///     rules of the reader that the library used before SharpYaml that cost a pass over the events.
/// </summary>
/// <remarks>
///     Each test reads a small text and checks whether it is accepted. The layouts that YAML 1.2 does not allow, and
///     that the readers of YAML 1.1 (libyaml, PyYAML) accept, are failures: there is no second attempt on a changed copy
///     of the text.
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
    ///     Validates that a text that YAML 1.2 allows is read to its end, with every mark at its place in the text.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_WellFormedText_IsReadWithMarksOfTheText()
    {
        // Arrange: a flow sequence whose lines are indented more than their block
        const string text = "key: [\n  1,\n  2\n  ]\nnext: x\n";

        // Act: parse it
        var parsed = ParsedEvents.Read(text);
        var scalars = Scalars(parsed);

        // Assert: no failure, and every scalar is at its place in the text
        Assert.Null(parsed.Failure);
        Assert.Equal(["key", "1", "2", "next", "x"], scalars.Select(s => s.Value));
        Assert.Equal([(0, 0), (1, 2), (2, 2), (4, 0), (4, 6)], scalars.Select(s => (s.Start.Line, s.Start.Column)));
        Assert.All(scalars, s => Assert.Equal(text.IndexOf(s.Value, s.Start.Index, StringComparison.Ordinal), s.Start.Index));
        Assert.Throws<ArgumentNullException>(() => ParsedEvents.Read(null!));
    }

    /// <summary>
    ///     Validates that the content of a flow collection at the indentation of its block (a closing indicator, a quoted
    ///     scalar, or a plain scalar that starts or continues a line) is a failure, with the reason of the reader, because
    ///     YAML 1.2 requires the lines of a flow collection to be indented more than their block.
    /// </summary>
    [Theory]
    [InlineData("key: [\n  1,\n  2\n]\nnext: x\n")]
    [InlineData("key: [ &x a,\n\"b\",\n  c\n  ]\n")]
    [InlineData("key: [ &x a,\n'b',\n  c\n  ]\n")]
    [InlineData("key: [ a,\n!!str b,\n  c\n  ]\n")]
    [InlineData("key: {\n  a: 1\n}\n")]
    [InlineData("key: [ &x a,\nb\n  ]\n")]
    [InlineData("key: [ a\nb ]\n")]
    [InlineData("key: [ a b\nc d ]\n")]
    public void ParsedEvents_Read_FlowContentAtBlockIndent_IsAFailure(string text)
    {
        // Act: parse it
        var parsed = ParsedEvents.Read(text);

        // Assert: the failure of the reader, with its reason
        var failure = Assert.IsAssignableFrom<YamlException>(parsed.Failure);
        Assert.Equal(ParsedEvents.FlowIndentReason, failure.Reason);
    }

    /// <summary>
    ///     Validates that a quoted scalar whose continuation line is not indented is a failure, with the reason that the
    ///     syntax check words in its own way, at the start of the continuation or of the scalar.
    /// </summary>
    [Theory]
    [InlineData("a: \"x\ny\"\n")]
    [InlineData("a: 'x\ny'\nb: 1\n")]
    public void ParsedEvents_Read_QuotedContinuationNotIndented_IsAFailure(string text)
    {
        // Act: parse it
        var parsed = ParsedEvents.Read(text);

        // Assert: the reason of the reader
        var failure = Assert.IsAssignableFrom<YamlException>(parsed.Failure);
        Assert.Equal(ParsedEvents.QuotedIndentReason, failure.Reason);
    }

    /// <summary>
    ///     Validates that a comment glued to a token is a failure, because YAML 1.2 requires white space before a
    ///     comment.
    /// </summary>
    [Theory]
    [InlineData("a: {b: 1}# c\nd: 2\n")]
    [InlineData("a: 'b'# c\nd: 2\n")]
    [InlineData("a: [b]# c\nd: 2\n")]
    [InlineData("a: \"b\"# c\nd: 2\n")]
    public void ParsedEvents_Read_CommentGluedToToken_IsAFailure(string text) =>
        Assert.IsAssignableFrom<YamlException>(ParsedEvents.Read(text).Failure);

    /// <summary>
    ///     Validates that the characters of tags that YAML 1.2 does not allow are failures, and that a tag without them is
    ///     not.
    /// </summary>
    [Theory]
    [InlineData("a: !!m,ap x\n", true)]
    [InlineData("a: !a[ x\n", true)]
    [InlineData("a: !!!map x\n", true)]
    [InlineData("a: !! x\n", true)]
    [InlineData("a: !!map x\n", false)]
    [InlineData("a: !local x\n", false)]
    public void ParsedEvents_Read_TagCharactersOfYaml11_AreFailures(string text, bool failure) =>
        Assert.Equal(failure, ParsedEvents.Read(text).Failure is not null);

    /// <summary>
    ///     Validates that text that has nothing to do with the layout keeps the failure of the reader and the events
    ///     before it.
    /// </summary>
    [Fact]
    public void ParsedEvents_Read_ErrorInTheText_KeepsTheFailureAndTheEventsBefore()
    {
        // Arrange: a key that is followed by a second colon
        const string text = "a: b: c\n";

        // Act: parse it
        var parsed = ParsedEvents.Read(text);

        // Assert: the failure, and the events before it
        Assert.IsAssignableFrom<YamlException>(parsed.Failure);
        Assert.NotEmpty(parsed.Events);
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
}
