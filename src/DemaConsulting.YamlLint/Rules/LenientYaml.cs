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
///     A copy of a text in which the continuation lines of flow collections and quoted scalars are indented far
///     enough for the YAML reader, and a comment after a flow mapping or a single-quoted scalar is separated from it,
///     with the means to map offsets and marks of the copy back to the text.
/// </summary>
/// <remarks>
///     <para>
///         The reader of YAML 1.2 that this library uses (SharpYaml) rejects a few layouts that the other readers of
///         the yamllint ecosystem (libyaml, PyYAML, YamlDotNet, and the readers of Go and Java) accept, and that are
///         common in real files: a flow collection whose content or closing indicator is on a line that is not
///         indented more than the block that holds it (<c>args: [</c> followed by <c>]</c> in the column of
///         <c>args</c>), a quoted scalar that continues on a line that is not indented more than its block
///         (<c>key: 'text</c> followed by <c>more'</c> in the column of <c>key</c>), and a comment that follows
///         the closing brace of a flow mapping or a single-quoted scalar without white space (<c>{a: 1}# note</c>).
///         A linter that reported those files as having a syntax error would reject text that yamllint accepts, so
///         the reader is given a copy in which the offending lines are indented by extra spaces, or a space is added
///         before the comment. The spaces do not change what the text means: the white space at the start of a line
///         inside a flow collection or a quoted scalar is not part of its value, and the white space before a
///         comment is not part of the value before it. Only what the old reader of this library, which was the
///         reader of libyaml, accepted is accepted: a plain scalar that is not indented, a double-quoted scalar
///         continued without indentation (unless a tab indents it), and a comment glued to anything else are still
///         errors.
///     </para>
///     <para>
///         The copy is made only when the reader rejects the text for one of these reasons, and the places are found
///         in one pass over the text by <see cref="LenientLayout"/>, so the work is proportional to the length of
///         the text: there is no loop of attempts. Every offset and mark of the reader maps back to the text through
///         <see cref="ToOriginal(int)"/> and <see cref="ToOriginal(Mark)"/>, each in a time that is logarithmic in
///         the number of added runs, so no consumer sees the copy. Instances are immutable and safe for concurrent use.
///     </para>
/// </remarks>
internal sealed class RelaxedText
{
    /// <summary>
    ///     The reason of the reader when a flow collection is not indented more than its block.
    /// </summary>
    internal const string FlowIndentReason =
        "Flow collection content and closing indicators must be indented more than the containing block.";

    /// <summary>
    ///     The reason of the reader when a quoted scalar continues on a line that is not indented more than its block.
    /// </summary>
    internal const string QuotedIndentReason = "A quoted scalar continuation must be indented.";

    /// <summary>
    ///     The reason of the reader when a comment follows a token without white space.
    /// </summary>
    internal const string GluedCommentReason = "A comment must be separated from the preceding token by whitespace.";

    /// <summary>
    ///     Whether characters of tags were replaced, which moves nothing.
    /// </summary>
    private readonly bool _substituted;

    /// <summary>
    ///     The reason of the reader when a tag holds a character that it does not accept.
    /// </summary>
    internal const string TagWhitespaceReason = "While scanning a tag, did not find expected whitespace or line break.";

    /// <summary>
    ///     The reason of the reader when a tag starts with an exclamation mark or a comma after its handle.
    /// </summary>
    internal const string TagUriReason = "While parsing a tag, did not find expected tag URI.";

    /// <summary>
    ///     The text that the reader reads.
    /// </summary>
    private readonly string _text;

    /// <summary>
    ///     The start of each run of added spaces in the copy, in order.
    /// </summary>
    private readonly int[] _starts;

    /// <summary>
    ///     The length of each run of added spaces.
    /// </summary>
    private readonly int[] _lengths;

    /// <summary>
    ///     The offset in the text where each run was added.
    /// </summary>
    private readonly int[] _originals;

    /// <summary>
    ///     The line, counting from 0, of each run.
    /// </summary>
    private readonly int[] _lines;

    /// <summary>
    ///     The column, counting from 0, where each run was added.
    /// </summary>
    private readonly int[] _columns;

    /// <summary>
    ///     The number of added spaces before each run.
    /// </summary>
    private readonly int[] _before;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RelaxedText"/> class.
    /// </summary>
    /// <param name="text">The text that the reader reads.</param>
    /// <param name="starts">The start of each run in the copy.</param>
    /// <param name="lengths">The length of each run.</param>
    /// <param name="originals">The offset in the text where each run was added.</param>
    /// <param name="lines">The line of each run.</param>
    /// <param name="columns">The column of each run.</param>
    /// <param name="substituted">Whether characters of tags were replaced.</param>
    private RelaxedText(string text, int[] starts, int[] lengths, int[] originals, int[] lines, int[] columns, bool substituted)
    {
        _substituted = substituted;
        _text = text;
        _starts = starts;
        _lengths = lengths;
        _originals = originals;
        _lines = lines;
        _columns = columns;
        _before = new int[starts.Length];
        for (var i = 1; i < starts.Length; i++)
        {
            _before[i] = _before[i - 1] + lengths[i - 1];
        }
    }

