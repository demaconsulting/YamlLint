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

using System.Text;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Plans the edits that shorten a line that is longer than the limit of the <c>line-length</c> rule, without
///     changing the data that the YAML loads to or how its values are written, and explains a line that it leaves.
/// </summary>
/// <remarks>
///     <para>
///         The planner looks at what the line is and shortens it only where the style of every scalar stays the
///         same: a comment on a line of its own is re-wrapped (<see cref="CommentWrapper"/>); the paragraph of a
///         folded block scalar that holds the line (its run of lines of text) is re-flowed at single spaces; a
///         flow collection is broken after commas; a plain or quoted scalar is broken at its single spaces, and a
///         value that does not fit behind its key moves to the next line, indented. With unsafe fixes, a quoted
///         scalar whose value has line feeds becomes a folded block scalar (<see cref="FoldedScalarWriter"/>), with
///         the breaks in place as the fallback that the engine applies when it refuses the fold; without them that
///         fold is offered as an unsafe fix when nothing else fits. A fold that would take in the blank or comment
///         lines below it, or end the file with a blank line, is not planned.
///     </para>
///     <para>
///         A plan has edits only when every line it writes fits within the limit or is accepted by the rule. A line
///         that cannot be shortened that way is left as it is, with a reason for the user: the content of a literal
///         block scalar, a more-indented line of a folded scalar, a key, a flow collection that cannot be wrapped
///         exactly, text without a single space to break at, and a line with a comment behind its content, because
///         a comment is never moved off its line; a <c># yamllint</c> directive behind content is such a comment too. A
///         line that is none of these, such as a long alias, has no fix and no reason.
///     </para>
///     <para>
///         The breaks are only placed at a single space between two words, so that the value that a scalar loads
///         to stays the same: a loader folds one line break into one space. An instance reads the document once
///         when it is created and is then used for the long lines of that document; it is not safe for concurrent
///         use.
///     </para>
/// </remarks>
internal sealed class LineWrapPlanner
{
    /// <summary>
    ///     The reason for a long line in the content of a literal block scalar.
    /// </summary>
    public const string ReasonLiteral =
        "cannot shorten without changing how the value is written; reflow by hand, or use `>` if the line breaks don't matter";

    /// <summary>
    ///     The reason for a long line of a folded block scalar that is more indented than its paragraph.
    /// </summary>
    public const string ReasonMoreIndented = "a more-indented line of a folded scalar keeps its line breaks; shorten it by hand";

    /// <summary>
    ///     The reason for a folded paragraph that cannot be re-flowed exactly.
    /// </summary>
    public const string ReasonFoldedParagraph =
        "the paragraph of the folded scalar has white space at a line end or an indentation indicator; shorten it by hand";

    /// <summary>
    ///     The reason for text that has no single space at which every piece fits.
    /// </summary>
    public const string ReasonCannotBreak = "no break at a single space makes every line fit; shorten the text by hand";

    /// <summary>
    ///     The reason for a key that is too long.
    /// </summary>
    public const string ReasonKey = "a key is never rewritten to fit; shorten the key by hand";

    /// <summary>
    ///     The reason for a flow collection that cannot be wrapped exactly.
    /// </summary>
    public const string ReasonFlow = "the flow collection cannot be wrapped exactly; write it as a block collection by hand";

    /// <summary>
    ///     The reason for a line that is too long only because of the comment behind its content.
    /// </summary>
    public const string ReasonCommentOnly =
        "the comment behind the content makes the line too long, and a comment is never moved off its line; shorten the comment by hand";

    /// <summary>
    ///     The reason for a line that has a comment behind content that is itself too long.
    /// </summary>
    public const string ReasonComment =
        "the line has a comment behind it, and a comment is never moved off its line; shorten the line by hand";

    /// <summary>
    ///     The reason not to fold a quoted scalar whose folded block would take in the blank or comment lines below it.
    /// </summary>
    public const string ReasonFoldTakesIn = "the folded block would take in the blank or comment lines below it";

