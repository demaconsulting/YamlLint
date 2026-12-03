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

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Plans the edits that shorten a line that is longer than the limit of the <c>line-length</c> rule, without
///     changing the data that the YAML loads to.
/// </summary>
/// <remarks>
///     <para>
///         The planner looks at what the line is and picks the gentlest way to shorten it, in this order: a comment
///         on a line of its own is re-wrapped (<see cref="CommentWrapper"/>); the text of a folded block scalar is
///         wrapped at its single spaces; a comment behind content moves to a line of its own above the content
///         when the content alone fits; a flow collection is broken after commas; a plain or quoted scalar is
///         broken at its single spaces, and a value that does not fit behind its key moves to the next line,
///         indented. When that cannot make the lines fit (a word longer than the limit, for a rule that does not
///         accept such words) or the text is the content of a literal block scalar, the value is rewritten as a
///         double-quoted scalar with escaped line breaks (<see cref="QuotedScalarWriter"/>). A line that is none
///         of these, such as a key that is too long or a long alias, has no fix.
///     </para>
///     <para>
///         The breaks are only placed at a single space between two words, so that the value that a scalar loads
///         to stays the same: a loader folds one line break into one space. Only lines over the limit change. An
///         instance reads the document once when it is created and is then used for the long lines of that
///         document; it is not safe for concurrent use.
///     </para>
/// </remarks>
internal sealed class LineWrapPlanner
{
    /// <summary>
    ///     The width of the shortest first line that is worth keeping a scalar behind its key for.
    /// </summary>
    private const int MinimumFirstLine = 6;

    /// <summary>
    ///     The number of spaces by which a scalar is indented relative to its key.
    /// </summary>
    private const int ScalarIndent = 2;

    /// <summary>
    ///     The document.
    /// </summary>
    private readonly SourceDocument _document;

    /// <summary>
    ///     The longest allowed line, in code points.
    /// </summary>
    private readonly int _max;

    /// <summary>
    ///     Tells whether the rule accepts a line that is longer than the limit.
    /// </summary>
    private readonly Func<string, bool> _isAccepted;

    /// <summary>
    ///     The line terminator that the document uses.
    /// </summary>
    private readonly string _newLine;

    /// <summary>
    ///     The tokens of the document.
    /// </summary>
    private readonly IReadOnlyList<SourceToken> _tokens;

    /// <summary>
    ///     The comments that stand on a line of their own, by line number.
    /// </summary>
    private readonly Dictionary<int, SourceComment> _ownLineComments = [];

    /// <summary>
    ///     The comments that follow content on their line, by line number.
    /// </summary>
    private readonly Dictionary<int, SourceComment> _inlineComments = [];

    /// <summary>
    ///     The indexes of the tokens that have text on a line, by line number.
    /// </summary>
    private readonly Dictionary<int, List<int>> _tokensByLine = [];

    /// <summary>
    ///     The block scalars of the document.
    /// </summary>
    private readonly List<(int Index, SourceToken Token)> _blockScalars = [];

    /// <summary>
    ///     The number of open flow collections after each token.
    /// </summary>
    private readonly int[] _flowDepthAfter;

    /// <summary>
    ///     The values of the scalars, by the offset where the scalar ends; read when first needed.
    /// </summary>
    private Dictionary<int, ScalarValue>? _scalarValues;

    /// <summary>
    ///     Initializes a new instance of the <see cref="LineWrapPlanner"/> class.
    /// </summary>
    /// <param name="document">The document whose lines are planned. Must not be <see langword="null"/>.</param>
    /// <param name="max">The longest allowed line, in code points.</param>
    /// <param name="isAccepted">Tells whether the rule accepts a line of the given text although it is too long. Must not be <see langword="null"/>.</param>
    /// <param name="newLine">The line terminator to write. Must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public LineWrapPlanner(SourceDocument document, int max, Func<string, bool> isAccepted, string newLine)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(isAccepted);
        ArgumentNullException.ThrowIfNull(newLine);

        _document = document;
        _max = max;
        _isAccepted = isAccepted;
        _newLine = newLine;

        var stream = document.Tokens;
        _tokens = stream.Tokens;
        foreach (var comment in stream.Comments)
        {
            (comment.IsInline ? _inlineComments : _ownLineComments)[comment.Start.Line] = comment;
        }

