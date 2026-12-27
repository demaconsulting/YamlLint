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
using SharpYaml.Tokens;

namespace DemaConsulting.YamlLint.Rules;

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
///         The copy is made only when the reader rejects the text for one of these reasons, and only the places that the
///         reader names are touched. Every offset and mark of the reader maps back to the
///         text through <see cref="ToOriginal(int)"/> and <see cref="ToOriginal(Mark)"/>, so no consumer sees the
///         copy. The number of attempts is bounded, so a text with an enormous number of such places is still reported
///         with the error of the reader after that. Instances are immutable and safe for concurrent use.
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
    ///     The most attempts that are made to make the reader accept a text; each attempt cures one place, so the bound
    ///     is the number of places that a text may have, and beyond it the failure of the reader is reported as it is.
    /// </summary>
    private const int MaxAttempts = 10_000;

    /// <summary>
    ///     The most spaces that are added to one line.
    /// </summary>
    private const int MaxSpacesPerLine = 512;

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
    private RelaxedText(string text, int[] starts, int[] lengths, int[] originals, int[] lines, int[] columns)
    {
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
    public bool IsRelaxed => _starts.Length > 0;

    /// <summary>
    ///     Tells whether the reason of an error of the reader is one that a copy with more indentation, or with a space
    ///     before a comment, can cure.
    /// </summary>
    /// <param name="exception">The error of the reader.</param>
    /// <returns><see langword="true"/> for the indentation reasons and the reason of a comment without white space before it.</returns>
    public static bool IsCurableError(YamlException exception) =>
        exception.Reason is FlowIndentReason or QuotedIndentReason or GluedCommentReason
        || IsMissingKeyValueReason(exception.Reason);

    /// <summary>
    ///     Tells whether the reason of an error of the reader is the one for a possible key that is not followed by a colon,
    ///     which an alias that ends in its colon causes.
    /// </summary>
    /// <param name="reason">The reason of the error.</param>
    /// <returns><see langword="true"/> for the reason of a simple key without its colon.</returns>
    private static bool IsMissingKeyValueReason(string reason) =>
        reason.StartsWith("While scanning a simple key", StringComparison.Ordinal)
        && reason.Contains("could not find expected ':'", StringComparison.Ordinal);

    /// <summary>
    ///     Gets the copy of a text to which nothing was added.
    /// </summary>
    /// <param name="text">The text. Must not be <see langword="null"/>.</param>
    /// <returns>The instance that maps every offset and mark to itself.</returns>
    public static RelaxedText None(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new RelaxedText(text, [], [], [], [], []);
    }

    /// <summary>
    ///     Makes the copy of a text that the reader accepts, as far as the indentation of the lines allows it.
    /// </summary>
    /// <param name="text">The text that the reader rejected for an indentation reason. Must not be <see langword="null"/>.</param>
    /// <returns>The copy; it is not relaxed when nothing can be added where the reader names a place.</returns>
    public static RelaxedText Create(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        // The spaces to add, by the offset in the text where they go
        var added = new SortedDictionary<int, int>();
        var relaxed = Build(text, added);
        var previousError = -1;
        var repeats = 0;
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var failure = Probe(relaxed.Text, out var outerFlow);
            if (failure is null || !IsCurableError(failure))
            {
                return relaxed;
            }

            var errorIndex = relaxed.ToOriginal(failure.Start.Index);
            repeats = errorIndex == previousError ? repeats + 1 : 0;
            previousError = errorIndex;
            if (!AddSpaces(relaxed, failure, outerFlow, repeats, added))
            {
                return relaxed;
            }

            relaxed = Build(text, added);
        }

        return relaxed;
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
        for (var i = 0; i < _starts.Length; i++)
        {
            if (_lines[i] != mark.Line)
            {
                continue;
            }

            if (mark.Index >= _starts[i] + _lengths[i])
            {
                column -= _lengths[i];
            }
            else if (mark.Index >= _starts[i])
            {
                column = _columns[i];
                break;
            }
        }

        return new Mark(ToOriginal(mark.Index), mark.Line, Math.Max(column, 0));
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
    ///     Builds the copy of a text with spaces added.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="added">The number of spaces to add, by the offset in the text where they go.</param>
    /// <returns>The copy.</returns>
    private static RelaxedText Build(string text, SortedDictionary<int, int> added)
    {
        if (added.Count == 0)
        {
            return new RelaxedText(text, [], [], [], [], []);
        }

        var builder = new System.Text.StringBuilder(text.Length + added.Values.Sum());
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
        return new RelaxedText(builder.ToString(), starts, lengths, originals, lines, columns);
    }

    /// <summary>
    ///     Scans a text until the reader fails, and notes where the outermost flow collection at the failure started.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="outerFlow">Receives the line and the column of the start of the outermost open flow collection, or -1.</param>
    /// <returns>The failure of the reader, or <see langword="null"/> when it reads the whole text.</returns>
    private static YamlException? Probe(string text, out (int Line, int Column) outerFlow)
    {
        outerFlow = (-1, -1);
        var depth = 0;
        try
        {
            using var reader = new StringReader(text);
            var scanner = new Scanner<LookAheadBuffer>(new LookAheadBuffer(reader, Scanner<LookAheadBuffer>.MaxBufferLength));
            while (scanner.MoveNext())
            {
                switch (scanner.Current)
                {
                    case FlowSequenceStart or FlowMappingStart:
                        if (depth++ == 0)
                        {
                            outerFlow = (scanner.Current.Start.Line, scanner.Current.Start.Column);
                        }

                        break;
                    case FlowSequenceEnd or FlowMappingEnd:
                        if (--depth <= 0)
                        {
                            depth = 0;
                            outerFlow = (-1, -1);
                        }

                        break;
                }
            }
        }
        catch (YamlException exception)
        {
            return exception;
        }
        catch (Exception exception) when (TokenFailure.IsParserFailure(exception))
        {
            return null;
        }

        return null;
    }

    /// <summary>
    ///     Adds the spaces that cure an indentation error of the reader.
    /// </summary>
    /// <param name="relaxed">The copy that the reader rejected.</param>
    /// <param name="failure">The error.</param>
    /// <param name="outerFlow">The line and the column of the start of the outermost open flow collection at the error, or -1.</param>
    /// <param name="repeats">How many times the error has come at the same place in a row.</param>
    /// <param name="added">The spaces to add, by the offset of the start of the line in the text; updated.</param>
    /// <returns><see langword="true"/> when spaces were added; <see langword="false"/> when the error cannot be cured this way.</returns>
    private static bool AddSpaces(
        RelaxedText relaxed,
        YamlException failure,
        (int Line, int Column) outerFlow,
        int repeats,
        SortedDictionary<int, int> added)
    {
        var text = relaxed.Text;
        var errorIndex = Math.Clamp(failure.Start.Index, 0, text.Length);
        var extra = Math.Min(1 << Math.Min(repeats, 9), MaxSpacesPerLine);
        if (IsMissingKeyValueReason(failure.Reason))
        {
            // An alias that is a key and is followed directly by its colon: the readers that were used before end the
            // name of the alias before the colon, and so does PyYAML; a space does the same here
            var colon = FindAliasColon(text, errorIndex);
            return repeats == 0 && colon >= 0 && Add(relaxed, colon, 1, added);
        }
        if (failure.Reason == GluedCommentReason)
        {
            // Only after the closing brace of a flow mapping or a single-quoted scalar: the readers that were used
            // before take such a comment, and reject it after any other token
            return repeats == 0 && errorIndex > 0 && errorIndex < text.Length && text[errorIndex] == '#'
                && text[errorIndex - 1] is '}' or '\'' && Add(relaxed, errorIndex, 1, added);
        }

        if (failure.Reason == QuotedIndentReason)
        {
            return AddToContinuationLines(relaxed, errorIndex, failure.Start.Column, repeats, added);
        }

        // A flow collection: the token that the reader names has to be the first on its line, in a collection that
        // started on an earlier line. The readers of the ecosystem accept the closing indicator, a comma, a quoted
        // scalar, an alias, an anchor, a tag, and a question mark at any indentation, and the start of a nested
        // collection at the indentation of its block; they reject a plain scalar (and anything else) that is not
        // indented more than the block
        var lineStart = LineStart(text, errorIndex);
        if (errorIndex >= text.Length || outerFlow.Column < 0 || outerFlow.Line >= failure.Start.Line
            || !IsBlankBetween(text, lineStart, errorIndex))
        {
            return false;
        }

        var indent = errorIndex - lineStart;
        switch (text[errorIndex])
        {
            case ']' or '}' or '"' or '\'' or ',' or '*' or '&' or '!' or '?':
                var wanted = Math.Max(outerFlow.Column - indent, 0) + (repeats > 0 ? extra : 0);
                return Add(relaxed, lineStart, Math.Max(wanted, 1), added);
            case '[' or '{':
                // One space makes the reader accept the collection exactly when it starts at the indentation of the block
                return repeats == 0 && Add(relaxed, lineStart, 1, added);
            default:
                return false;
        }
    }

    /// <summary>
    ///     Adds spaces to the continuation lines of a quoted scalar that the reader rejects.
    /// </summary>
    /// <remarks>
    ///     A single-quoted scalar is accepted by the readers of the ecosystem on any continuation line, so each line
    ///     that is not indented as far as the scalar starts gets the missing spaces. A double-quoted scalar is accepted
    ///     only when the continuation line is indented more than its block, counting each tab of the white space at
    ///     the start of the line as one column, which the reader does not: a line gets one space for each tab, so that
    ///     the reader accepts the line exactly when the other readers do.
    /// </remarks>
    /// <param name="relaxed">The copy that the reader rejected.</param>
    /// <param name="start">The offset of the opening quote in the copy.</param>
    /// <param name="column">The column of the opening quote in the copy.</param>
    /// <param name="repeats">How many times the error has come at the same place in a row; more spaces are added each time.</param>
    /// <param name="added">The spaces to add, by the offset of the start of the line in the text; updated.</param>
    /// <returns><see langword="true"/> when spaces were added.</returns>
    private static bool AddToContinuationLines(
        RelaxedText relaxed,
        int start,
        int column,
        int repeats,
        SortedDictionary<int, int> added)
    {
        var text = relaxed.Text;
        if (start >= text.Length || text[start] is not ('\'' or '"'))
        {
            return false;
        }

        var quote = text[start];
        var changed = false;
        var index = start + 1;
        var target = column + (repeats > 0 ? Math.Min(1 << Math.Min(repeats, 9), MaxSpacesPerLine) : 0);
        while (index < text.Length)
        {
            var current = text[index];
            if (quote == '"' && current == '\\')
            {
                index += 2;
                continue;
            }

            if (current == quote)
            {
                if (quote == '\'' && index + 1 < text.Length && text[index + 1] == '\'')
                {
                    index += 2;
                    continue;
                }

                break;
            }

            if (current is '\n' or '\r')
            {
                if (current == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }

                index++;
                var lineStart = index;
                var spaces = 0;
                while (index < text.Length && text[index] == ' ')
                {
                    index++;
                    spaces++;
                }

                var blanks = spaces;
                while (index < text.Length && text[index] is ' ' or '\t')
                {
                    index++;
                    blanks++;
                }

                // A blank line is an empty line of the scalar; the line that ends the scalar is checked as well
                if (index >= text.Length || text[index] is '\n' or '\r')
                {
                    continue;
                }

                // The spaces that this line got already are not part of its text
                added.TryGetValue(relaxed.ToOriginal(lineStart), out var known);
                var wanted = quote == '\'' ? target - spaces : blanks - known - spaces;
                if (wanted > 0)
                {
                    changed |= Add(relaxed, lineStart, wanted, added, increase: true);
                }

                continue;
            }

            index++;
        }

        return changed;
    }

    /// <summary>
    ///     Finds the colon that ends an alias that is a key, before the place where the reader gave up on the key.
    /// </summary>
    /// <remarks>
    ///     The reader takes the colon after <c>*name</c> as part of the name, so it does not find the colon that the key
    ///     needs; the key is on a line before the place of the error, and is searched for backwards over at most a few
    ///     lines.
    /// </remarks>
    /// <param name="text">The text that the reader rejected.</param>
    /// <param name="errorIndex">The offset where the reader reports the error.</param>
    /// <returns>The offset of the colon, or -1 when no alias is directly followed by a colon before the error.</returns>
    private static int FindAliasColon(string text, int errorIndex)
    {
        var lowest = Math.Max(0, errorIndex - 4096);
        for (var i = Math.Min(errorIndex, text.Length) - 1; i > lowest; i--)
        {
            if (text[i] != ':' || (i + 1 < text.Length && text[i + 1] is not (' ' or '\t' or '\r' or '\n')))
            {
                continue;
            }

            // The name of the alias: no white space and no flow indicator between the asterisk and the colon
            var start = i - 1;
            while (start >= 0 && text[start] is not (' ' or '\t' or '\r' or '\n' or ',' or '[' or ']' or '{' or '}' or '*'))
            {
                start--;
            }

            if (start >= 0 && start < i - 1 && text[start] == '*'
                && (start == 0 || text[start - 1] is ' ' or '\t' or '\r' or '\n' or ',' or '[' or '{'))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    ///     Adds spaces at the start of a line.
    /// </summary>
    /// <param name="relaxed">The copy, to find the offset in the text.</param>
    /// <param name="lineStart">The offset of the start of the line in the copy.</param>
    /// <param name="spaces">The number of spaces to add.</param>
    /// <param name="added">The spaces to add, by the offset of the start of the line in the text; updated.</param>
    /// <param name="increase">Whether the spaces are added to those that the line has already (otherwise the line gets at least that many).</param>
    /// <returns><see langword="true"/> when the line got more spaces than it had; <see langword="false"/> at the limit.</returns>
    private static bool Add(RelaxedText relaxed, int lineStart, int spaces, SortedDictionary<int, int> added, bool increase = false)
    {
        var original = relaxed.ToOriginal(lineStart);
        added.TryGetValue(original, out var known);
        var total = increase || known == 0 ? known + spaces : known + Math.Max(spaces, 1);
        if (total > MaxSpacesPerLine || total <= known)
        {
            return false;
        }

        added[original] = total;
        return true;
    }

    /// <summary>
    ///     Finds the start of the line that holds an offset.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The offset.</param>
    /// <returns>The offset after the last line break before <paramref name="index"/>, or 0.</returns>
    private static int LineStart(string text, int index)
    {
        var start = index;
        while (start > 0 && text[start - 1] is not ('\n' or '\r'))
        {
            start--;
        }

        return start;
    }

    /// <summary>
    ///     Determines whether only spaces lie between two offsets.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="from">The first offset.</param>
    /// <param name="to">The offset after the last one.</param>
    /// <returns><see langword="true"/> when every character is a space.</returns>
    private static bool IsBlankBetween(string text, int from, int to)
    {
        for (var i = from; i < to; i++)
        {
            if (text[i] != ' ')
            {
                return false;
            }
        }

        return true;
    }
}

/// <summary>
///     The events of a text that the YAML parser reads, with the failure of the parser, if any, read through a
///     <see cref="RelaxedText"/> when the parser rejects the indentation of a flow collection or a quoted scalar.
/// </summary>
/// <remarks>
///     The events carry the marks of the text that the parser read, which is the copy of <see cref="Relaxed"/>; map
///     them with <see cref="RelaxedText.ToOriginal(Mark)"/>. Instances are immutable and safe for concurrent use.
/// </remarks>
internal sealed class ParsedEvents
{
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

        var first = Parse(text);
        if (first.Failure is YamlException exception && RelaxedText.IsCurableError(exception))
        {
            var relaxed = RelaxedText.Create(text);
            if (relaxed.IsRelaxed)
            {
                var second = Parse(relaxed.Text);
                return new ParsedEvents([.. second.Events], second.Failure, relaxed);
            }
        }

        return new ParsedEvents([.. first.Events], first.Failure, RelaxedText.None(text));
    }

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
    ///     The message of the failure for a global tag that is not a valid URI, in the words that the parser used before.
    /// </summary>
    internal const string InvalidTagMessage = "Global tags must be valid URIs. (Parameter 'value')";
}