    /// <summary>
    ///     The reason not to fold a quoted scalar whose folded block would end the file with a blank line.
    /// </summary>
    public const string ReasonFoldEndsFile = "the folded block would end the file with a blank line";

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
    ///     Whether the run applies unsafe fixes, which makes the fold of a quoted scalar the first choice.
    /// </summary>
    private readonly bool _unsafeFixes;

    /// <summary>
    ///     The most blank lines in a row that a fold may write.
    /// </summary>
    private readonly int _maxEmptyLines;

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
    /// <param name="context">
    ///     The context of the fix: the line terminator to write, whether unsafe fixes are applied, and the most blank
    ///     lines in a row. Must not be <see langword="null"/>.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public LineWrapPlanner(SourceDocument document, int max, Func<string, bool> isAccepted, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(isAccepted);
        ArgumentNullException.ThrowIfNull(context);

        _document = document;
        _max = max;
        _isAccepted = isAccepted;
        _newLine = context.NewLine;
        _unsafeFixes = context.UnsafeFixes;
        _maxEmptyLines = context.MaxEmptyLines;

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
    /// <returns>
    ///     The edits that shorten the line, which belong together, and whether they are an unsafe fix; or no edits,
    ///     with the reason to tell the user when there is one.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="line"/> is <see langword="null"/>.</exception>
    public LinePlan Plan(SourceLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        // A comment on a line of its own is prose to re-wrap
        if (_ownLineComments.ContainsKey(line.Number))
        {
            var edit = CommentWrapper.Plan(_document, _ownLineComments, line, _max, _newLine, _isAccepted);
            return edit is null ? LinePlan.None : LinePlan.Of([edit.Value]);
        }

        // The content of a block scalar is the value itself, and a block scalar that is an explicit key is a key
        var block = _blockScalars.FirstOrDefault(entry =>
            entry.Token.Start.Line < line.Number && line.StartIndex < entry.Token.End.Index);
        if (block.Token is null)
        {
            return PlanContent(line);
        }

        return IsKey(block.Index) ? LinePlan.Report(ReasonKey) : PlanBlockScalar(line, block.Token);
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
    ///     Plans the edits for a line of content: a flow collection or a scalar, unless a comment stands behind the
    ///     content.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns>The plan.</returns>
    private LinePlan PlanContent(SourceLine line)
    {
        var text = line.Text;

        // A comment behind content is never moved off its line, and breaking the content would leave the comment
        // behind a different part of it; a directive comment is no exception, because a disable-line directive
        // applies to the line it is on
        var inline = FindInlineComment(line);
        if (inline is { } comment)
        {
            var contentEnd = comment.Start;
            while (contentEnd > 0 && text[contentEnd - 1] is ' ' or '\t')
            {
                contentEnd--;
            }

            return LinePlan.Report(GreedyBreaker.CodePoints(text, 0, contentEnd) <= _max ? ReasonCommentOnly : ReasonComment);
        }

        // Inside a flow collection the commas are the places to break; when that does not make every line fit, the
        // scalar that crosses the limit may still be broken in place
        var excess = GreedyBreaker.IndexOfCodePoint(text, _max);
        if (FlowDepthAt(line.StartIndex + excess) > 0)
        {
            var flow = PlanFlow(line);
            if (flow.Count > 0)
            {
                return LinePlan.Of(flow);
            }

            var scalar = PlanScalar(line, excess);
            if (scalar.Edits.Count > 0)
            {
                return scalar;
            }

            return LinePlan.Report(scalar.Reason == ReasonKey ? ReasonKey : ReasonFlow);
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
    ///     Plans the breaks of a line of a flow collection after its commas.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns>The edits; empty when the breaks cannot make every line fit.</returns>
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
        var breaks = GreedyBreaker.Break(text, candidates, _max, indent);
        return breaks.Count > 0 && GreedyBreaker.Pieces(text, breaks, indent).All(Fits) ? ToEdits(line, breaks, indent) : [];
    }

    /// <summary>
    ///     Plans the breaks of the scalar that crosses the limit.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="excess">The index in the line text of the first character beyond the limit.</param>
    /// <returns>The plan.</returns>
    private LinePlan PlanScalar(SourceLine line, int excess)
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
            if (header.Token is null)
            {
                return LinePlan.None;
            }

            return IsKey(header.Index) ? LinePlan.Report(ReasonKey) : PlanBeyondScalar(line, header.Index);
        }

        // A key is never rewritten, whatever its style
        if (IsKey(tokenIndex))
        {
            return LinePlan.Report(ReasonKey);
        }

        return IsWrappableScalar(tokenIndex) ? PlanWrappableScalar(line, tokenIndex) : PlanBeyondScalar(line, tokenIndex);
    }

