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

using SharpYaml;
using SharpYaml.Events;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Makes the text that the YAML reader reads agree with the line breaks of the reader that this library used
///     before SharpYaml.
/// </summary>
/// <remarks>
///     The next line (U+0085), line separator (U+2028), and paragraph separator (U+2029) characters are line breaks
///     for the readers of YAML 1.1 (libyaml, PyYAML, and YamlDotNet), and ordinary text for SharpYaml, which follows
///     YAML 1.2. A text that holds one is given to the reader with each of them replaced by a line feed, which is one
///     character like the original, so that every offset stays the same, while the lines and the layout that the reader
///     sees are the ones of the readers of YAML 1.1.
/// </remarks>
internal static class LineBreaks
{
    /// <summary>
    ///     Replaces the line breaks of YAML 1.1 that YAML 1.2 does not know by line feeds.
    /// </summary>
    /// <param name="text">The text. Must not be <see langword="null"/>.</param>
    /// <returns>The text itself when it holds none of them; otherwise a text of the same length.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public static string Normalize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.AsSpan().IndexOfAny('\u0085', '\u2028', '\u2029') < 0)
        {
            return text;
        }

        return string.Create(
            text.Length,
            text,
            static (span, source) =>
            {
                for (var i = 0; i < span.Length; i++)
                {
                    span[i] = source[i] is '\u0085' or '\u2028' or '\u2029' ? '\n' : source[i];
                }
            });
    }
}

/// <summary>
///     The events of a text that the YAML parser reads, with the failure of the parser, if any.
/// </summary>
/// <remarks>
///     The text is read once, as YAML 1.2 (SharpYaml): a layout that YAML 1.2 does not allow is a failure, even where the
///     readers of YAML 1.1 (libyaml, PyYAML) accept it. The events carry the marks of the text. Three rules keep what
///     the reader before SharpYaml did and cost one pass over the events: the next line, line separator, and paragraph
///     separator characters are line breaks (see <see cref="LineBreaks"/>), a plain scalar of a flow collection that
///     continues left of its block and a tag that touches punctuation are failures, and the value of a block scalar that
///     ends the text in white space without a line break is the value that the readers of YAML 1.1 give. Instances are
///     immutable and safe for concurrent use.
/// </remarks>
internal sealed class ParsedEvents
{
    /// <summary>
    ///     The reason of the parser when a flow collection is not indented more than its block.
    /// </summary>
    internal const string FlowIndentReason =
        "Flow collection content and closing indicators must be indented more than the containing block.";

    /// <summary>
    ///     The reason of the parser when a quoted scalar continues on a line that is not indented more than its block.
    /// </summary>
    internal const string QuotedIndentReason = "A quoted scalar continuation must be indented.";

    /// <summary>
    ///     The message of the failure for a global tag that is not a valid URI, in the words that the parser used before.
    /// </summary>
    internal const string InvalidTagMessage = "Global tags must be valid URIs. (Parameter 'value')";

    /// <summary>
    ///     Initializes a new instance of the <see cref="ParsedEvents"/> class.
    /// </summary>
    /// <param name="events">The events that were read, up to the failure.</param>
    /// <param name="failure">The failure of the parser, or <see langword="null"/>.</param>
    private ParsedEvents(List<ParsingEvent> events, Exception? failure)
    {
        Events = events;
        Failure = failure;
    }

    /// <summary>
    ///     Gets the events that were read, up to the failure.
    /// </summary>
    public IReadOnlyList<ParsingEvent> Events { get; }

    /// <summary>
    ///     Gets the failure of the parser: a <see cref="YamlException"/> with a position, or another exception for a
    ///     failure that has none; <see langword="null"/> when the parser read the whole text.
    /// </summary>
    public Exception? Failure { get; }

