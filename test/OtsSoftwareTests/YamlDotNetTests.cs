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

using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;
using Comment = YamlDotNet.Core.Tokens.Comment;
using Token = YamlDotNet.Core.Tokens.Token;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests of the YamlDotNet OTS package: they pin the parser, scanner, and node-model behavior
///     that YamlLint relies on to load configuration, report syntax errors, and find directive comments,
///     including the places where the library does less than YamlLint needs (duplicate keys, undefined
///     aliases) and where it fails in unexpected ways (exceptions without a position).
/// </summary>
public class YamlDotNetTests
{
    /// <summary>
    ///     The byte order mark character (code point 65279) as a string.
    /// </summary>
    private static readonly string ByteOrderMark = char.ConvertFromUtf32(65279);

    /// <summary>
    ///     Reads every event of a YAML text with the parser.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>The events in stream order.</returns>
    private static List<ParsingEvent> ReadEvents(string yaml)
    {
        var parser = new Parser(new StringReader(yaml));
        var events = new List<ParsingEvent>();
        while (parser.MoveNext())
        {
            events.Add(parser.Current!);
        }

        return events;
    }

    /// <summary>
    ///     Selects the scalar events of a YAML text.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>The scalars in stream order.</returns>
    private static List<Scalar> ReadScalars(string yaml) => [.. ReadEvents(yaml).OfType<Scalar>()];

    /// <summary>
    ///     Reads every token of a YAML text with a scanner that reports comments, keeping the tokens read
    ///     before a failure.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="failure">Receives the exception that stopped the scanner, or null.</param>
    /// <returns>The tokens read in stream order.</returns>
    private static List<Token> ReadTokens(string yaml, out Exception? failure)
    {
        var scanner = new Scanner(new StringReader(yaml), skipComments: false);
        var tokens = new List<Token>();
        failure = null;
        try
        {
            while (scanner.MoveNext())
            {
                tokens.Add(scanner.Current!);
            }
        }
        catch (Exception ex) when (ex is YamlException or InvalidOperationException)
        {
            failure = ex;
        }

        return tokens;
    }