    /// <summary>
    ///     Gets the text that the reader reads: the text itself, or the copy with the added spaces.
    /// </summary>
    public string Text => _text;

    /// <summary>
    ///     Gets a value that tells whether spaces were added.
    /// </summary>
    public bool IsRelaxed => _starts.Length > 0 || _substituted;

    /// <summary>
    ///     Tells whether the reason of an error of the reader is one that a copy with more indentation, or with a space
    ///     before a comment, can cure.
    /// </summary>
    /// <param name="exception">The error of the reader.</param>
    /// <returns><see langword="true"/> for the indentation reasons, the reason of a comment without white space before it, and the reason of an alias key that the reader does not end before its colon.</returns>
    public static bool IsCurableError(YamlException exception) =>
        exception.Reason is FlowIndentReason or QuotedIndentReason or GluedCommentReason or TagWhitespaceReason or TagUriReason
        || (exception.Reason.StartsWith("While scanning a simple key", StringComparison.Ordinal)
            && exception.Reason.Contains("could not find expected ':'", StringComparison.Ordinal));

    /// <summary>
    ///     Gets the copy of a text to which nothing was added.
    /// </summary>
    /// <param name="text">The text. Must not be <see langword="null"/>.</param>
    /// <returns>The instance that maps every offset and mark to itself.</returns>
    public static RelaxedText None(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new RelaxedText(text, [], [], [], [], [], false);
    }

    /// <summary>
    ///     Makes the copy of a text that the reader accepts, as far as the layouts that are known allow it.
    /// </summary>
    /// <param name="text">The text that the reader rejected for one of the curable reasons. Must not be <see langword="null"/>.</param>
    /// <returns>The copy; it is not relaxed when no place was found.</returns>
    public static RelaxedText Create(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var added = LenientLayout.Plan(text, out var replaced);
        if (replaced.Count > 0)
        {
            // A character of a tag is replaced by a letter of the same length, so that no offset or mark moves
            var characters = text.ToCharArray();
            foreach (var offset in replaced)
            {
                characters[offset] = 'x';
            }

            text = new string(characters);
        }

        return Build(text, added, replaced.Count > 0);
    }

    /// <summary>
    ///     Maps an offset in the copy to the offset in the text.
    /// </summary>
    /// <param name="index">The offset in the copy.</param>
    /// <returns>The offset in the text; an offset in added spaces maps to the offset where they were added.</returns>
    public int ToOriginal(int index)
    {
        var run = RunAt(index);
        if (run < 0)
        {
            return index;
        }

        return index < _starts[run] + _lengths[run] ? _originals[run] : index - _before[run] - _lengths[run];
    }

    /// <summary>
    ///     Maps a mark of the reader in the copy to the mark in the text.
    /// </summary>
    /// <param name="mark">The mark in the copy.</param>
    /// <returns>The mark in the text, with its offset and column corrected for the spaces that were added.</returns>
    public Mark ToOriginal(Mark mark)
    {
        if (!IsRelaxed)
        {
            return mark;
        }

        // Only the column of a mark on the line of added spaces, behind them, changes
        var column = mark.Column;
        var run = RunAt(mark.Index);
        if (run >= 0 && _lines[run] == mark.Line)
        {
            if (mark.Index < _starts[run] + _lengths[run])
            {
                column = _columns[run];
            }
            else
            {
                var first = FirstRunOfLine(mark.Line);
                column = mark.Column - (_before[run] - _before[first]) - _lengths[run];
            }
        }

        return new Mark(ToOriginal(mark.Index), mark.Line, Math.Max(column, 0));
    }

    /// <summary>
    ///     Builds the copy of a text with spaces added.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="added">The number of spaces to add, by the offset in the text where they go, in ascending order.</param>
    /// <param name="substituted">Whether characters of tags were replaced in the text.</param>
    /// <returns>The copy.</returns>
    private static RelaxedText Build(string text, List<(int Offset, int Count)> added, bool substituted)
    {
        if (added.Count == 0)
        {
            return new RelaxedText(text, [], [], [], [], [], substituted);
        }

        long total = text.Length;
        foreach (var (_, count) in added)
        {
            total += count;
        }

        var builder = new System.Text.StringBuilder((int)Math.Min(total, int.MaxValue));
        var starts = new int[added.Count];
        var lengths = new int[added.Count];
        var originals = new int[added.Count];
        var lines = new int[added.Count];
        var columns = new int[added.Count];
        var position = 0;
        var line = 0;
        var lineStart = 0;
        var run = 0;
        foreach (var (original, length) in added)
        {
            // Count the line breaks up to the place where the spaces go
            for (var i = position; i < original; i++)
            {
                if (text[i] == '\n' || (text[i] == '\r' && (i + 1 >= text.Length || text[i + 1] != '\n')))
                {
                    line++;
                    lineStart = i + 1;
                }
            }

            builder.Append(text, position, original - position);
            starts[run] = builder.Length;
            lengths[run] = length;
            originals[run] = original;
            lines[run] = line;
            columns[run] = original - lineStart;
            builder.Append(' ', length);
            position = original;
            run++;
        }

        builder.Append(text, position, text.Length - position);
        return new RelaxedText(builder.ToString(), starts, lengths, originals, lines, columns, substituted);
    }

