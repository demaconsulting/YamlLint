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
        using var reader = new StringReader(yaml);
        var parser = new Parser(reader);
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
        using var reader = new StringReader(yaml);
        var scanner = new Scanner(reader, skipComments: false);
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
        using var reader = new StringReader(yaml);
        stream.Load(reader);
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

        // Assert: key and value starts are 1-based and each end follows the last character of its scalar
        Assert.Equal(["line-length", "100", "wrap", "fill"], scalars.Select(s => s.Value));
        Assert.Equal(
            [(1, 1), (1, 14), (2, 1), (2, 7)],
            scalars.Select(s => ((int)s.Start.Line, (int)s.Start.Column)));
        Assert.Equal(
            [(1, 12), (1, 17), (2, 5), (2, 11)],
            scalars.Select(s => ((int)s.End.Line, (int)s.End.Column)));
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
        Assert.Equal(
            [(1, 12), (1, 17), (2, 5), (2, 11)],
            scalars.Select(s => ((int)s.End.Line, (int)s.End.Column)));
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

        // Assert: the starts are 1-based and each end follows the last character of its scalar
        Assert.Equal(["line-length", "100", "wrap", "fill"], scalars.Select(s => s.Value));
        Assert.Equal(
            [(1, 1), (1, 14), (2, 1), (2, 7)],
            scalars.Select(s => ((int)s.Start.Line, (int)s.Start.Column)));
        Assert.Equal(
            [(1, 12), (1, 17), (2, 5), (2, 11)],
            scalars.Select(s => ((int)s.End.Line, (int)s.End.Column)));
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
        Assert.Equal([3, 6, 9, 12], scalars.Select(s => (int)s.End.Column));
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
        using var reader = new StringReader(yaml);
        var scanner = new Scanner(reader, skipComments: false);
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
        Assert.Equal((2, 6), ((int)flowMapping.Start.Line, (int)flowMapping.Start.Column));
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
        using var reader = new StringReader(yaml);

        // Act: load the node model
        var exception = Assert.ThrowsAny<YamlException>(() => stream.Load(reader));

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
        using var reader = new StringReader(yaml);

        // Act: load the node model
        stream.Load(reader);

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

        // Act: run to completion, with a generous bound so that a parser that never finishes fails this test
        // with a message instead of hanging the test run
        thread.Start();
        var finished = thread.Join(TimeSpan.FromSeconds(60));

        // Assert: the thread finished, and the whole nesting was parsed
        Assert.True(finished, "The parser did not finish the nested input within 60 seconds.");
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

    /// <summary>
    ///     Reads at most a bounded number of tokens of a YAML text with a scanner that reports comments, keeping
    ///     error tokens in the result, which a scanner can repeat forever.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>The tokens in stream order, including error tokens; an exception ends the list.</returns>
    private static List<Token> ReadTokensBounded(string yaml)
    {
        using var reader = new StringReader(yaml);
        var scanner = new Scanner(reader, skipComments: false);
        var tokens = new List<Token>();
        try
        {
            while (tokens.Count < 200 && scanner.MoveNext())
            {
                tokens.Add(scanner.Current!);
            }
        }
        catch (Exception ex) when (ex is YamlException or InvalidOperationException)
        {
            // The tokens read before the failure are the result
        }

        return tokens;
    }

    /// <summary>
    ///     Validates that the scanner reports every kind of token that the token view maps.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_MixedDocument_ReportsEveryTokenKind()
    {
        // Arrange: directives, a document start and end, block and flow collections, an explicit key, an
        // alias, an anchor, a tag, and a scalar
        const string yaml = "%YAML 1.2\n%TAG !e! tag:x,2000:\n---\na: [b, {c: d}]\n? e\n: - f\n  - *x\ng: !!str &y \"h\"\n...\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);

        // Assert: exactly these kinds appear
        Assert.Null(failure);
        string[] expected =
        [
            "Anchor", "AnchorAlias", "BlockEnd", "BlockEntry", "BlockMappingStart", "BlockSequenceStart",
            "DocumentEnd", "DocumentStart", "FlowEntry", "FlowMappingEnd", "FlowMappingStart", "FlowSequenceEnd",
            "FlowSequenceStart", "Key", "Scalar", "StreamEnd", "StreamStart", "Tag", "TagDirective", "Value",
            "VersionDirective"
        ];
        Assert.Equal(expected, tokens.Select(t => t.GetType().Name).Distinct().Order(StringComparer.Ordinal));
    }

    /// <summary>
    ///     Validates that a token offset counts UTF-16 units, so a character outside the Basic Multilingual
    ///     Plane counts twice in the offset and in the column.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_AstralCharacter_OffsetsAndColumnsCountUtf16Units()
    {
        // Arrange: a quoted key with a character outside the Basic Multilingual Plane
        var yaml = "\"" + char.ConvertFromUtf32(0x1F600) + "\": b\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var value = tokens.OfType<YamlDotNet.Core.Tokens.Value>().Single();

        // Assert: the value indicator follows four units, and the column agrees with the offset
        Assert.Null(failure);
        Assert.Equal((4, 5), ((int)value.Start.Index, (int)value.Start.Column));
    }

    /// <summary>
    ///     Validates the extent of the indicator tokens, and pins the tokens that have no extent, which the token
    ///     view normalizes.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_Indicators_ReportTheirExtents()
    {
        // Arrange: a simple key, an explicit key, a block entry, a flow entry, flow collections, directives,
        // and a document end
        const string yaml = "%YAML 1.2\n---\na: [b, {c: d}]\n? e\n: - f\n...\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var keys = tokens.OfType<YamlDotNet.Core.Tokens.Key>().ToList();

        // Assert: simple keys are empty and explicit keys one character wide; the value, block entry, and flow
        // entry are one character wide
        Assert.Null(failure);
        Assert.Equal([0, 0, 1], keys.Select(k => (int)(k.End.Index - k.Start.Index)));
        Assert.All(
            tokens.Where(t => t is YamlDotNet.Core.Tokens.Value or YamlDotNet.Core.Tokens.BlockEntry or YamlDotNet.Core.Tokens.FlowEntry),
            t => Assert.Equal(1, (int)(t.End.Index - t.Start.Index)));

        // Assert: the flow brackets and braces, the document end, and the directive have no extent
        Assert.All(
            tokens.Where(t => t is YamlDotNet.Core.Tokens.FlowSequenceStart or YamlDotNet.Core.Tokens.FlowSequenceEnd
                or YamlDotNet.Core.Tokens.FlowMappingStart or YamlDotNet.Core.Tokens.FlowMappingEnd
                or YamlDotNet.Core.Tokens.DocumentEnd or YamlDotNet.Core.Tokens.VersionDirective),
            t => Assert.Equal(t.Start.Index, t.End.Index));
        Assert.Equal(3, tokens.OfType<YamlDotNet.Core.Tokens.DocumentStart>().Select(t => (int)(t.End.Index - t.Start.Index)).Single());
    }

    /// <summary>
    ///     Validates that, for text without a final line break, the end of the stream is reported on the line
    ///     after the last line.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_NoFinalLineBreak_StreamEndIsOnNextLine()
    {
        // Arrange: a single line without a line feed
        const string yaml = "a: 1";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var end = tokens.OfType<YamlDotNet.Core.Tokens.StreamEnd>().Single();

        // Assert: the mark is on line 2 although the text has one line, which is why the token view
        // recomputes lines and columns from the offset
        Assert.Null(failure);
        Assert.Equal((2, 1), ((int)end.Start.Line, (int)end.Start.Column));
        Assert.Equal(4, (int)end.Start.Index);
    }

    /// <summary>
    ///     Validates that a comment in the header of a block scalar is reported, before the scalar itself.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_BlockScalarHeaderComment_IsReportedBeforeScalar()
    {
        // Arrange: a literal block scalar with a comment after its indicator
        const string yaml = "k: | # header\n  text\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var comment = tokens.OfType<Comment>().Single();
        var scalar = tokens.OfType<YamlDotNet.Core.Tokens.Scalar>().Last();

        // Assert: the comment comes first in stream order and lies inside the extent of the scalar
        Assert.Null(failure);
        Assert.True(tokens.IndexOf(comment) < tokens.IndexOf(scalar));
        Assert.True(comment.Start.Index > scalar.Start.Index && comment.Start.Index < scalar.End.Index);
    }

    /// <summary>
    ///     Validates that a comment ends before the carriage return of a carriage return and line feed, and
    ///     keeps its trailing spaces.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_CommentWithCrlf_EndsBeforeCarriageReturn()
    {
        // Arrange: a comment with trailing spaces and a carriage return and line feed
        const string yaml = "a: 1 # c  \r\nb: 2\r\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var comment = tokens.OfType<Comment>().Single();

        // Assert: the comment starts at the number sign and ends after the trailing spaces
        Assert.Null(failure);
        Assert.Equal((5, 10), ((int)comment.Start.Index, (int)comment.End.Index));
    }

    /// <summary>
    ///     Validates that a comment that follows a closing bracket without white space is reported as an error
    ///     token, which is stricter than the YAML specification and than yamllint.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_CommentGluedToFlowEnd_ReportsErrorToken()
    {
        // Arrange: a comment glued to a closing bracket
        const string yaml = "a: [b]# c\nd: 1\n";

        // Act: read a bounded number of tokens, because error tokens can repeat
        var tokens = ReadTokensBounded(yaml);

        // Assert: an error token is among them
        Assert.Contains(tokens, t => t is YamlDotNet.Core.Tokens.Error);
    }

    /// <summary>
    ///     Validates that a tab between a colon and its value is accepted, which yamllint rejects.
    /// </summary>
    [Fact]
    public void YamlDotNet_Scanner_TabAfterValueIndicator_IsAccepted()
    {
        // Arrange: a tab between a colon and its value
        const string yaml = "a:\t1\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);

        // Assert: no failure, and both scalars are read
        Assert.Null(failure);
        Assert.Equal(["a", "1"], tokens.OfType<YamlDotNet.Core.Tokens.Scalar>().Select(s => s.Value));
    }

    /// <summary>
    ///     Validates that the start offsets of the tokens, comments aside, never decrease in stream order.
    /// </summary>
    [Theory]
    [InlineData("a: 1\nb: [x, {y: z}]\n")]
    [InlineData("? a\n: - b\n  - c: d\n")]
    [InlineData("%YAML 1.2\n---\na: &x 1\nb: *x\n...\n---\nc: !!str d\n")]
    [InlineData("k: |\n  text\n# after\nz: 1\n")]
    [InlineData("a:\n  b:\n    c: 1\nd: 2\n")]
    public void YamlDotNet_Scanner_Tokens_StartOffsetsNeverDecrease(string yaml)
    {
        // Arrange and Act: read the tokens, leaving out comments
        var tokens = ReadTokens(yaml, out var failure).Where(t => t is not Comment).ToList();

        // Assert: no failure, and every token starts at or after the one before it
        Assert.Null(failure);
        for (var i = 1; i < tokens.Count; i++)
        {
            Assert.True(tokens[i - 1].Start.Index <= tokens[i].Start.Index, $"token {i} starts before token {i - 1}");
        }
    }
}