    /// <summary>
    ///     Plans the edits for a line whose first token beyond the limit is not a scalar that can be wrapped: the
    ///     header of a block scalar that does not fit behind its key moves to a line of its own, and a scalar that
    ///     ends within the limit and is followed by a closing bracket or a comma beyond it is wrapped.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="tokenIndex">The index of the first token that reaches beyond the limit.</param>
    /// <returns>The plan; no edits and no reason for a token that cannot be broken, such as an alias.</returns>
    private LinePlan PlanBeyondScalar(SourceLine line, int tokenIndex)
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
            // The header keeps its modifiers; the content lines are indented more than the key, so they stay the
            // content of the scalar
            var indicator = _tokens[tokenIndex - 1];
            var indent = _tokens[tokenIndex - 2].Start.Index - line.StartIndex + ScalarIndent;
            return LinePlan.Of([TextEdit.Replace(indicator.End.Index, token.Start.Index, _newLine + new string(' ', indent))]);
        }

        if (tokenIndex >= 1
            && token.Kind is TokenKind.FlowSequenceEnd or TokenKind.FlowMappingEnd or TokenKind.FlowEntry
            && _tokens[tokenIndex - 1].End.Line == line.Number)
        {
            if (IsKey(tokenIndex - 1))
            {
                return LinePlan.Report(ReasonKey);
            }

            if (IsWrappableScalar(tokenIndex - 1))
            {
                return PlanWrappableScalar(line, tokenIndex - 1);
            }
        }

        return LinePlan.None;
    }

    /// <summary>
    ///     Plans the fix of a plain or quoted scalar that the line holds or ends on: the breaks at its single
    ///     spaces, or, for a quoted scalar whose value has line feeds, its fold into a folded block scalar, which is
    ///     the first choice with unsafe fixes and an unsafe fix otherwise.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="tokenIndex">The index of the scalar token.</param>
    /// <returns>The plan; a reason when neither way makes every line fit.</returns>
    private LinePlan PlanWrappableScalar(SourceLine line, int tokenIndex)
    {
        var fold = PlanFold(tokenIndex);
        var wrap = PlanBreaks(line, tokenIndex);
        if (_unsafeFixes && fold.Edits is { } unsafeFirst)
        {
            // The breaks in place are the fallback, so that a run with unsafe fixes never fixes less than one without
            return new LinePlan(unsafeFirst, null, FixSafety.Unsafe, wrap.Count > 0 ? wrap : null);
        }

        if (wrap.Count > 0)
        {
            return LinePlan.Of(wrap);
        }

        if (fold.Edits is { } onlyFold)
        {
            return new LinePlan(onlyFold, null, FixSafety.Unsafe);
        }

        // With unsafe fixes the user asked for the fold, so the reason says why it was not possible
        return LinePlan.Report(_unsafeFixes && fold.Reason is { } foldReason
            ? $"no break at a single space makes every line fit, and {foldReason}; shorten the text by hand"
            : ReasonCannotBreak);
    }

    /// <summary>
    ///     Plans the breaks of a plain or quoted scalar at its single spaces, including the move of the value to the
    ///     line below its key.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="tokenIndex">The index of the scalar token.</param>
    /// <returns>The edits; empty when the breaks cannot make every line fit.</returns>
    private List<TextEdit> PlanBreaks(SourceLine line, int tokenIndex)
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

        // Breaks are enough only when every piece fits or is a word that the rule accepts
        return breaks.Count > 0 && GreedyBreaker.Pieces(text, breaks, indent).All(Fits) ? ToEdits(line, breaks, indent) : [];
    }

    /// <summary>
    ///     Plans the fold of a quoted scalar whose value has line feeds into a folded block scalar, unless the block
    ///     would take in the lines below it or end the file with a blank line.
    /// </summary>
    /// <param name="tokenIndex">The index of the scalar token.</param>
    /// <returns>
    ///     The edits, or <see langword="null"/> edits with the reason of the writer when the value cannot be
    ///     written as a folded block; both <see langword="null"/> when the scalar is not one that can be folded.
    /// </returns>
    private (List<TextEdit>? Edits, string? Reason) PlanFold(int tokenIndex)
    {
        // Only a quoted value with a line feed, outside of flow collections, is a candidate
        var scalar = _tokens[tokenIndex];
        if (scalar.ScalarStyle is not (TokenScalarStyle.SingleQuoted or TokenScalarStyle.DoubleQuoted)
            || FlowDepthAt(scalar.Start.Index) > 0
            || GetScalarValue(scalar.End.Index) is not { } value
            || !value.Text.Contains('\n'))
        {
            return (null, null);
        }

        // The value follows a colon or a sequence marker on its line; its tag and anchor stay before the header
        var first = scalar.Start.Line;
        var start = tokenIndex;
        while (start > 0 && _tokens[start - 1].Kind is TokenKind.Anchor or TokenKind.Tag && _tokens[start - 1].Start.Line == first)
        {
            start--;
        }

        var previous = start > 0 ? _tokens[start - 1] : null;
        if (previous is null || previous.Kind is not (TokenKind.Value or TokenKind.BlockEntry) || previous.End.Line != first)
        {
            return (null, null);
        }

        // Nothing but blanks may follow the closing quote: a comment stays on its line
        var lastLine = _document.Lines[scalar.End.Line - 1];
        var rest = scalar.End.Index - lastLine.StartIndex;
        if (rest > lastLine.Text.Length || !IsBlank(lastLine.Text, rest, lastLine.Text.Length))
        {
            return (null, null);
        }

        // The content goes two spaces deeper than the key or the marker; the indicator, when one is needed, is the
        // indent relative to the node that the scalar belongs to
        var firstLine = _document.Lines[first - 1];
        var text = firstLine.Text;
        var column = _tokens[start].Start.Index - firstLine.StartIndex;
        var indent = ContinuationIndent(text, column);
        var parent = previous.Kind == TokenKind.Value && column > ContentIndent(text)
            ? ContentIndent(text)
            : previous.Start.Index - firstLine.StartIndex;
        var fold = FoldedScalarWriter.Write(value.Text, indent, indent - parent, _max, _isAccepted, _maxEmptyLines);
        if (fold.Reason is not null)
        {
            return (null, fold.Reason);
        }

        // The folded block must not take in the lines below it, and a block that keeps its final line breaks must
        // not end the file, where they would be a blank line at the end
        if (FoldTakesIn(scalar.End.Line, indent, fold.Header.Contains('+')) is { } takesIn)
        {
            return (null, takesIn);
        }

        var headerLine = text[..(scalar.Start.Index - firstLine.StartIndex)] + fold.Header;
        if (!Fits(headerLine))
        {
            return (null, FoldedScalarWriter.ReasonTooLong);
        }

        var replacement = new StringBuilder(fold.Header);
        foreach (var content in fold.Lines)
        {
            replacement.Append(_newLine).Append(content.Length == 0 ? string.Empty : new string(' ', indent) + content);
        }

        return ([TextEdit.Replace(scalar.Start.Index, lastLine.StartIndex + lastLine.Text.Length, replacement.ToString())], null);
    }

    /// <summary>
    ///     Determines whether a folded block scalar that replaces a quoted scalar would take in the lines below it.
    /// </summary>
    /// <param name="lastLine">The 1-based number of the line on which the quoted scalar ends.</param>
    /// <param name="indent">The indentation of the content of the folded block.</param>
    /// <param name="keeps">Whether the block keeps its final line breaks (the <c>+</c> chomping indicator).</param>
    /// <returns>
    ///     The reason not to fold: a line below that is indented at least as deep as the content, after any blank
    ///     lines, would become content, and a block that keeps its final line breaks takes in a blank line directly
    ///     below it or ends the file with a blank line; <see langword="null"/> when the fold takes in nothing.
    /// </returns>
    private string? FoldTakesIn(int lastLine, int indent, bool keeps)
    {
        // The lines of the document are numbered from 1, so the line below is at the index of the last line
        var lines = _document.Lines;
        if (keeps && lastLine >= lines.Count)
        {
            return ReasonFoldEndsFile;
        }

        if (keeps && lastLine < lines.Count && IsBlank(lines[lastLine].Text, 0, lines[lastLine].Text.Length))
        {
            return ReasonFoldTakesIn;
        }

        var next = lines.Skip(lastLine).FirstOrDefault(entry => !IsBlank(entry.Text, 0, entry.Text.Length));
        return next is not null && LeadingSpaces(next.Text) >= indent ? ReasonFoldTakesIn : null;
    }

    /// <summary>
    ///     Determines whether the token at an index is a scalar that is the key of a mapping entry: a scalar directly
    ///     followed by its colon on its line, or a scalar that follows the question mark of an explicit key, after its
    ///     anchor and tag.
    /// </summary>
    /// <param name="index">The index of the token.</param>
    /// <returns><see langword="true"/> for a key, which must stay as it is.</returns>
    private bool IsKey(int index)
    {
        var token = _tokens[index];
        if (token.Kind != TokenKind.Scalar)
        {
            return false;
        }

        if (!token.IsBlockScalar
            && index + 1 < _tokens.Count
            && _tokens[index + 1].Kind == TokenKind.Value
            && _tokens[index + 1].Start.Line == token.End.Line)
        {
            return true;
        }

        // The scanner puts a key token before the anchor and the tag of every key, explicit or not
        var previous = index - 1;
        while (previous >= 0 && _tokens[previous].Kind is TokenKind.Anchor or TokenKind.Tag)
        {
            previous--;
        }

        return previous >= 0 && _tokens[previous].Kind == TokenKind.Key;
    }

    /// <summary>
    ///     Plans the edits for a line that is part of a block scalar.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="token">The block scalar token.</param>
    /// <returns>The plan: the content of a literal scalar is never changed.</returns>
    private LinePlan PlanBlockScalar(SourceLine line, SourceToken token) =>
        token.ScalarStyle == TokenScalarStyle.Folded ? PlanFoldedRun(line, token) : LinePlan.Report(ReasonLiteral);

    /// <summary>
    ///     Plans the re-flow of the paragraph of a folded scalar that holds a long line: the run of lines of text
    ///     around it, which a loader joins with single spaces.
    /// </summary>
    /// <param name="line">The long line, inside the content of the scalar.</param>
    /// <param name="token">The folded block scalar token.</param>
    /// <returns>The plan: one edit that replaces the run, or the reason why the run is left.</returns>
    private LinePlan PlanFoldedRun(SourceLine line, SourceToken token)
    {
        // A line that is more indented than the paragraph, or starts with a tab, keeps its line breaks
        var indent = ContentIndentOf(token);
        if (!IsFoldedTextLine(line, token, indent))
        {
            return LinePlan.Report(ReasonMoreIndented);
        }

        // The run is the lines of text next to the long line, up to a blank line, a more-indented line, or the end
        var first = line.Number;
        while (first - 1 > token.Start.Line && IsFoldedTextLine(_document.Lines[first - 2], token, indent))
        {
            first--;
        }

        var last = line.Number;
        while (last < _document.Lines.Count && IsFoldedTextLine(_document.Lines[last], token, indent))
        {
            last++;
        }

        // White space at the end of a line and an explicit indentation indicator are read differently by different
        // loaders, so such a paragraph is not touched
        var run = _document.Lines.Skip(first - 1).Take(last - first + 1).ToList();
        if (HasIndentationIndicator(token) || run.Any(entry => entry.Text[^1] is ' ' or '\t'))
        {
            return LinePlan.Report(ReasonFoldedParagraph);
        }

        // One line break between two lines of text reads as one space, so the joined paragraph is the same value,
        // and breaking it again at single spaces keeps it
        var joined = new string(' ', indent) + string.Join(' ', run.Select(entry => entry.Text[indent..]));
        var breaks = GreedyBreaker.Break(joined, GreedyBreaker.SingleSpaces(joined, indent + 1, joined.Length), _max, indent);
        var pieces = GreedyBreaker.Pieces(joined, breaks, indent);
        if (!pieces.All(Fits))
        {
            return LinePlan.Report(ReasonCannotBreak);
        }

        return LinePlan.Of([TextEdit.Replace(run[0].StartIndex, run[^1].StartIndex + run[^1].Text.Length, string.Join(_newLine, pieces))]);
    }

    /// <summary>
    ///     Determines whether a line is a line of text of the paragraphs of a folded scalar: inside its content,
    ///     indented exactly like the content, and starting with neither a space nor a tab.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="token">The folded block scalar token.</param>
    /// <param name="indent">The indentation of the content.</param>
    /// <returns><see langword="true"/> for a line that folds into its neighbors.</returns>
    private static bool IsFoldedTextLine(SourceLine line, SourceToken token, int indent) =>
        line.StartIndex < token.End.Index
        && line.Text.Length > indent
        && LeadingSpaces(line.Text) == indent
        && line.Text[indent] != '\t';

    /// <summary>
    ///     Determines whether the header of a block scalar has an explicit indentation indicator.
    /// </summary>
    /// <param name="token">The block scalar token.</param>
    /// <returns><see langword="true"/> when a digit follows the style indicator.</returns>
    private bool HasIndentationIndicator(SourceToken token)
    {
        var header = _document.Lines[token.Start.Line - 1];
        for (var i = token.Start.Index - header.StartIndex + 1; i < header.Text.Length && header.Text[i] is '-' or '+' or (>= '0' and <= '9'); i++)
        {
            if (char.IsAsciiDigit(header.Text[i]))
            {
                return true;
            }
        }

        return false;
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
        var points = GreedyBreaker.SingleSpaces(text, from, to);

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

    /// <summary>
    ///     The plan for a long line: the edits that shorten it, whether they are an unsafe fix, and, when there are no
    ///     edits, the reason to tell the user.
    /// </summary>
    /// <param name="Edits">The edits, which belong together; empty when the line is left as it is.</param>
    /// <param name="Reason">Why the line is left as it is, in words for a user; <see langword="null"/> when there are edits or no reason.</param>
    /// <param name="Safety">Whether the edits are a safe fix, or an unsafe one that changes how a value is written.</param>
    /// <param name="Fallback">
    ///     The edits of a safe fix of the same line that the engine applies when it refuses the unsafe edits;
    ///     <see langword="null"/> when there is none.
    /// </param>
    internal readonly record struct LinePlan(IReadOnlyList<TextEdit> Edits, string? Reason, FixSafety Safety, IReadOnlyList<TextEdit>? Fallback = null)
    {
        /// <summary>
        ///     Gets the plan for a line that has no fix and no reason.
        /// </summary>
        public static LinePlan None { get; } = new([], null, FixSafety.Safe);

        /// <summary>
        ///     Creates the plan of a safe fix.
        /// </summary>
        /// <param name="edits">The edits.</param>
        /// <returns>The plan.</returns>
        public static LinePlan Of(IReadOnlyList<TextEdit> edits) => new(edits, null, FixSafety.Safe);

        /// <summary>
        ///     Creates the plan for a line that is left as it is, with the reason.
        /// </summary>
        /// <param name="reason">Why the line is left.</param>
        /// <returns>The plan.</returns>
        public static LinePlan Report(string reason) => new([], reason, FixSafety.Safe);
    }
}