    /// <summary>
    ///     Loads a YAML text into the node model and returns the root mapping.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>The root mapping node of the first document.</returns>
    private static YamlMappingNode LoadRootMapping(string yaml)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(yaml));
        return Assert.IsType<YamlMappingNode>(stream.Documents[0].RootNode);
    }

    /// <summary>
    ///     Validates that keys and values of a block mapping carry 1-based line and column positions.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_BlockMapping_ReportsKeysAndValuesWithOneBasedPositions()
    {
        // Arrange: a two-entry block mapping
        const string yaml = "line-length: 100\nwrap: fill\n";

        // Act: read the scalars
        var scalars = ReadScalars(yaml);

        // Assert: key and value starts are 1-based and the end follows the last character
        Assert.Equal(["line-length", "100", "wrap", "fill"], scalars.Select(s => s.Value));
        Assert.Equal(
            [(1, 1), (1, 14), (2, 1), (2, 7)],
            scalars.Select(s => ((int)s.Start.Line, (int)s.Start.Column)));
        Assert.Equal((1, 12), ((int)scalars[0].End.Line, (int)scalars[0].End.Column));
    }

    /// <summary>
    ///     Validates that the ordinary tokens of the scanner carry 1-based line and column positions.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_BlockMapping_ReportsTokenPositions()
    {
        // Arrange: a two-entry block mapping
        const string yaml = "line-length: 100\nwrap: fill\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var scalars = tokens.OfType<YamlDotNet.Core.Tokens.Scalar>().ToList();
        var values = tokens.OfType<YamlDotNet.Core.Tokens.Value>().ToList();

        // Assert: the scalar and value-indicator tokens start at 1-based positions, and the end follows the text
        Assert.Null(failure);
        Assert.Equal(["line-length", "100", "wrap", "fill"], scalars.Select(s => s.Value));
        Assert.Equal(
            [(1, 1), (1, 14), (2, 1), (2, 7)],
            scalars.Select(s => ((int)s.Start.Line, (int)s.Start.Column)));
        Assert.Equal((1, 12), ((int)scalars[0].End.Line, (int)scalars[0].End.Column));
        Assert.Equal([(1, 12), (2, 5)], values.Select(v => ((int)v.Start.Line, (int)v.Start.Column)));
    }

    /// <summary>
    ///     Validates that scalar nodes of the node model carry the 1-based start and end of their text.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_BlockMapping_ScalarNodesCarryPositions()
    {
        // Arrange: a two-entry block mapping
        const string yaml = "line-length: 100\nwrap: fill\n";

        // Act: load the node model and take the keys and values in order
        var root = LoadRootMapping(yaml);
        var scalars = root.Children.SelectMany(pair => new[] { pair.Key, pair.Value }).Cast<YamlScalarNode>().ToList();

        // Assert: the starts are 1-based and the end of the first key follows its last character
        Assert.Equal(["line-length", "100", "wrap", "fill"], scalars.Select(s => s.Value));
        Assert.Equal(
            [(1, 1), (1, 14), (2, 1), (2, 7)],
            scalars.Select(s => ((int)s.Start.Line, (int)s.Start.Column)));
        Assert.Equal((1, 12), ((int)scalars[0].End.Line, (int)scalars[0].End.Column));
    }

    /// <summary>
    ///     Validates that carriage-return line feed input is numbered the same as line feed input.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_CrlfInput_ReportsSameLinesAsLf()
    {
        // Arrange: the same document with both line endings
        const string lf = "a: 1\nb: 2\nc: 3\n";
        var crlf = lf.Replace("\n", "\r\n", StringComparison.Ordinal);

        // Act: read the scalar positions of both
        var lfPositions = ReadScalars(lf).Select(s => ((int)s.Start.Line, (int)s.Start.Column)).ToList();
        var crlfPositions = ReadScalars(crlf).Select(s => ((int)s.Start.Line, (int)s.Start.Column)).ToList();

        // Assert: identical positions
        Assert.Equal(lfPositions, crlfPositions);
    }

    /// <summary>
    ///     Validates that entries of a flow mapping carry positions and that the mapping style is reported.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_FlowMapping_ReportsPositions()
    {
        // Arrange: a flow mapping on one line
        const string yaml = "{a: 1, b: 2}\n";

        // Act: read the events
        var events = ReadEvents(yaml);
        var scalars = events.OfType<Scalar>().ToList();

        // Assert: the mapping is flow style and the scalars are positioned within the line
        Assert.Equal(MappingStyle.Flow, events.OfType<MappingStart>().Single().Style);
        Assert.Equal([2, 5, 8, 11], scalars.Select(s => (int)s.Start.Column));
        Assert.All(scalars, s => Assert.Equal(1, (int)s.Start.Line));
    }

    /// <summary>
    ///     Validates that bad indentation throws a YAML exception with the position of the offending line.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_BadIndentation_ThrowsPositionedException()
    {
        // Arrange: a nested mapping followed by a key indented by one space
        const string yaml = "a:\n  b: 1\n c: 2\n";

        // Act: read until the failure
        var exception = Assert.ThrowsAny<YamlException>(() => ReadEvents(yaml));

        // Assert: the position is line 3, column 2 (1-based) and the message carries no position prefix
        Assert.Equal((3L, 2L), (exception.Start.Line, exception.Start.Column));
        Assert.False(string.IsNullOrWhiteSpace(exception.Message));
    }

    /// <summary>
    ///     Validates that an unclosed flow sequence throws a YAML exception with a position when read by
    ///     the parser.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_UnclosedFlowSequence_Throws()
    {
        // Arrange: a flow sequence that is never closed
        const string yaml = "a: [1,\n";

        // Act: read until the failure
        var exception = Assert.ThrowsAny<YamlException>(() => ReadEvents(yaml));

        // Assert: a position is reported
        Assert.Equal((2L, 1L), (exception.Start.Line, exception.Start.Column));
    }

    /// <summary>
    ///     Validates that tab indentation is rejected with a YAML exception.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_TabIndentation_ThrowsYamlException()
    {
        // Arrange: a nested mapping indented with a tab
        const string yaml = "a:\n\tb: 1\n";

        // Act: read until the failure
        var exception = Assert.ThrowsAny<YamlException>(() => ReadEvents(yaml));

        // Assert: a position is reported, though a coarse one
        Assert.True(exception.Start.Line >= 1);
    }

    /// <summary>
    ///     Pins that the scanner fails on an unclosed flow sequence with a non-YAML exception that carries
    ///     no position, so a caller must treat any exception from the scanner as a failure.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_UnclosedFlowSequence_ThrowsInvalidOperationException()
    {
        // Arrange: a flow sequence that is never closed
        const string yaml = "a: [1, 2\nb: c\n";

        // Act: read tokens until the failure
        var tokens = ReadTokens(yaml, out var failure);

        // Assert: the failure is an InvalidOperationException rather than a YAML exception, and the tokens
        // before it were delivered
        Assert.IsType<InvalidOperationException>(failure);
        Assert.NotEmpty(tokens);
    }

    /// <summary>
    ///     Validates that a stream of several documents parses without failure.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_MultipleDocuments_Parse()
    {
        // Arrange: two documents
        const string yaml = "a: 1\n---\nb: 2\n";

        // Act: read the events
        var documents = ReadEvents(yaml).OfType<DocumentStart>().ToList();

        // Assert: two starts, the second on line 2
        Assert.Equal(2, documents.Count);
        Assert.Equal(2, (int)documents[1].Start.Line);
    }

    /// <summary>
    ///     Validates that a scanner that reports comments gives the text, inline flag, and position of each.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_Comments_ReportTextInlineAndPosition()
    {
        // Arrange: a comment on its own line and a trailing comment
        const string yaml = "# top\na: 1 # inline\n";

        // Act: read the comment tokens
        var comments = ReadTokens(yaml, out var failure).OfType<Comment>().ToList();

        // Assert: both comments are reported in order with 1-based positions
        Assert.Null(failure);
        Assert.Equal(["top", "inline"], comments.Select(c => c.Value.Trim()));
        Assert.Equal([false, true], comments.Select(c => c.IsInline));
        Assert.Equal([(1, 1), (2, 6)], comments.Select(c => ((int)c.Start.Line, (int)c.Start.Column)));
    }

    /// <summary>
    ///     Validates that a hash inside quoted and block scalars is not reported as a comment.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_HashInsideScalars_NotComment()
    {
        // Arrange: hashes inside double-quoted, single-quoted, and literal block scalars
        const string yaml = "a: \"x # y\"\nb: 'x # y'\nc: |\n  x # y\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);

        // Assert: no comment token appears
        Assert.Null(failure);
        Assert.DoesNotContain(tokens, t => t is Comment);
    }

    /// <summary>
    ///     Validates that comments read before a scanner failure are still delivered.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_FailureAfterComment_KeepsEarlierTokens()
    {
        // Arrange: a comment followed by an unclosed flow sequence
        const string yaml = "# first\na: [1, 2\nb: c\n";

        // Act: read tokens until the failure
        var tokens = ReadTokens(yaml, out var failure);

        // Assert: the scanner failed but the comment before the failure was kept
        Assert.NotNull(failure);
        Assert.Contains(tokens, t => t is Comment);
    }

    /// <summary>
    ///     Pins that the scanner reports error tokens, without ever reaching the end of the stream, on a
    ///     multi-line plain scalar that is followed by a mapping key, so a caller must stop at the first
    ///     error token.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_InvalidMultilinePlainScalar_KeepsReportingErrorTokens()
    {
        // Arrange: a plain scalar on one line followed by a mapping key on the next
        const string yaml = "# first\nword\nkey: value\n";
        var scanner = new Scanner(new StringReader(yaml), skipComments: false);
        var tokens = new List<Token>();

        // Act: read a bounded number of tokens, far more than the text can hold
        while (tokens.Count < 100 && scanner.MoveNext())
        {
            tokens.Add(scanner.Current!);
        }

        // Assert: the comment came first, error tokens follow, and the scanner never finished
        Assert.Multiple(
            () => Assert.Contains(tokens, t => t is Comment),
            () => Assert.Contains(tokens, t => t is YamlDotNet.Core.Tokens.Error),
            () => Assert.Equal(100, tokens.Count),
            () => Assert.DoesNotContain(tokens, t => t is YamlDotNet.Core.Tokens.StreamEnd));
    }

    /// <summary>
    ///     Validates that the node model maps block and flow collections with positions.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_BlockAndFlowMapping_MapsNodesWithPositions()
    {
        // Arrange: a block mapping holding a flow mapping and a flow sequence
        const string yaml = "rules:\n  a: {b: 1}\n  c: [x, y]\n";

        // Act: load the node model
        var root = LoadRootMapping(yaml);
        var rules = Assert.IsType<YamlMappingNode>(root.Children[new YamlScalarNode("rules")]);
        var flowMapping = Assert.IsType<YamlMappingNode>(rules.Children[new YamlScalarNode("a")]);
        var flowSequence = Assert.IsType<YamlSequenceNode>(rules.Children[new YamlScalarNode("c")]);

        // Assert: the structure is mapped and the nodes carry 1-based starts
        Assert.Equal(MappingStyle.Flow, flowMapping.Style);
        Assert.Equal(SequenceStyle.Flow, flowSequence.Style);
        Assert.Equal(2, flowSequence.Children.Count);
        var key = rules.Children.Keys.Cast<YamlScalarNode>().Single(k => k.Value == "c");
        Assert.Equal((3, 3), ((int)key.Start.Line, (int)key.Start.Column));
        Assert.Equal((3, 6), ((int)flowSequence.Start.Line, (int)flowSequence.Start.Column));
    }

    /// <summary>
    ///     Validates that the node model distinguishes plain, quoted, and block scalars by style.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_ScalarStyles_Distinguished()
    {
        // Arrange: one value of every style
        const string yaml = "a: plain\nb: \"double\"\nc: 'single'\nd: |\n  literal\n";

        // Act: load the node model
        var values = LoadRootMapping(yaml).Children.Values.Cast<YamlScalarNode>().ToList();

        // Assert: the styles are reported
        Assert.Equal(
            [ScalarStyle.Plain, ScalarStyle.DoubleQuoted, ScalarStyle.SingleQuoted, ScalarStyle.Literal],
            values.Select(v => v.Style));
        Assert.Equal("literal\n", values[3].Value);
    }

    /// <summary>
    ///     Validates that the node model rejects a duplicate key and reports the position of the second one.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_DuplicateKey_ThrowsAtSecondKey()
    {
        // Arrange: the same key twice
        const string yaml = "a: 1\nb: 2\na: 3\n";
        var stream = new YamlStream();

        // Act: load the node model
        var exception = Assert.ThrowsAny<YamlException>(() => stream.Load(new StringReader(yaml)));

        // Assert: the position is the second occurrence of the key (line 3, column 1)
        Assert.Equal((3L, 1L), (exception.Start.Line, exception.Start.Column));
    }

    /// <summary>
    ///     Validates that an empty stream and a comment-only stream load as no document.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("\n\n")]
    [InlineData("# only a comment\n")]
    public void YamlDotNet_YamlStream_EmptyAndCommentOnly_NoDocument(string yaml)
    {
        // Arrange: the stream is supplied by the data
        var stream = new YamlStream();

        // Act: load the node model
        stream.Load(new StringReader(yaml));

        // Assert: no document is present
        Assert.Empty(stream.Documents);
    }

    /// <summary>
    ///     Pins that the parser does not reject duplicate keys, so a caller that needs the check must make it.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_DuplicateKeys_AreNotRejected()
    {
        // Arrange: the same key twice
        const string yaml = "a: 1\na: 2\n";

        // Act: read the scalars
        var scalars = ReadScalars(yaml);

        // Assert: both occurrences are delivered with their own positions
        Assert.Equal(["a", "1", "a", "2"], scalars.Select(s => s.Value));
        Assert.Equal(2, (int)scalars[2].Start.Line);
    }

    /// <summary>
    ///     Pins that the parser does not reject an alias whose anchor is not defined.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_UndefinedAlias_IsNotRejected()
    {
        // Arrange: an alias to an anchor that does not exist
        const string yaml = "a: *missing\n";

        // Act: read the events
        var events = ReadEvents(yaml);

        // Assert: the alias is delivered as an event and nothing is thrown
        Assert.Single(events.OfType<AnchorAlias>());
    }

    /// <summary>
    ///     Pins that a leading byte order mark does not make the parser fail.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_LeadingByteOrderMark_DoesNotFail()
    {
        // Arrange: a document whose text starts with the byte order mark character
        var yaml = ByteOrderMark + "a: 1\n";

        // Act: read the events
        var events = ReadEvents(yaml);

        // Assert: the stream parses and holds one mapping
        Assert.Single(events.OfType<MappingStart>());
    }

    /// <summary>
    ///     Validates that a deeply nested flow collection is parsed without exhausting the stack, and pins
    ///     the depth used by the tests.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_DeeplyNestedFlowInput_ParsesWithoutStackExhaustion()
    {
        // Arrange: a flow sequence nested 1000 levels, parsed on a thread with a small stack (256 KiB)
        // so that any recursion in the parser would fail here
        const int depth = 1000;
        var yaml = "a: " + new string('[', depth) + new string(']', depth) + "\n";
        var maximumDepth = 0;
        Exception? failure = null;
        var thread = new Thread(
            () =>
            {
                try
                {
                    var level = 0;
                    foreach (var parsingEvent in ReadEvents(yaml))
                    {
                        level += parsingEvent switch { SequenceStart => 1, SequenceEnd => -1, _ => 0 };
                        maximumDepth = Math.Max(maximumDepth, level);
                    }
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            },
            256 * 1024)
        {
            // A parser that never finishes must not keep the test host alive after the job gives up on it
            IsBackground = true
        };

        // Act: run to completion; the test asserts no wall-clock budget, protection against a parser that
        // never finishes is the timeout of the CI job
        thread.Start();
        thread.Join();

        // Assert: the whole nesting was parsed
        Assert.Null(failure);
        Assert.Equal(depth, maximumDepth);
    }

    /// <summary>
    ///     Validates that independent parser instances used from many threads produce identical results.
    /// </summary>
    [Fact]
    public void YamlDotNet_Parser_IndependentParsers_ParallelParse_IdenticalResults()
    {
        // Arrange: a document and its sequential result
        const string yaml = "line-length: 100\nrules:\n  line-length: false\nignore:\n  - a/**\n  - b/**\n";
        var expected = ReadScalars(yaml).Select(s => $"{s.Value}@{s.Start.Line}:{s.Start.Column}").ToList();

        // Act: parse the same document from many threads
        var results = new List<string>[200];
        Parallel.For(
            0,
            results.Length,
            new ParallelOptions { MaxDegreeOfParallelism = 16 },
            index => results[index] = [.. ReadScalars(yaml).Select(s => $"{s.Value}@{s.Start.Line}:{s.Start.Column}")]);

        // Assert: every result equals the sequential one
        Assert.All(results, r => Assert.Equal(expected, r));
    }
}
