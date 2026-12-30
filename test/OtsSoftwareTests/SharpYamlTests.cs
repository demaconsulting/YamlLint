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

using System.Reflection;
using SharpYaml;
using SharpYaml.Model;
using SharpYaml.Syntax;
using SharpYaml.Tokens;
using Ev = SharpYaml.Events;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests of the SharpYaml OTS package: they pin the parser, scanner, and syntax-tree behavior that
///     YamlLint relies on to load configuration, report syntax errors, and find directive comments, including the
///     places where the library does less than YamlLint needs (duplicate keys, undefined aliases, the validity of
///     tags), the places where it is stricter than the readers that yamllint is compared with (the indentation of
///     flow collections and quoted scalars, a comment without white space before it), and the marks, which count
///     lines and columns from zero.
/// </summary>
public class SharpYamlTests
{
    /// <summary>
    ///     The nesting limit of YamlLint, written out so that the tests do not depend on the default of the library.
    /// </summary>
    private const int MaxDepth = 1000;

    /// <summary>
    ///     The byte order mark character (code point 65279) as a string.
    /// </summary>
    private static readonly string ByteOrderMark = char.ConvertFromUtf32(65279);

    /// <summary>
    ///     Reads every event of a YAML text with the parser and the nesting limit of YamlLint.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>The events in stream order.</returns>
    private static List<Ev.ParsingEvent> ReadEvents(string yaml)
    {
        using var reader = new StringReader(yaml);
        var parser = Parser.CreateParser(reader, MaxDepth);
        var events = new List<Ev.ParsingEvent>();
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
    private static List<Ev.Scalar> ReadScalars(string yaml) => [.. ReadEvents(yaml).OfType<Ev.Scalar>()];

    /// <summary>
    ///     Reads every token of a YAML text with the scanner, keeping the tokens read before a failure.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="failure">Receives the exception that stopped the scanner, or null.</param>
    /// <returns>The tokens read in stream order.</returns>
    private static List<Token> ReadTokens(string yaml, out YamlException? failure)
    {
        using var reader = new StringReader(yaml);
        var scanner = new Scanner<LookAheadBuffer>(new LookAheadBuffer(reader, Scanner<LookAheadBuffer>.MaxBufferLength));
        var tokens = new List<Token>();
        failure = null;
        try
        {
            while (scanner.MoveNext())
            {
                tokens.Add(scanner.Current);
            }
        }
        catch (YamlException ex)
        {
            failure = ex;
        }

        return tokens;
    }

    /// <summary>
    ///     Proves that the assembly is the SharpYaml package. No version is named: the behavior that YamlLint relies on
    ///     is proved by the other tests of this class, which fail when a release changes it.
    /// </summary>
    [Fact]
    public void SharpYaml_Assembly_IsTheExpectedPackage()
    {
        // Arrange: the assembly of the parser
        var assembly = typeof(Parser).Assembly;

        // Act: read its name and informational version
        var name = assembly.GetName().Name;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        // Assert: the package is SharpYaml and it carries a version
        Assert.Equal("SharpYaml", name);
        Assert.False(string.IsNullOrWhiteSpace(version));
    }

    /// <summary>
    ///     Validates that keys and values of a block mapping carry zero-based line and column marks.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_BlockMapping_ReportsKeysAndValuesWithZeroBasedPositions()
    {
        // Arrange: a two-entry block mapping
        const string yaml = "line-length: 100\nwrap: fill\n";

        // Act: read the scalars
        var scalars = ReadScalars(yaml);

        // Assert: key and value starts are zero-based and each end follows the last character of its scalar
        Assert.Equal(["line-length", "100", "wrap", "fill"], scalars.Select(s => s.Value));
        Assert.Equal([(0, 0), (0, 13), (1, 0), (1, 6)], scalars.Select(s => (s.Start.Line, s.Start.Column)));
        Assert.Equal([(0, 11), (0, 16), (1, 4), (1, 10)], scalars.Select(s => (s.End.Line, s.End.Column)));
    }

    /// <summary>
    ///     Validates that the ordinary tokens of the scanner carry zero-based line and column marks and the offset.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_BlockMapping_ReportsTokenPositions()
    {
        // Arrange: a two-entry block mapping
        const string yaml = "line-length: 100\nwrap: fill\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var scalars = tokens.OfType<Scalar>().ToList();
        var values = tokens.OfType<Value>().ToList();

        // Assert: the scalar and value-indicator tokens start at zero-based marks, and the end follows the text
        Assert.Null(failure);
        Assert.Equal(["line-length", "100", "wrap", "fill"], scalars.Select(s => s.Value));
        Assert.Equal([(0, 0), (0, 13), (1, 0), (1, 6)], scalars.Select(s => (s.Start.Line, s.Start.Column)));
        Assert.Equal([(0, 11), (0, 16), (1, 4), (1, 10)], scalars.Select(s => (s.End.Line, s.End.Column)));
        Assert.Equal([(0, 11), (1, 4)], values.Select(v => (v.Start.Line, v.Start.Column)));
        Assert.Equal([0, 13, 17, 23], scalars.Select(s => s.Start.Index));
    }

    /// <summary>
    ///     Validates that carriage-return line feed input is numbered the same as line feed input.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_CrlfInput_ReportsSameLinesAsLf()
    {
        // Arrange: the same document with both line endings
        const string lf = "a: 1\nb: 2\nc: 3\n";
        var crlf = lf.Replace("\n", "\r\n", StringComparison.Ordinal);

        // Act: read the scalar positions of both
        var lfPositions = ReadScalars(lf).Select(s => (s.Start.Line, s.Start.Column)).ToList();
        var crlfPositions = ReadScalars(crlf).Select(s => (s.Start.Line, s.Start.Column)).ToList();

        // Assert: identical positions
        Assert.Equal(lfPositions, crlfPositions);
    }

    /// <summary>
    ///     Validates that entries of a flow mapping carry positions and that the mapping style is reported.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_FlowMapping_ReportsPositions()
    {
        // Arrange: a flow mapping on one line
        const string yaml = "{a: 1, b: 2}\n";

        // Act: read the events
        var events = ReadEvents(yaml);
        var scalars = events.OfType<Ev.Scalar>().ToList();

        // Assert: the mapping is flow style and the scalars are positioned within the line
        Assert.Equal(YamlStyle.Flow, events.OfType<Ev.MappingStart>().Single().Style);
        Assert.Equal([1, 4, 7, 10], scalars.Select(s => s.Start.Column));
        Assert.Equal([2, 5, 8, 11], scalars.Select(s => s.End.Column));
        Assert.All(scalars, s => Assert.Equal(0, s.Start.Line));
    }

    /// <summary>
    ///     Validates that bad indentation throws a YAML exception with the position of the offending line and a
    ///     reason without the position that the message carries.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_BadIndentation_ThrowsPositionedException()
    {
        // Arrange: a nested mapping followed by a key indented by one space
        const string yaml = "a:\n  b: 1\n c: 2\n";

        // Act: read until the failure
        var exception = Assert.ThrowsAny<YamlException>(() => ReadEvents(yaml));

        // Assert: the position is line 3, column 2 (zero-based 2, 1), and the reason is the plain sentence
        Assert.Equal((2, 1), (exception.Start.Line, exception.Start.Column));
        Assert.False(string.IsNullOrWhiteSpace(exception.Reason));
        Assert.DoesNotContain("Lin:", exception.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that an unclosed flow sequence throws a YAML exception with a position when read by the parser,
    ///     and pins the words of the reason that YamlLint maps to its own message.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_UnclosedFlowSequence_Throws()
    {
        // Arrange: a flow sequence that is never closed
        const string yaml = "a: [1,\n";

        // Act: read until the failure
        var exception = Assert.ThrowsAny<YamlException>(() => ReadEvents(yaml));

        // Assert: a position is reported, at the end of the text, with the reason of the parser
        Assert.Equal((1, 0), (exception.Start.Line, exception.Start.Column));
        Assert.Equal("While parsing a node, did not find expected node content.", exception.Reason);
    }

    /// <summary>
    ///     Validates that tab indentation is rejected with a YAML exception.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_TabIndentation_ThrowsYamlException()
    {
        // Arrange: a nested mapping indented with a tab
        const string yaml = "a:\n\tb: 1\n";

        // Act: read until the failure
        var exception = Assert.ThrowsAny<YamlException>(() => ReadEvents(yaml));

        // Assert: a position is reported, though a coarse one, with the reason of the reader
        Assert.True(exception.Start.Line >= 1);
        Assert.Equal("Tabs cannot be used for indentation.", exception.Reason);
    }

    /// <summary>
    ///     Pins that the scanner reads an unclosed flow sequence to the end of the stream without a failure, so the
    ///     failure of such text comes from the parser, not from the scanner.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_UnclosedFlowSequence_ReadsToTheEndOfTheStream()
    {
        // Arrange: a flow sequence that is never closed
        const string yaml = "a: [1, 2\nb: c\n";

        // Act: read tokens
        var tokens = ReadTokens(yaml, out var failure);

        // Assert: no failure, the stream end is the last token, and the parser rejects the same text
        Assert.Null(failure);
        Assert.IsType<StreamEnd>(tokens[^1]);
        Assert.ThrowsAny<YamlException>(() => ReadEvents(yaml));
    }

    /// <summary>
    ///     Validates that a stream of several documents parses without failure.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_MultipleDocuments_Parse()
    {
        // Arrange: two documents
        const string yaml = "a: 1\n---\nb: 2\n";

        // Act: read the events
        var documents = ReadEvents(yaml).OfType<Ev.DocumentStart>().ToList();

        // Assert: two starts, the second on line 2 (zero-based 1)
        Assert.Equal(2, documents.Count);
        Assert.Equal(1, documents[1].Start.Line);
    }

    /// <summary>
    ///     Validates that the scanner reports no comments: a comment lies in the text between two tokens, starting
    ///     at the number sign and ending before the line break.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_Comments_LieBetweenTokens()
    {
        // Arrange: a comment on its own line and a trailing comment
        const string yaml = "# top\na: 1 # inline\n";

        // Act: read the tokens, and take the text between each token and the next one
        var tokens = ReadTokens(yaml, out var failure);
        var gaps = tokens.Zip(tokens.Skip(1), (previous, next) => yaml[previous.End.Index..Math.Max(previous.End.Index, next.Start.Index)])
            .Where(gap => gap.Contains('#', StringComparison.Ordinal))
            .ToList();

        // Assert: no failure, and the two comments are in the gaps, in order, with their text intact
        Assert.Null(failure);
        Assert.Equal(["# top\n", " # inline\n"], gaps);
    }

    /// <summary>
    ///     Validates that a hash inside quoted and block scalars stays inside the extent of the scalar token.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_HashInsideScalars_StaysInTokenExtent()
    {
        // Arrange: hashes inside double-quoted, single-quoted, and literal block scalars
        const string yaml = "a: \"x # y\"\nb: 'x # y'\nc: |\n  x # y\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var scalars = tokens.OfType<Scalar>().Where(s => s.Value.Contains('#', StringComparison.Ordinal)).ToList();

        // Assert: three scalars hold the number sign, and each token covers it
        Assert.Null(failure);
        Assert.Equal(3, scalars.Count);
        Assert.All(scalars, s => Assert.Contains("#", yaml[s.Start.Index..s.End.Index], StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the tokens read before a scanner failure are still delivered.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_FailureAfterComment_KeepsEarlierTokens()
    {
        // Arrange: a comment followed by a quoted scalar that is never closed
        const string yaml = "# first\na: 'x\n";

        // Act: read tokens until the failure
        var tokens = ReadTokens(yaml, out var failure);

        // Assert: the scanner failed with the reason of the reader at the quote, and the tokens before it were kept
        Assert.NotNull(failure);
        Assert.Equal("While scanning a quoted scalar, find unexpected end of stream.", failure.Reason);
        Assert.Equal(11, failure.Start.Index);
        Assert.Contains(tokens, t => t is Scalar { Value: "a" });
    }

    /// <summary>
    ///     Pins that the scanner delivers a multi-line plain scalar that is followed by a mapping key and then fails,
    ///     with the reason and the position of the colon.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_MultilinePlainScalarFollowedByKey_FailsAtTheColon()
    {
        // Arrange: a plain scalar on one line followed by a mapping key on the next
        const string yaml = "# first\nword\nkey: value\n";

        // Act: read the tokens until the failure
        var tokens = ReadTokens(yaml, out var failure);

        // Assert: the scalar that spans the lines was delivered, and the failure is at the colon
        Assert.NotNull(failure);
        Assert.Equal("Mapping values are not allowed in this context.", failure.Reason);
        Assert.Equal(16, failure.Start.Index);
        Assert.Equal("word key", tokens.OfType<Scalar>().Single().Value);
    }

    /// <summary>
    ///     Pins that the parser does not reject duplicate keys, so a caller that needs the check must make it.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_DuplicateKeys_AreNotRejected()
    {
        // Arrange: the same key twice
        const string yaml = "a: 1\na: 2\n";

        // Act: read the scalars
        var scalars = ReadScalars(yaml);

        // Assert: both occurrences are delivered with their own positions
        Assert.Equal(["a", "1", "a", "2"], scalars.Select(s => s.Value));
        Assert.Equal(1, scalars[2].Start.Line);
    }

    /// <summary>
    ///     Pins that the parser does not reject an alias whose anchor is not defined, and that the alias is a
    ///     parsing event that is not a node event, so a caller has to look for it on purpose.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_UndefinedAlias_IsNotRejected()
    {
        // Arrange: an alias to an anchor that does not exist
        const string yaml = "a: *missing\n";

        // Act: read the events
        var events = ReadEvents(yaml);

        // Assert: the alias is delivered as an event with its name, and nothing is thrown
        var alias = Assert.Single(events.OfType<Ev.AnchorAlias>());
        Assert.Equal("missing", alias.Value);
        Assert.IsNotType<Ev.NodeEvent>(alias, exactMatch: false);
    }

    /// <summary>
    ///     Pins that the parser accepts a tag that is not a valid URI, so a caller that rejects it must make the check.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_TagThatIsNotAUri_IsNotRejected()
    {
        // Arrange: a verbatim tag that is not a URI, and a local tag with a colon
        const string yaml = "- !<$:?> foo\n- !Rain::Embed bar\n";

        // Act: read the scalars
        var scalars = ReadScalars(yaml);

        // Assert: the tags are delivered as written
        Assert.Equal(["$:?", "!Rain::Embed"], scalars.Select(s => s.Tag));
    }

    /// <summary>
    ///     Validates that a leading byte order mark does not make the parser fail.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_LeadingByteOrderMark_DoesNotFail()
    {
        // Arrange: a document whose text starts with the byte order mark character
        var yaml = ByteOrderMark + "a: 1\n";

        // Act: read the events
        var events = ReadEvents(yaml);

        // Assert: the stream parses and holds one mapping
        Assert.Single(events.OfType<Ev.MappingStart>());
    }

    /// <summary>
    ///     Validates that a deeply nested flow collection is parsed without exhausting the stack, within the limit
    ///     of YamlLint, and that a deeper one is refused with a YAML exception.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_DeeplyNestedFlowInput_ParsesWithoutStackExhaustion()
    {
        // Arrange: a flow sequence nested at the limit, and one level deeper, parsed on a thread with a small stack
        // (256 KiB) so that any recursion in the parser would fail here
        var atLimit = "a: " + new string('[', MaxDepth - 1) + new string(']', MaxDepth - 1) + "\n";
        var beyond = "a: " + new string('[', MaxDepth + 1) + new string(']', MaxDepth + 1) + "\n";
        var maximumDepth = 0;
        Exception? failure = null;
        Exception? beyondFailure = null;
        var thread = new Thread(
            () =>
            {
                try
                {
                    var level = 0;
                    foreach (var parsingEvent in ReadEvents(atLimit))
                    {
                        level += parsingEvent switch { Ev.SequenceStart => 1, Ev.SequenceEnd => -1, _ => 0 };
                        maximumDepth = Math.Max(maximumDepth, level);
                    }

                    ReadEvents(beyond);
                }
                catch (YamlException ex) when (ex.Reason.Contains("maximum nesting depth", StringComparison.Ordinal))
                {
                    beyondFailure = ex;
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

        // Assert: the thread finished, the whole nesting at the limit was parsed, and the deeper one was refused
        Assert.True(finished, "The parser did not finish the nested input within 60 seconds.");
        Assert.Null(failure);
        Assert.Equal(MaxDepth - 1, maximumDepth);
        Assert.NotNull(beyondFailure);
    }

    /// <summary>
    ///     Pins that the default nesting limit of the parser is lower than the limit of YamlLint, which is why
    ///     YamlLint passes its own.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_DefaultNestingLimit_IsSixtyFourLevels()
    {
        // Arrange: a document nested 100 levels deep
        var yaml = "a: " + new string('[', 100) + new string(']', 100) + "\n";
        using var reader = new StringReader(yaml);

        // Act: read the events with the default limit
        var parser = Parser.CreateParser(reader);
        var exception = Assert.ThrowsAny<YamlException>(() =>
        {
            while (parser.MoveNext())
            {
                // Reading the events is what throws
            }
        });

        // Assert: the limit is reported with its value
        Assert.Contains("64", exception.Reason, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that independent parser instances used from many threads produce identical results.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_IndependentParsers_ParallelParse_IdenticalResults()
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
    ///     Validates that the scanner reports every kind of token that the token view maps, and no comment or error
    ///     token.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_MixedDocument_ReportsEveryTokenKind()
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
    ///     Plane counts twice in the offset and once in the column.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_AstralCharacter_OffsetsCountUtf16Units()
    {
        // Arrange: a quoted key with a character outside the Basic Multilingual Plane
        var yaml = "\"" + char.ConvertFromUtf32(0x1F600) + "\": b\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var value = tokens.OfType<Value>().Single();

        // Assert: the value indicator follows four units; the offset counts both units of the character
        Assert.Null(failure);
        Assert.Equal(4, value.Start.Index);
        Assert.Equal(yaml.IndexOf(':', StringComparison.Ordinal), value.Start.Index);
    }

    /// <summary>
    ///     Validates the extent of the indicator tokens.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_Indicators_ReportTheirExtents()
    {
        // Arrange: a simple key, an explicit key, a block entry, a flow entry, flow collections, directives,
        // and a document end
        const string yaml = "%YAML 1.2\n---\na: [b, {c: d}]\n? e\n: - f\n...\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var keys = tokens.OfType<Key>().ToList();

        // Assert: simple keys are empty and explicit keys one character wide; the value, block entry, flow
        // entry, brackets, and braces are one character wide
        Assert.Null(failure);
        Assert.Equal([0, 0, 1], keys.Select(k => k.End.Index - k.Start.Index));
        Assert.All(
            tokens.Where(t => t is Value or BlockEntry or FlowEntry or FlowSequenceStart or FlowSequenceEnd
                or FlowMappingStart or FlowMappingEnd),
            t => Assert.Equal(1, t.End.Index - t.Start.Index));

        // Assert: the document markers cover their three characters, and the version directive its text
        Assert.Equal(3, tokens.OfType<DocumentStart>().Select(t => t.End.Index - t.Start.Index).Single());
        Assert.Equal(3, tokens.OfType<DocumentEnd>().Select(t => t.End.Index - t.Start.Index).Single());
        Assert.Equal("%YAML 1.2".Length, tokens.OfType<VersionDirective>().Select(t => t.End.Index - t.Start.Index).Single());
    }

    /// <summary>
    ///     Validates that, for text without a final line break, the end of the stream is reported on the line
    ///     after the last line.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_NoFinalLineBreak_StreamEndIsOnNextLine()
    {
        // Arrange: a single line without a line feed
        const string yaml = "a: 1";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var end = tokens.OfType<StreamEnd>().Single();

        // Assert: the mark is on line 1 (zero-based) although the text has one line, which is why the token view
        // recomputes lines and columns from the offset
        Assert.Null(failure);
        Assert.Equal((1, 0), (end.Start.Line, end.Start.Column));
        Assert.Equal(4, end.Start.Index);
    }

    /// <summary>
    ///     Validates that a comment in the header of a block scalar lies inside the extent of the scalar token.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_BlockScalarHeaderComment_LiesInsideTheScalarExtent()
    {
        // Arrange: a literal block scalar with a comment after its indicator
        const string yaml = "k: | # header\n  text\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);
        var scalar = tokens.OfType<Scalar>().Last();
        var comment = yaml.IndexOf('#', StringComparison.Ordinal);

        // Assert: the scalar starts at the indicator and covers the comment
        Assert.Null(failure);
        Assert.Equal(ScalarStyle.Literal, scalar.Style);
        Assert.True(comment > scalar.Start.Index && comment < scalar.End.Index);
    }

    /// <summary>
    ///     Validates that the text between two tokens that holds a comment ends with the line break after it, and keeps
    ///     the trailing spaces of the comment.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_CommentWithCrlf_GapKeepsTrailingSpaces()
    {
        // Arrange: a comment with trailing spaces and a carriage return and line feed
        const string yaml = "a: 1 # c  \r\nb: 2\r\n";

        // Act: read the tokens and take the text after the first value
        var tokens = ReadTokens(yaml, out var failure);
        var one = tokens.OfType<Scalar>().Single(s => s.Value == "1");
        var next = tokens.First(t => t.Start.Index > one.Start.Index && t.Start.Index >= one.End.Index && t is not Scalar { Value: "1" });
        var gap = yaml[one.End.Index..next.Start.Index];

        // Assert: the gap holds the comment with its trailing spaces and the whole line break
        Assert.Null(failure);
        Assert.Equal(" # c  \r\n", gap);
    }

    /// <summary>
    ///     Validates that a comment that follows a token without white space is rejected, with the reason that
    ///     YamlLint reads, which is stricter than the YAML specification and than yamllint.
    /// </summary>
    [Theory]
    [InlineData("a: [b]# c\nd: 1\n", 6)]
    [InlineData("a: {b: 1}# c\n", 9)]
    [InlineData("a: 'b'# c\n", 6)]
    [InlineData("a: \"b\"# c\n", 6)]
    public void SharpYaml_Scanner_CommentGluedToToken_ThrowsYamlException(string yaml, int offset)
    {
        // Arrange and Act: read the tokens until the failure
        _ = ReadTokens(yaml, out var failure);

        // Assert: the reason names the white space, and the failure is at the number sign
        Assert.NotNull(failure);
        Assert.Equal("A comment must be separated from the preceding token by whitespace.", failure.Reason);
        Assert.Equal(offset, failure.Start.Index);
    }

    /// <summary>
    ///     Validates that a flow collection whose closing indicator or content is not indented more than its block is
    ///     rejected with the reason that YamlLint reads.
    /// </summary>
    [Theory]
    [InlineData("a: [\n  1,\n  2\n]\n", 14)]
    [InlineData("x:\n  a: {\n    b: 1\n  }\n", 21)]
    [InlineData("- [\n  1\n]\n", 8)]
    public void SharpYaml_Scanner_FlowClosingIndicatorNotIndented_ThrowsYamlException(string yaml, int offset)
    {
        // Arrange and Act: read the tokens until the failure
        _ = ReadTokens(yaml, out var failure);

        // Assert: the reason names the indentation, and the failure is at the closing indicator
        Assert.NotNull(failure);
        Assert.Equal(
            "Flow collection content and closing indicators must be indented more than the containing block.",
            failure.Reason);
        Assert.Equal(offset, failure.Start.Index);
        Assert.Contains(yaml[failure.Start.Index], "]}");
    }

    /// <summary>
    ///     Validates that a quoted scalar that continues on a line that is not indented more than its block is rejected
    ///     with the reason that YamlLint reads, at the start of the scalar.
    /// </summary>
    [Theory]
    [InlineData("a: 'x\ny'\n", 3)]
    [InlineData("a: \"x\ny\"\n", 3)]
    [InlineData("- 'x\ny'\n", 2)]
    public void SharpYaml_Scanner_QuotedScalarContinuationNotIndented_ThrowsYamlException(string yaml, int offset)
    {
        // Arrange and Act: read the tokens until the failure
        _ = ReadTokens(yaml, out var failure);

        // Assert: the reason names the continuation, and the failure is at the opening quote
        Assert.NotNull(failure);
        Assert.Equal("A quoted scalar continuation must be indented.", failure.Reason);
        Assert.Equal(offset, failure.Start.Index);
    }

    /// <summary>
    ///     Validates that a plain scalar of a flow collection that is not indented is rejected, and that a quoted
    ///     scalar and a comma at the same place are rejected by the reader too, so YamlLint decides what to accept.
    /// </summary>
    [Theory]
    [InlineData("key: [ &x a,\nb\n  ]\n")]
    [InlineData("key: [ &x a,\n\"b\"\n  ]\n")]
    [InlineData("key: [ &x a\n, b\n  ]\n")]
    public void SharpYaml_Scanner_FlowContentNotIndented_ThrowsYamlException(string yaml)
    {
        // Arrange and Act: read the tokens until the failure
        _ = ReadTokens(yaml, out var failure);

        // Assert: the reader rejects each of them for the indentation
        Assert.NotNull(failure);
        Assert.Equal(
            "Flow collection content and closing indicators must be indented more than the containing block.",
            failure.Reason);
    }

    /// <summary>
    ///     Validates that a tab between a colon and its value is accepted, which yamllint rejects.
    /// </summary>
    [Fact]
    public void SharpYaml_Scanner_TabAfterValueIndicator_IsAccepted()
    {
        // Arrange: a tab between a colon and its value
        const string yaml = "a:\t1\n";

        // Act: read the tokens
        var tokens = ReadTokens(yaml, out var failure);

        // Assert: no failure, and both scalars are read
        Assert.Null(failure);
        Assert.Equal(["a", "1"], tokens.OfType<Scalar>().Select(s => s.Value));
    }

    /// <summary>
    ///     Validates the reasons and the words of the errors of the reader that YamlLint repeats to its users, so a
    ///     change of wording is seen here first.
    /// </summary>
    [Theory]
    [InlineData("a: 'x\n", "While scanning a quoted scalar, find unexpected end of stream.")]
    [InlineData("a: @b\n", "While scanning for the next token, find character that cannot start any token.")]
    [InlineData("a: b: c\n", "Mapping values are not allowed in this context.")]
    [InlineData("a: |\n  x\n y\n", "While parsing a block mapping, did not find expected key.")]
    [InlineData("%YAML 1.1#x\n---\n", "The YAML version must be followed by whitespace or a line break.")]
    [InlineData("a: \"\\q\"\n", "While parsing a quoted scalar, find unknown escape character.")]
    public void SharpYaml_Parser_SyntaxErrors_HaveTheReasonsThatYamlLintRepeats(string yaml, string reason)
    {
        // Arrange and Act: read until the failure
        var exception = Assert.ThrowsAny<YamlException>(() => ReadEvents(yaml));

        // Assert: the reason of the reader
        Assert.Equal(reason, exception.Reason);
    }

    /// <summary>
    ///     Pins that the reader rejects a control character and a tab where PyYAML does, and accepts the line separator
    ///     characters of YAML 1.1 as part of a scalar.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_ControlCharactersAndLineSeparators_FollowYaml12()
    {
        // Arrange and Act: a control character, and the next line, line separator and paragraph separator characters
        var control = Assert.ThrowsAny<YamlException>(() => ReadEvents("a: \u0001\n"));
        var separators = ReadScalars("a: b\u2028c\nd: e\u2029f\ng: h\u0085i\n").Select(s => s.Value).ToList();

        // Assert: the control character is rejected; the separators are text
        Assert.Equal("The input contains a character outside the YAML character set.", control.Reason);
        Assert.Equal(["a", "b\u2028c", "d", "e\u2029f", "g", "h\u0085i"], separators);
    }

    /// <summary>
    ///     Pins how the parser reads a block scalar at the end of the text when its last line holds only spaces beyond
    ///     the indentation and no line break ends it, which differs from libyaml and PyYAML (they read no line break).
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_BlockScalarEndingInSpacesWithoutLineBreak_HasAFinalLineBreak()
    {
        // Arrange and Act: the scalar of a text that ends in three spaces without a line break
        var value = ReadScalars("foo: |\n  x\n   ")[^1].Value;

        // Assert: the value ends with the space and a line break
        Assert.Equal("x\n \n", value);
    }

    /// <summary>
    ///     Validates that the parser gives the tag of a node as written, or resolved for the handles that are defined.
    /// </summary>
    [Fact]
    public void SharpYaml_Parser_Tags_AreResolved()
    {
        // Arrange and Act: a core tag, a local tag, and a tag of a handle that a directive defines
        var scalars = ReadScalars("%TAG !e! tag:x,2000:\n---\n[!!str a, !local b, !e!c d]\n");

        // Assert: the tags are resolved to the text that the node carries
        Assert.Equal(["tag:yaml.org,2002:str", "!local", "tag:x,2000:c"], scalars.Select(s => s.Tag));
    }

    /// <summary>
    ///     Validates the syntax tree of SharpYaml with trivia: the comments of a text, and the failure for a text that
    ///     is not valid YAML, which the verifier relies on.
    /// </summary>
    [Fact]
    public void SharpYaml_SyntaxTree_Trivia_GivesCommentsAndRejectsInvalidText()
    {
        // Arrange and Act: the comments of a text, and the parse of invalid text
        var tree = YamlSyntaxTree.Parse("# top\na: 1 # inline\n", new YamlSyntaxOptions { IncludeTrivia = true });
        var comments = tree.Tokens.Where(t => t.Kind == YamlSyntaxKind.CommentTrivia).Select(t => t.Text).ToList();
        var failure = Assert.ThrowsAny<YamlException>(() => YamlSyntaxTree.Parse("a: [1,\n", new YamlSyntaxOptions { IncludeTrivia = true }));

        // Assert: both comments, with their number signs, and a failure for the unclosed sequence
        Assert.Equal(["# top", "# inline"], comments);
        Assert.NotNull(failure);
    }

    /// <summary>
    ///     Validates the node model of SharpYaml that the verifier uses to drop keys of a configuration: loading,
    ///     removing a key by name, and writing the mapping back.
    /// </summary>
    [Fact]
    public void SharpYaml_YamlStream_RemoveKey_WritesTheRemainingMapping()
    {
        // Arrange: a configuration with an ignore pattern
        const string yaml = "extends: default\nignore: |\n  a\n  b\nrules:\n  comments: disable\n";

        // Act: load, remove the key, and write the mapping
        using var reader = new StringReader(yaml);
        var stream = YamlStream.Load(reader);
        var root = Assert.IsType<YamlMapping>(stream[0].Contents);
        root.Remove("ignore");
        using var writer = new StringWriter();
        root.WriteTo(writer);

        // Assert: the other keys remain, in order
        Assert.Equal("extends: default\nrules:\n  comments: disable", writer.ToString().ReplaceLineEndings("\n"));
    }
}