    /// <summary>
    ///     Reads all events of a text.
    /// </summary>
    /// <param name="text">The text. Must not be <see langword="null"/>.</param>
    /// <returns>The events and the failure; nothing is thrown for a text that is not well-formed YAML.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public static ParsedEvents Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var source = LineBreaks.Normalize(text);
        var (events, failure) = Parse(source);
        return Finish(events, failure, source);
    }

    /// <summary>
    ///     Applies the rules that make the events agree with the readers before SharpYaml to what the parser read.
    /// </summary>
    /// <param name="events">The events that the parser read.</param>
    /// <param name="failure">The failure of the parser, or <see langword="null"/>.</param>
    /// <param name="text">The text that the parser read.</param>
    /// <returns>The events and the failure.</returns>
    private static ParsedEvents Finish(List<ParsingEvent> events, Exception? failure, string text)
    {
        if (failure is null && FindLowIndentContinuation(events, text) is { } found)
        {
            return new ParsedEvents(events.GetRange(0, found.Count), found.Failure);
        }

        return new ParsedEvents(AdjustEndOfText(events, text), failure);
    }

    /// <summary>
    ///     Finds a plain scalar of a flow collection that continues on a line that is not indented more than the block
    ///     collection that holds the flow collection.
    /// </summary>
    /// <remarks>
    ///     The readers before SharpYaml rejected such a line, as they rejected a plain scalar that starts on it; SharpYaml
    ///     rejects the line that starts a token and accepts the line that continues a scalar. A scalar with a continuation
    ///     line has marks on different lines, so the events give the scalars to look at, and the block collections that
    ///     are open give the indentation.
    /// </remarks>
    /// <param name="events">The events that the parser read.</param>
    /// <param name="text">The text that the parser read.</param>
    /// <returns>The number of events before the scalar and the failure at the line, or <see langword="null"/> when there is none.</returns>
    private static (int Count, YamlException Failure)? FindLowIndentContinuation(List<ParsingEvent> events, string text)
    {
        var open = new List<(bool IsFlow, int Column)>();
        var flowDepth = 0;
        for (var i = 0; i < events.Count; i++)
        {
            switch (events[i])
            {
                case SequenceStart sequence:
                    open.Add((sequence.Style == YamlStyle.Flow, sequence.Start.Column));
                    flowDepth += sequence.Style == YamlStyle.Flow ? 1 : 0;
                    break;
                case MappingStart mapping:
                    open.Add((mapping.Style == YamlStyle.Flow, mapping.Start.Column));
                    flowDepth += mapping.Style == YamlStyle.Flow ? 1 : 0;
                    break;
                case SequenceEnd or MappingEnd when open.Count > 0:
                    flowDepth -= open[^1].IsFlow ? 1 : 0;
                    open.RemoveAt(open.Count - 1);
                    break;
                case Scalar { Style: ScalarStyle.Plain } scalar when flowDepth > 0 && scalar.Start.Line != scalar.End.Line:
                    var blockIndent = -1;
                    for (var j = open.Count - 1; j >= 0; j--)
                    {
                        if (!open[j].IsFlow)
                        {
                            blockIndent = open[j].Column;
                            break;
                        }
                    }

                    if (FindLowIndentLine(text, scalar, blockIndent) is { } mark)
                    {
                        return (i, new YamlException(mark, mark, FlowIndentReason));
                    }

                    break;
                default:
                    break;
            }
        }

        return null;
    }

    /// <summary>
    ///     Finds the first continuation line of a plain scalar that is not indented more than a column.
    /// </summary>
    /// <param name="text">The text that the parser read.</param>
    /// <param name="scalar">The plain scalar, which spans lines.</param>
    /// <param name="blockIndent">The column of the block collection that holds the flow collection, or -1.</param>
    /// <returns>The mark of the first character of the line, or <see langword="null"/> when every line is indented more.</returns>
    private static Mark? FindLowIndentLine(string text, Scalar scalar, int blockIndent)
    {
        var index = Math.Clamp(scalar.Start.Index, 0, text.Length);
        var end = Math.Clamp(scalar.End.Index, index, text.Length);
        var line = scalar.Start.Line;
        while (index < end)
        {
            var current = text[index++];
            if (current is not ('\n' or '\r'))
            {
                continue;
            }

            if (current == '\r' && index < end && text[index] == '\n')
            {
                index++;
            }

            line++;
            var spaces = 0;
            while (index + spaces < end && text[index + spaces] == ' ')
            {
                spaces++;
            }

            var next = index + spaces;
            if (next < end && text[next] is not ('\n' or '\r') && spaces <= blockIndent)
            {
                return new Mark(next, line, spaces);
            }
        }

        return null;
    }

    /// <summary>
    ///     Finds the failure that the readers before SharpYaml gave for a tag that has no node and that a comma and white
    ///     space, or a closing bracket or brace, follows directly.
    /// </summary>
    /// <param name="text">The text that the parser read.</param>
    /// <param name="scalar">The empty plain scalar that carries the tag.</param>
    /// <returns>The failure, or <see langword="null"/> when the tag is a verbatim tag or white space follows it.</returns>
    private static YamlException? FindTagPunctuation(string text, Scalar scalar)
    {
        var index = scalar.End.Index;
        if (index <= 0 || index >= text.Length || text[index - 1] == '>')
        {
            return null;
        }

        switch (text[index])
        {
            case '}':
                return new YamlException(scalar.Start, scalar.Start, "While scanning a tag, did not find expected whitespace, comma or line break.");
            case ']':
                return new YamlException(scalar.End, scalar.End, "While parsing a flow sequence, did not find expected ',' or ']'.");
            case ',' when index + 1 < text.Length && text[index + 1] is ' ' or '\t' or '#':
                var mark = new Mark(index + 1, scalar.End.Line, scalar.End.Column + 1);
                return new YamlException(mark, mark, "Unexpected comma at end of tag.");
            default:
                return null;
        }
    }

    /// <summary>
    ///     Determines whether a tag is a valid URI, which a global tag must be; a local tag, which starts with an
    ///     exclamation mark, is whatever its text says.
    /// </summary>
    /// <remarks>
    ///     The YAML parser that this library used before SharpYaml rejected a global tag that is not a valid URI, such
    ///     as <c>!&lt;$:?&gt;</c> or <c>!&lt;a:b:c&gt;</c>, and the text is not well-formed YAML for the linter either.
    ///     It accepted every local tag, such as <c>!Rain::Embed</c> of CloudFormation templates.
    /// </remarks>
    /// <param name="tag">The tag, with its handle resolved; may be empty.</param>
    /// <returns><see langword="true"/> when the tag is empty, local, or a relative or absolute URI.</returns>
    public static bool IsValidTag(string tag) =>
        (tag.Length > 0 && tag[0] == '!') || Uri.IsWellFormedUriString(tag, UriKind.RelativeOrAbsolute);

    /// <summary>
    ///     Parses a text once.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The events and the failure.</returns>
    private static (List<ParsingEvent> Events, Exception? Failure) Parse(string text)
    {
        var events = new List<ParsingEvent>();
        try
        {
            using var reader = new StringReader(text);
            var parser = Parser.CreateParser(reader, TokenFailure.MaxNestingDepth);
            while (parser.MoveNext())
            {
                var current = parser.Current!;

                // The parser does not check what a tag says; a tag that is not a URI is a failure, as for readers that do
                if (current is NodeEvent { Tag: { Length: > 0 } tag } && !IsValidTag(tag))
                {
                    throw new InvalidOperationException(InvalidTagMessage);
                }

                // The readers before SharpYaml did not accept a tag without a node that a comma and white space, or a
                // closing brace, follows directly
                if (current is Scalar { Value.Length: 0, Style: ScalarStyle.Plain, Tag.Length: > 0 } tagOnly
                    && FindTagPunctuation(text, tagOnly) is { } tagFailure)
                {
                    throw tagFailure;
                }

                events.Add(current);
            }
        }
        catch (Exception exception) when (TokenFailure.IsParserFailure(exception))
        {
            return (events, exception);
        }

        return (events, null);
    }

    /// <summary>
    ///     Gives the last block scalar the value that the readers of YAML 1.1 give when the text ends in a line that
    ///     holds only spaces and has no line break.
    /// </summary>
    /// <remarks>
    ///     SharpYaml ends such a line with a line break of its own, so the value of the scalar has one line break more
    ///     than the value that libyaml, PyYAML, and YamlDotNet read: <c>"a\n \n"</c> for <c>key: |</c>, <c>  a</c>, and
    ///     a line of three spaces, where the others read <c>"a\n "</c>. The line break is taken off when the scalar keeps
    ///     its trailing line breaks (<c>|+</c>), whatever the number of spaces, and for the other scalars when the spaces
    ///     go beyond the indentation of the scalar. The indentation is the one of an indentation indicator, or of the
    ///     first line with text; a scalar that holds no line with text, and every other text, are left alone.
    /// </remarks>
    /// <param name="events">The events that were read.</param>
    /// <param name="text">The text that was read.</param>
    /// <returns>The events, with the last scalar replaced when its value changes.</returns>
    private static List<ParsingEvent> AdjustEndOfText(List<ParsingEvent> events, string text)
    {
        if (!TryFindTrailingScalar(events, text, true, out var index, out var scalar, out var trailing, out var indentation, out var keep))
        {
            return events;
        }

        // The value differs from the one of the readers before SharpYaml for a scalar that keeps its line breaks, and for
        // the others when the spaces go beyond the indentation of the scalar
        if (!keep && (indentation < 0 || trailing <= indentation))
        {
            return events;
        }

        var adjusted = new Scalar(
            scalar.Anchor,
            scalar.Tag,
            scalar.Value[..^1],
            scalar.Style,
            scalar.IsPlainImplicit,
            scalar.IsQuotedImplicit,
            scalar.Start,
            scalar.End);
        var result = new List<ParsingEvent>(events) { [index] = adjusted };
        return result;
    }

    /// <summary>
    ///     Determines whether the text ends in a block scalar whose last line holds only spaces, without a line break, and
    ///     the spaces go beyond the indentation of the scalar, which is when the readers before SharpYaml ended the
    ///     scalar at the end of the text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when the last line belongs to the block scalar for those readers.</returns>
    internal static bool EndsInDeepSpaces(string text)
    {
        var events = new List<ParsingEvent>(Read(text).Events);
        return TryFindTrailingScalar(events, text, false, out _, out _, out var trailing, out var indentation, out _)
            && indentation >= 0 && trailing > indentation;
    }

    /// <summary>
    ///     Finds the last block scalar when the text ends in a line of only spaces without a line break.
    /// </summary>
    /// <param name="events">The events that were read.</param>
    /// <param name="text">The text that was read.</param>
    /// <param name="requireBreak">Whether the value of the scalar has to end in a line break.</param>
    /// <param name="index">Receives the index of the scalar in the events.</param>
    /// <param name="scalar">Receives the scalar.</param>
    /// <param name="trailing">Receives the number of spaces of the last line.</param>
    /// <param name="indentation">Receives the indentation of the scalar, or -1 when no line has text.</param>
    /// <param name="keep">Receives whether the scalar keeps its trailing line breaks.</param>
    /// <returns><see langword="true"/> when such a scalar was found.</returns>
    private static bool TryFindTrailingScalar(
        List<ParsingEvent> events,
        string text,
        bool requireBreak,
        out int index,
        out Scalar scalar,
        out int trailing,
        out int indentation,
        out bool keep)
    {
        index = -1;
        scalar = null!;
        trailing = 0;
        indentation = 0;
        keep = false;
        if (events.Count == 0 || text.Length == 0 || text[^1] is '\n' or '\r')
        {
            return false;
        }

        var lastLineStart = text.AsSpan().LastIndexOfAny('\n', '\r') + 1;
        trailing = text.Length - lastLineStart;
        if (trailing == 0 || text.AsSpan(lastLineStart).Trim(' ').Length != 0)
        {
            return false;
        }

        index = events.Count - 1;
        while (index >= 0 && events[index] is not Scalar)
        {
            index--;
        }

        if (index < 0
            || events[index] is not Scalar { Style: ScalarStyle.Literal or ScalarStyle.Folded } found
            || found.End.Index < lastLineStart
            || (requireBreak && !found.Value.EndsWith('\n')))
        {
            return false;
        }

        scalar = found;

        // The column of the block collection that holds the scalar gives the indentation that an indicator adds to
        var owner = -1;
        var open = new List<(bool IsFlow, int Column)>();
        for (var i = 0; i < index; i++)
        {
            switch (events[i])
            {
                case SequenceStart sequence:
                    open.Add((sequence.Style == YamlStyle.Flow, sequence.Start.Column));
                    break;
                case MappingStart mapping:
                    open.Add((mapping.Style == YamlStyle.Flow, mapping.Start.Column));
                    break;
                case SequenceEnd or MappingEnd when open.Count > 0:
                    open.RemoveAt(open.Count - 1);
                    break;
                default:
                    break;
            }
        }

        if (open.Count > 0)
        {
            owner = open[^1].Column;
        }

        return TryReadBlockScalarLayout(text, scalar.Start.Index, lastLineStart, owner, out indentation, out keep);
    }

    /// <summary>
    ///     Reads the header and the first line with text of a block scalar.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The offset where the scalar starts, at its properties or its indicator.</param>
    /// <param name="lastLineStart">The offset where the last line of the text starts.</param>
    /// <param name="owner">The column of the block collection that holds the scalar, or -1.</param>
    /// <param name="indentation">Receives the indentation of the lines of the scalar, or -1 when no line has text.</param>
    /// <param name="keep">Receives whether the header keeps the trailing line breaks.</param>
    /// <returns><see langword="true"/> when the header was found.</returns>
    private static bool TryReadBlockScalarLayout(string text, int start, int lastLineStart, int owner, out int indentation, out bool keep)
    {
        indentation = 0;
        keep = false;
        var digit = 0;
        var index = start;
        while (index < lastLineStart && text[index] is not ('|' or '>' or '\n' or '\r'))
        {
            index++;
        }

        if (index >= lastLineStart || text[index] is '\n' or '\r')
        {
            return false;
        }

        index++;
        while (index < text.Length && text[index] is not ('\n' or '\r' or ' ' or '\t' or '#'))
        {
            if (text[index] is >= '1' and <= '9')
            {
                digit = text[index] - '0';
            }

            keep |= text[index] == '+';
            index++;
        }

        if (digit > 0)
        {
            indentation = owner >= 0 ? owner + digit : digit;
            return true;
        }

        // The header ends at the line break; the first line with text after it gives the indentation
        indentation = FirstTextIndentation(text, index, lastLineStart);
        return true;
    }

    /// <summary>
    ///     Finds the indentation of the first line with text of a block scalar.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="header">The offset in the header of the scalar.</param>
    /// <param name="lastLineStart">The offset where the last line of the text starts.</param>
    /// <returns>The number of spaces that start the first line with text, or -1 when no line has text, which needs no indentation for a scalar that keeps its line breaks and changes no value for the others.</returns>
    private static int FirstTextIndentation(string text, int header, int lastLineStart)
    {
        var index = header;
        while (index < lastLineStart && text[index] is not ('\n' or '\r'))
        {
            index++;
        }

        while (index < lastLineStart)
        {
            while (index < lastLineStart && text[index] is '\n' or '\r')
            {
                index++;
            }

            var spaces = 0;
            while (index < lastLineStart && text[index] == ' ')
            {
                index++;
                spaces++;
            }

            if (index < lastLineStart && text[index] is not ('\n' or '\r' or '\t'))
            {
                return spaces;
            }

            while (index < lastLineStart && text[index] is not ('\n' or '\r'))
            {
                index++;
            }
        }

        return -1;
    }
}