    /// <summary>
    ///     Finds the last run that starts at or before an offset in the copy.
    /// </summary>
    /// <param name="index">The offset.</param>
    /// <returns>The index of the run, or -1 when no run starts at or before the offset.</returns>
    private int RunAt(int index)
    {
        var low = 0;
        var high = _starts.Length - 1;
        var found = -1;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (_starts[middle] <= index)
            {
                found = middle;
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return found;
    }

    /// <summary>
    ///     Finds the first run that was added on a line.
    /// </summary>
    /// <param name="line">The line, counting from 0, which has at least one run.</param>
    /// <returns>The index of the first run of the line.</returns>
    private int FirstRunOfLine(int line)
    {
        var low = 0;
        var high = _lines.Length - 1;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_lines[middle] < line)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }
}

/// <summary>
///     The events of a text that the YAML parser reads, with the failure of the parser, if any, read through a
///     <see cref="RelaxedText"/> when the parser rejects the indentation of a flow collection or a quoted scalar.
/// </summary>
/// <remarks>
///     The events carry the marks of the text that the parser read, which is the copy of <see cref="Relaxed"/>; map
///     them with <see cref="RelaxedText.ToOriginal(Mark)"/>. The text is read with the line breaks of YAML 1.1 (see
///     <see cref="LineBreaks"/>), and the value of a block scalar that ends the text in white space without a line break
///     is the value that the readers of YAML 1.1 give. Instances are immutable and safe for concurrent use.
/// </remarks>
internal sealed class ParsedEvents
{
    /// <summary>
    ///     The message of the failure for a global tag that is not a valid URI, in the words that the parser used before.
    /// </summary>
    internal const string InvalidTagMessage = "Global tags must be valid URIs. (Parameter 'value')";

    /// <summary>
    ///     Initializes a new instance of the <see cref="ParsedEvents"/> class.
    /// </summary>
    /// <param name="events">The events that were read, up to the failure.</param>
    /// <param name="failure">The failure of the parser, or <see langword="null"/>.</param>
    /// <param name="relaxed">The text that the parser read.</param>
    private ParsedEvents(List<ParsingEvent> events, Exception? failure, RelaxedText relaxed)
    {
        Events = events;
        Failure = failure;
        Relaxed = relaxed;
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
    ///     Gets the text that the parser read, and the means to map its marks back to the text.
    /// </summary>
    public RelaxedText Relaxed { get; }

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
        var first = Parse(source);
        if (first.Failure is YamlException exception && RelaxedText.IsCurableError(exception))
        {
            var relaxed = RelaxedText.Create(source);
            if (relaxed.IsRelaxed)
            {
                var second = Parse(relaxed.Text);

                // The copy only removes the failures that the layouts cause: a failure of the copy before the first one
                // would be one that the spaces caused, and the first failure is the one to report
                if (second.Failure is not YamlException secondException
                    || relaxed.ToOriginal(secondException.Start.Index) >= exception.Start.Index)
                {
                    return Finish(second.Events, second.Failure, relaxed, relaxed.Text);
                }
            }
        }

        return Finish(first.Events, first.Failure, RelaxedText.None(source), source);
    }

    /// <summary>
    ///     Applies the rules that make the events agree with the readers before SharpYaml to what the parser read.
    /// </summary>
    /// <param name="events">The events that the parser read.</param>
    /// <param name="failure">The failure of the parser, or <see langword="null"/>.</param>
    /// <param name="relaxed">The text that the parser read.</param>
    /// <param name="text">The text that the parser read.</param>
    /// <returns>The events and the failure.</returns>
    private static ParsedEvents Finish(List<ParsingEvent> events, Exception? failure, RelaxedText relaxed, string text)
    {
        if (failure is null && FindLowIndentContinuation(events, text) is { } found)
        {
            return new ParsedEvents(events.GetRange(0, found.Count), found.Failure, relaxed);
        }

        return new ParsedEvents(AdjustEndOfText(events, text), failure, relaxed);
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
                        return (i, new YamlException(mark, mark, RelaxedText.FlowIndentReason));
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