        // Index the tokens by the lines they have text on, and count the open flow collections
        _flowDepthAfter = new int[_tokens.Count];
        var depth = 0;
        for (var i = 0; i < _tokens.Count; i++)
        {
            var token = _tokens[i];
            depth = token.Kind switch
            {
                TokenKind.FlowSequenceStart or TokenKind.FlowMappingStart => depth + 1,
                TokenKind.FlowSequenceEnd or TokenKind.FlowMappingEnd => Math.Max(0, depth - 1),
                _ => depth
            };
            _flowDepthAfter[i] = depth;

            if (token.IsBlockScalar)
            {
                _blockScalars.Add((i, token));
            }
            else if (token.End.Index > token.Start.Index || token.Kind is TokenKind.FlowSequenceEnd or TokenKind.FlowMappingEnd)
            {
                for (var line = token.Start.Line; line <= Math.Max(token.Start.Line, token.End.Line); line++)
                {
                    if (!_tokensByLine.TryGetValue(line, out var list))
                    {
                        list = [];
                        _tokensByLine[line] = list;
                    }

                    list.Add(i);
                }
            }
        }
    }

    /// <summary>
    ///     Plans the edits that shorten a line.
    /// </summary>
    /// <param name="line">The line that is longer than the limit and is not accepted. Must not be <see langword="null"/>.</param>
    /// <returns>The edits that shorten the line, which belong together; empty when the line has no fix.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="line"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<TextEdit> Plan(SourceLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        // A comment on a line of its own is prose to re-wrap
        if (_ownLineComments.ContainsKey(line.Number))
        {
            var edit = CommentWrapper.Plan(_document, _ownLineComments, line, _max, _newLine, _isAccepted);
            return edit is null ? [] : [edit.Value];
        }

        // The content of a block scalar is the value itself
        var block = _blockScalars.FirstOrDefault(entry =>
            entry.Token.Start.Line < line.Number && line.StartIndex < entry.Token.End.Index);
        return block.Token is not null ? PlanBlockScalar(line, block.Index, block.Token) : PlanContent(line);
    }

    /// <summary>
    ///     Plans the rewrite of a scalar that spans lines as a double-quoted scalar with escaped line breaks, for a
    ///     fix that cannot keep its form, such as the removal of whitespace that is part of its text.
    /// </summary>
    /// <param name="token">The scalar token. Must not be <see langword="null"/>.</param>
    /// <returns>The edits; empty when the value cannot be rewritten.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="token"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<TextEdit> PlanScalarRewrite(SourceToken token)
    {
        ArgumentNullException.ThrowIfNull(token);

        var index = LastTokenBefore(token.Start.Index + 1);
        if (index < 0 || _tokens[index].Start.Index != token.Start.Index || _tokens[index].Kind != TokenKind.Scalar)
        {
            return [];
        }

        return token.IsBlockScalar ? RewriteBlockAsQuoted(index, token) : RewriteAsQuoted(index);
    }
    /// <summary>
    ///     Counts the spaces that start a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The number of leading spaces.</returns>
    private static int LeadingSpaces(string text)
    {
        var count = 0;
        while (count < text.Length && text[count] == ' ')
        {
            count++;
        }

        return count;
    }

    /// <summary>
    ///     Finds where the content of a line starts: after the indentation and after the sequence entry, explicit
    ///     key, and explicit value markers that start the line.
    /// </summary>
    /// <param name="text">The text of the line.</param>
    /// <returns>The index of the first character of the content.</returns>
    private static int ContentIndent(string text)
    {
        var index = LeadingSpaces(text);
        while (index + 1 < text.Length && text[index] is '-' or '?' or ':' && text[index + 1] == ' ')
        {
            index++;
            while (index < text.Length && text[index] == ' ')
            {
                index++;
            }
        }

        return index;
    }

    /// <summary>
    ///     Finds the indentation for the lines that continue a value that starts on a line.
    /// </summary>
    /// <param name="text">The text of the line on which the value starts.</param>
    /// <param name="column">The index in the text where the value starts.</param>
    /// <returns>
    ///     The column of the value when it directly follows the markers that start the line, as for a sequence
    ///     entry, and otherwise two spaces deeper than the key or marker that it belongs to.
    /// </returns>
    private static int ContinuationIndent(string text, int column)
    {
        var content = ContentIndent(text);
        return column <= content ? content : content + ScalarIndent;
    }

    /// <summary>
    ///     Finds the index of the last token that starts before an offset.
    /// </summary>
    /// <param name="offset">The offset in the text.</param>
    /// <returns>The index of the token; -1 when no token starts before the offset.</returns>
    private int LastTokenBefore(int offset)
    {
        var low = 0;
        var high = _tokens.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_tokens[middle].Start.Index < offset)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low - 1;
    }

    /// <summary>
    ///     Gets the number of flow collections that are open at an offset.
    /// </summary>
    /// <param name="offset">The offset in the text.</param>
    /// <returns>The depth; 0 outside of flow collections.</returns>
    private int FlowDepthAt(int offset)
    {
        var index = LastTokenBefore(offset);
        return index < 0 ? 0 : _flowDepthAfter[index];
    }

    /// <summary>
    ///     Determines whether a comment is a <c># yamllint</c> directive.
    /// </summary>
    /// <param name="text">The text of the comment.</param>
    /// <returns><see langword="true"/> for a directive.</returns>
    private static bool IsDirective(string text) =>
        text.TrimStart('#').TrimStart().StartsWith("yamllint ", StringComparison.Ordinal);

    /// <summary>
    ///     Plans the edits for a line of content: a comment that moves up, a flow collection, or a scalar.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns>The edits; empty when the line has no fix.</returns>
    private IReadOnlyList<TextEdit> PlanContent(SourceLine line)
    {
        var text = line.Text;

        // A comment behind content that fits moves to a line of its own above the content; when the content is
        // the end of a scalar that started on an earlier line, the comment moves above that line
        var inline = FindInlineComment(line);
        if (inline is { } comment && !IsDirective(comment.Text))
        {
            var contentEnd = comment.Start;
            while (contentEnd > 0 && text[contentEnd - 1] is ' ' or '\t')
            {
                contentEnd--;
            }

            if (GreedyBreaker.CodePoints(text, 0, contentEnd) <= _max)
            {
                var anchor = FindEntryStart(line, comment.Start);
                return
                [
                    TextEdit.Insert(anchor.StartIndex, new string(' ', LeadingSpaces(anchor.Text)) + comment.Text + _newLine),
                    TextEdit.Delete(line.StartIndex + contentEnd, line.StartIndex + text.Length)
                ];
            }
        }

        // Inside a flow collection the commas are the places to break
        var excess = GreedyBreaker.IndexOfCodePoint(text, _max);
        if (FlowDepthAt(line.StartIndex + excess) > 0)
        {
            var flow = PlanFlow(line);
            if (flow.Count > 0)
            {
                return flow;
            }
        }

        return PlanScalar(line, excess);
    }

    /// <summary>
    ///     Finds a comment that follows content on a line: a comment of the token stream, or the comment in the
    ///     header of a block scalar, which the token stream leaves out.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns>The index in the line where the comment starts and its text; <see langword="null"/> when there is none.</returns>
    private (int Start, string Text)? FindInlineComment(SourceLine line)
    {
        if (_inlineComments.TryGetValue(line.Number, out var comment))
        {
            return (comment.Start.Index - line.StartIndex, comment.Text);
        }

        var header = _blockScalars.FirstOrDefault(entry => entry.Token.Start.Line == line.Number);
        if (header.Token is null)
        {
            return null;
        }

        // A number sign after white space starts the comment; the indicator and its modifiers come first
        for (var i = header.Token.Start.Index - line.StartIndex + 1; i < line.Text.Length; i++)
        {
            if (line.Text[i] == '#' && line.Text[i - 1] is ' ' or '\t')
            {
                return (i, line.Text[i..].TrimEnd());
            }
        }

        return null;
    }

    /// <summary>
    ///     Finds the line that a comment behind content moves above: the line on which the content starts.
    /// </summary>
    /// <param name="line">The line of the comment.</param>
    /// <param name="commentStart">The index in the line where the comment starts.</param>
    /// <returns>The first line of the scalar that ends before the comment on a line after it started; otherwise <paramref name="line"/>.</returns>
    private SourceLine FindEntryStart(SourceLine line, int commentStart)
    {
        foreach (var token in (_tokensByLine.GetValueOrDefault(line.Number) ?? []).Select(index => _tokens[index]))
        {
            if (token.Kind == TokenKind.Scalar
                && token.Start.Line < line.Number
                && token.End.Line == line.Number
                && token.End.Index <= line.StartIndex + commentStart)
            {
                return _document.Lines[token.Start.Line - 1];
            }
        }

        return line;
    }

    /// <summary>
    ///     Plans the breaks of a line of a flow collection after its commas.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns>The edits; empty when no break helps.</returns>
    private List<TextEdit> PlanFlow(SourceLine line)
    {
        var text = line.Text;
        var candidates = new List<BreakPoint>();
        foreach (var index in _tokensByLine.GetValueOrDefault(line.Number) ?? [])
        {
            var token = _tokens[index];
            if (token.Kind != TokenKind.FlowEntry || token.Start.Line != line.Number || index + 1 >= _tokens.Count)
            {
                continue;
            }

            // A break needs the next entry on the same line, after nothing but spaces
            var next = _tokens[index + 1];
            var start = token.End.Index - line.StartIndex;
            var end = next.Start.Index - line.StartIndex;
            if (next.Start.Line == line.Number && end >= start && end <= text.Length && IsBlank(text, start, end))
            {
                candidates.Add(new BreakPoint(start, end));
            }
        }

        // The lines that continue a collection that started above keep their indentation
        var indent = FlowDepthAt(line.StartIndex) > 0 ? LeadingSpaces(text) : ContentIndent(text) + ScalarIndent;
        return ToEdits(line, GreedyBreaker.Break(text, candidates, _max, indent), indent);
    }

    /// <summary>
    ///     Plans the breaks of the scalar that crosses the limit.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="excess">The index in the line text of the first character beyond the limit.</param>
    /// <returns>The edits; empty when the line has no fix.</returns>
    private List<TextEdit> PlanScalar(SourceLine line, int excess)
    {
        var text = line.Text;

        // The first token that reaches beyond the limit decides what the line is
        var tokenIndex = -1;
        foreach (var index in _tokensByLine.GetValueOrDefault(line.Number) ?? [])
        {
            if (Math.Min(_tokens[index].End.Index, line.StartIndex + text.Length) - line.StartIndex > excess)
            {
                tokenIndex = index;
                break;
            }
        }

        if (tokenIndex < 0)
        {
            // The header of a block scalar is not on the lines of the token index: it is the end of a long line
            // when nothing before it reaches the limit
            var header = _blockScalars.FirstOrDefault(entry => entry.Token.Start.Line == line.Number);
            return header.Token is not null ? PlanBeyondScalar(line, header.Index) : [];
        }

        if (!IsWrappableScalar(tokenIndex))
        {
            var longKey = PlanLongKey(line, tokenIndex);
            return longKey.Count > 0 ? longKey : PlanBeyondScalar(line, tokenIndex);
        }

        return PlanWrappableScalar(line, tokenIndex);
    }

    /// <summary>
    ///     Plans the edits for a line whose first token beyond the limit is not a scalar that can be wrapped and not a
    ///     key that can be rewritten: the header of a block scalar that does not fit behind its key moves to a line of
    ///     its own, and a scalar that ends within the limit and is followed by a closing bracket or a comma beyond it
    ///     is wrapped.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="tokenIndex">The index of the first token that reaches beyond the limit.</param>
    /// <returns>The edits; empty when the line has no fix.</returns>
    private List<TextEdit> PlanBeyondScalar(SourceLine line, int tokenIndex)
    {
        var token = _tokens[tokenIndex];
        if (tokenIndex >= 2
            && token.IsBlockScalar
            && token.Start.Line == line.Number
            && _tokens[tokenIndex - 1].Kind == TokenKind.Value
            && _tokens[tokenIndex - 1].End.Line == line.Number
            && _tokens[tokenIndex - 2].Kind == TokenKind.Scalar
            && _tokens[tokenIndex - 2].End.Line == line.Number
            && FlowDepthAt(token.Start.Index) == 0)
        {
            // The header keeps its modifiers and comment; the content lines are indented more than the key, so they
            // stay the content of the scalar
            var indicator = _tokens[tokenIndex - 1];
            var indent = _tokens[tokenIndex - 2].Start.Index - line.StartIndex + ScalarIndent;
            return [TextEdit.Replace(indicator.End.Index, token.Start.Index, _newLine + new string(' ', indent))];
        }

        if (tokenIndex >= 1
            && token.Kind is TokenKind.FlowSequenceEnd or TokenKind.FlowMappingEnd or TokenKind.FlowEntry
            && _tokens[tokenIndex - 1].End.Line == line.Number
            && IsWrappableScalar(tokenIndex - 1))
        {
            return PlanWrappableScalar(line, tokenIndex - 1);
        }

        return [];
    }

    /// <summary>
    ///     Plans the breaks of a scalar that can be wrapped, and that the line holds or ends on.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="tokenIndex">The index of the scalar token.</param>
    /// <returns>The edits; empty when the line has no fix.</returns>
    private List<TextEdit> PlanWrappableScalar(SourceLine line, int tokenIndex)
    {
        var text = line.Text;
        var scalar = _tokens[tokenIndex];
        var candidates = new List<BreakPoint>();
        var movePoint = scalar.Start.Line == line.Number ? FindMovePoint(tokenIndex, line) : null;
        if (movePoint is not null)
        {
            candidates.Add(movePoint.Value);
        }

        candidates.AddRange(SpaceCandidates(line, scalar));
        var indent = scalar.Start.Line < line.Number
            ? LeadingSpaces(text)
            : ContinuationIndent(text, scalar.Start.Index - line.StartIndex);
        var breaks = GreedyBreaker.Break(text, candidates, _max, indent);

        // Breaks are enough when every piece fits or is a word that the rule accepts
        var edits = ToEdits(line, breaks, indent);
        if (breaks.Count > 0 && Pieces(text, breaks, indent).All(Fits))
        {
            return edits;
        }

        var rewrite = RewriteAsQuoted(tokenIndex);
        return rewrite.Count > 0 ? rewrite : edits;
    }

    /// <summary>
    ///     Plans the rewrite of a key that is too long as an explicit key: a double-quoted scalar with escaped line
    ///     breaks behind a question mark, and the colon on the next line.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="tokenIndex">The index of the token that crosses the limit.</param>
    /// <returns>The edits; empty when the token is not a key that can be rewritten.</returns>
    private List<TextEdit> PlanLongKey(SourceLine line, int tokenIndex)
    {
        var key = _tokens[tokenIndex];

        // Only the simple form is rewritten: a single-line scalar that starts its line in a block mapping, directly followed by the colon
        if (key.Kind != TokenKind.Scalar
            || key.IsBlockScalar
            || key.Start.Line != key.End.Line
            || tokenIndex + 1 >= _tokens.Count
            || _tokens[tokenIndex + 1].Kind != TokenKind.Value
            || _tokens[tokenIndex + 1].Start.Line != key.End.Line
            || FlowDepthAt(key.Start.Index) > 0
            || key.Start.Index - line.StartIndex != LeadingSpaces(line.Text))
        {
            return [];
        }

        var value = GetScalarValue(key.End.Index);
        if (value is null || (value.IsPlain && !value.IsTagged && !ScalarKeepsText(value.Text)))
        {
            return [];
        }

        var indent = key.Start.Index - line.StartIndex;
        var quoted = QuotedScalarWriter.Write(value.Text, indent + ScalarIndent, indent + ScalarIndent, _max, _newLine);
        if (quoted is null)
        {
            return [];
        }

        var indicator = _tokens[tokenIndex + 1];
        var replacement = "? " + quoted + _newLine + new string(' ', indent) + ":";
        return [TextEdit.Replace(key.Start.Index, indicator.End.Index, replacement)];
    }

    /// <summary>
    ///     Plans the edits for a line that is part of a block scalar.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="tokenIndex">The index of the block scalar token.</param>
    /// <param name="token">The block scalar token.</param>
    /// <returns>The edits; empty when the line has no fix.</returns>
    private IReadOnlyList<TextEdit> PlanBlockScalar(SourceLine line, int tokenIndex, SourceToken token)
    {
        var text = line.Text;
        var edits = new List<TextEdit>();
        if (token.ScalarStyle == TokenScalarStyle.Folded)
        {
            // In a folded scalar one line break is one space, so a single space is a place for a break; a line
            // that is more indented than the scalar, or that starts with a tab, keeps its breaks
            var indent = LeadingSpaces(text);
            if (indent < text.Length && text[indent] != '\t' && indent <= ContentIndentOf(token))
            {
                var breaks = GreedyBreaker.Break(text, SingleSpaces(text, indent + 1, text.Length), _max, indent);
                edits = ToEdits(line, breaks, indent);
                if (breaks.Count > 0 && Pieces(text, breaks, indent).All(Fits))
                {
                    return edits;
                }
            }
        }

        var rewrite = RewriteBlockAsQuoted(tokenIndex, token);
        return rewrite.Count > 0 ? rewrite : edits;
    }

    /// <summary>
    ///     Finds the indentation of the content of a block scalar: the indentation of its least indented line of text.
    /// </summary>
    /// <param name="token">The block scalar token.</param>
    /// <returns>The number of spaces; lines that have more are more indented than the scalar.</returns>
    private int ContentIndentOf(SourceToken token)
    {
        var indent = int.MaxValue;
        for (var number = token.Start.Line + 1; number <= _document.Lines.Count; number++)
        {
            var line = _document.Lines[number - 1];
            if (line.StartIndex >= token.End.Index)
            {
                break;
            }

            var spaces = LeadingSpaces(line.Text);
            if (spaces < line.Text.Length)
            {
                indent = Math.Min(indent, spaces);
            }
        }

        return indent;
    }

    /// <summary>
    ///     Determines whether the token at an index is a plain or quoted scalar that is not a key.
    /// </summary>
    /// <param name="index">The index of the token.</param>
    /// <returns><see langword="true"/> when the scalar can be broken or rewritten.</returns>
    private bool IsWrappableScalar(int index)
    {
        var token = _tokens[index];
        if (token.Kind != TokenKind.Scalar || token.ScalarStyle is TokenScalarStyle.Literal or TokenScalarStyle.Folded)
        {
            return false;
        }

        // A key must stay on one line
        return !(index + 1 < _tokens.Count
            && _tokens[index + 1].Kind == TokenKind.Value
            && _tokens[index + 1].Start.Line == token.End.Line);
    }

    /// <summary>
    ///     Determines whether a piece of a wrapped line fits, or is a line that the rule accepts.
    /// </summary>
    /// <param name="piece">The text of the piece, with its indent.</param>
    /// <returns><see langword="true"/> when the rule would not report the piece.</returns>
    private bool Fits(string piece) => GreedyBreaker.CodePoints(piece, 0, piece.Length) <= _max || _isAccepted(piece);

    /// <summary>
    ///     Splits a line at break points into the lines that the breaks make.
    /// </summary>
    /// <param name="text">The text of the line.</param>
    /// <param name="breaks">The break points.</param>
    /// <param name="indent">The indent of every piece after the first.</param>
    /// <returns>The pieces with their indents.</returns>
    private static List<string> Pieces(string text, IReadOnlyList<BreakPoint> breaks, int indent)
    {
        var pieces = new List<string>();
        var from = 0;
        foreach (var point in breaks)
        {
            pieces.Add((pieces.Count == 0 ? string.Empty : new string(' ', indent)) + text[from..point.Start]);
            from = point.End;
        }

        pieces.Add((pieces.Count == 0 ? string.Empty : new string(' ', indent)) + text[from..]);
        return pieces;
    }

    /// <summary>
    ///     Turns break points into the edits that put line breaks there.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="breaks">The break points.</param>
    /// <param name="indent">The indent of the new lines.</param>
    /// <returns>One edit for each break point.</returns>
    private List<TextEdit> ToEdits(SourceLine line, IReadOnlyList<BreakPoint> breaks, int indent) =>
        [.. breaks.Select(point => TextEdit.Replace(
            line.StartIndex + point.Start,
            line.StartIndex + point.End,
            _newLine + new string(' ', indent)))];

    /// <summary>
    ///     Determines whether a part of a text is made of spaces and tabs only.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The first index.</param>
    /// <param name="end">The index after the last character.</param>
    /// <returns><see langword="true"/> when the part is blank, which includes the empty part.</returns>
    private static bool IsBlank(string text, int start, int end) => text.AsSpan(start, end - start).IndexOfAnyExcept(' ', '\t') < 0;

    /// <summary>
    ///     Finds the single spaces in a part of a line: spaces that have no space or tab next to them.
    /// </summary>
    /// <param name="text">The text of the line.</param>
    /// <param name="start">The first index to look at.</param>
    /// <param name="end">The index after the last index to look at.</param>
    /// <returns>A break point for each single space.</returns>
    private static List<BreakPoint> SingleSpaces(string text, int start, int end)
    {
        var points = new List<BreakPoint>();
        for (var i = Math.Max(start, 1); i < end && i + 1 < text.Length; i++)
        {
            if (text[i] == ' ' && text[i - 1] is not (' ' or '\t') && text[i + 1] is not (' ' or '\t'))
            {
                points.Add(new BreakPoint(i, i + 1));
            }
        }

        return points;
    }

    /// <summary>
    ///     Finds the places inside a plain or quoted scalar where a line break keeps the value.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="scalar">The scalar token.</param>
    /// <returns>The break points, in order.</returns>
    private static List<BreakPoint> SpaceCandidates(SourceLine line, SourceToken scalar)
    {
        // The part of the scalar on this line; the quotes of a quoted scalar are not part of the text to break
        var text = line.Text;
        var start = Math.Max(scalar.Start.Index, line.StartIndex) - line.StartIndex;
        var end = Math.Min(scalar.End.Index, line.StartIndex + text.Length) - line.StartIndex;
        var quoted = scalar.ScalarStyle is TokenScalarStyle.SingleQuoted or TokenScalarStyle.DoubleQuoted;
        var from = quoted && scalar.Start.Line == line.Number ? start + 2 : start + 1;
        var to = quoted && scalar.End.Line == line.Number ? end - 1 : end;
        var points = SingleSpaces(text, from, to);

        // A space after a backslash in a double-quoted scalar is an escaped space, which is part of the value
        if (scalar.ScalarStyle == TokenScalarStyle.DoubleQuoted)
        {
            points.RemoveAll(point => text[point.Start - 1] == '\\');
        }

        return points;
    }

    /// <summary>
    ///     Finds the place between the key (or sequence marker) and the value where the value can move to a line of
    ///     its own.
    /// </summary>
    /// <param name="scalarIndex">The index of the scalar token.</param>
    /// <param name="line">The line on which the scalar starts.</param>
    /// <returns>The break point, or <see langword="null"/> when the value does not follow a colon or a hyphen.</returns>
    private BreakPoint? FindMovePoint(int scalarIndex, SourceLine line)
    {
        // The tag and the anchor of the value move with it
        var first = scalarIndex;
        while (first > 0
            && _tokens[first - 1].Kind is TokenKind.Anchor or TokenKind.Tag
            && _tokens[first - 1].Start.Line == line.Number)
        {
            first--;
        }

        if (first == 0)
        {
            return null;
        }

        var previous = _tokens[first - 1];
        var start = previous.End.Index - line.StartIndex;
        var end = _tokens[first].Start.Index - line.StartIndex;
        return previous.Kind is TokenKind.Value or TokenKind.BlockEntry
            && previous.End.Line == line.Number
            && end > start
            && end <= line.Text.Length
            && IsBlank(line.Text, start, end)
                ? new BreakPoint(start, end)
                : null;
    }

    /// <summary>
    ///     Plans the rewrite of a plain or quoted scalar as a double-quoted scalar with escaped line breaks.
    /// </summary>
    /// <param name="tokenIndex">The index of the scalar token.</param>
    /// <returns>The edits; empty when the value cannot be rewritten.</returns>
    private List<TextEdit> RewriteAsQuoted(int tokenIndex)
    {
        var scalar = _tokens[tokenIndex];
        var value = GetScalarValue(scalar.End.Index);

        // A plain scalar that loads as a number, a boolean, or null would turn into a string
        if (value is null || (value.IsPlain && !value.IsTagged && !ScalarKeepsText(value.Text)))
        {
            return [];
        }

        var firstLine = _document.Lines[scalar.Start.Line - 1];
        var startColumn = scalar.Start.Index - firstLine.StartIndex;
        var indent = ContinuationIndent(firstLine.Text, startColumn);
        return WriteQuoted(tokenIndex, scalar.Start.Index, scalar.End.Index, string.Empty, value.Text, firstLine, startColumn, indent);
    }

    /// <summary>
    ///     Plans the rewrite of a block scalar as a double-quoted scalar with escaped line breaks.
    /// </summary>
    /// <param name="tokenIndex">The index of the block scalar token.</param>
    /// <param name="token">The block scalar token.</param>
    /// <returns>The edits; empty when the value cannot be rewritten.</returns>
    private List<TextEdit> RewriteBlockAsQuoted(int tokenIndex, SourceToken token)
    {
        var value = GetScalarValue(token.End.Index);
        var header = _document.Lines[token.Start.Line - 1];
        var startColumn = token.Start.Index - header.StartIndex;

        // The header is the indicator and its modifiers, and may have a comment, which stays behind the scalar
        var headerText = header.Text[startColumn..].TrimEnd();
        var comment = FindInlineComment(header);
        if (comment is { } found)
        {
            headerText = header.Text[startColumn..found.Start].TrimEnd();
        }

        if (value is null || headerText.Length == 0 || headerText.Skip(1).Any(character => !(char.IsAsciiDigit(character) || character is '-' or '+')))
        {
            return [];
        }

        // The line breaks after the last text line, and the blank lines that follow, stay as they are
        var region = _document.Text[token.Start.Index..token.End.Index];
        var tail = (comment is { } kept ? "  " + kept.Text : string.Empty) + region[region.TrimEnd('\r', '\n').Length..];
        var indent = ContinuationIndent(header.Text, startColumn);
        return WriteQuoted(tokenIndex, token.Start.Index, token.End.Index, tail, value.Text, header, startColumn, indent);
    }

    /// <summary>
    ///     Writes the edits that replace a range of the text with a double-quoted scalar.
    /// </summary>
    /// <param name="tokenIndex">The index of the token that is replaced.</param>
    /// <param name="start">The offset where the replaced text starts.</param>
    /// <param name="end">The offset after the replaced text.</param>
    /// <param name="tail">The text that follows the scalar in the replaced range and has to stay.</param>
    /// <param name="value">The value of the scalar.</param>
    /// <param name="firstLine">The line on which the replaced text starts.</param>
    /// <param name="startColumn">The index in the first line where the replaced text starts.</param>
    /// <param name="indent">The indent of the lines after the first.</param>
    /// <returns>The edits; empty when the scalar cannot be written within the limit.</returns>
    private List<TextEdit> WriteQuoted(
        int tokenIndex,
        int start,
        int end,
        string tail,
        string value,
        SourceLine firstLine,
        int startColumn,
        int indent)
    {
        var edits = new List<TextEdit>();
        var firstLength = GreedyBreaker.CodePoints(firstLine.Text, 0, startColumn);

        // When the value does not fit behind its key, it starts on a line of its own
        if (firstLength + MinimumFirstLine > _max)
        {
            var move = FindMovePoint(tokenIndex, firstLine);
            if (move is null)
            {
                return [];
            }

            edits.Add(TextEdit.Replace(
                firstLine.StartIndex + move.Value.Start,
                firstLine.StartIndex + move.Value.End,
                _newLine + new string(' ', indent)));
            firstLength = indent;
        }

        var quoted = QuotedScalarWriter.Write(value, firstLength, indent, _max, _newLine);
        if (quoted is null)
        {
            return [];
        }

        var replacement = quoted + tail;
        if (!string.Equals(_document.Text[start..end], replacement, StringComparison.Ordinal))
        {
            edits.Add(TextEdit.Replace(start, end, replacement));
        }

        return edits;
    }

    /// <summary>
    ///     Determines whether a plain scalar loads as text, so that writing it in quotes keeps its type.
    /// </summary>
    /// <param name="text">The text of the scalar.</param>
    /// <returns><see langword="true"/> when the scalar is a string for a YAML 1.1 loader and for a YAML 1.2 loader.</returns>
    private static bool ScalarKeepsText(string text) =>
        ScalarResolver.Canonical(text).StartsWith("str:", StringComparison.Ordinal)
        && ScalarResolver.CanonicalYaml12(text).StartsWith("str:", StringComparison.Ordinal);

    /// <summary>
    ///     Gets the value of the scalar that ends at an offset.
    /// </summary>
    /// <param name="end">The offset after the last character of the scalar.</param>
    /// <returns>The value; <see langword="null"/> when the parser has no scalar that ends there.</returns>
    private ScalarValue? GetScalarValue(int end)
    {
        if (_scalarValues is null)
        {
            _scalarValues = [];
            try
            {
                using var reader = new StringReader(_document.Text);
                var parser = new Parser(reader);
                while (parser.MoveNext())
                {
                    if (parser.Current is Scalar scalar)
                    {
                        _scalarValues[(int)scalar.End.Index] = new ScalarValue(scalar.Value, scalar.Style == ScalarStyle.Plain, !scalar.Tag.IsEmpty);
                    }
                }
            }
            catch (Exception exception) when (TokenFailure.IsParserFailure(exception))
            {
                // A document that does not parse has no fixes, so no value is needed
            }
        }

        return _scalarValues.GetValueOrDefault(end);
    }

    /// <summary>
    ///     The value of a scalar as the parser reads it.
    /// </summary>
    /// <param name="Text">The value, with the quotes, escapes, and folding resolved.</param>
    /// <param name="IsPlain">Whether the scalar is plain.</param>
    /// <param name="IsTagged">Whether the scalar has a tag.</param>
    private sealed record ScalarValue(string Text, bool IsPlain, bool IsTagged);
}
