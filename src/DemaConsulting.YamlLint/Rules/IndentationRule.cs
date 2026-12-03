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

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     The <c>indentation</c> rule: requires the lines of block and flow collections to be indented consistently.
/// </summary>
/// <remarks>
///     <para>
///         The option <c>spaces</c> (default <c>consistent</c>) is the number of spaces that each level of nesting is
///         indented by, a whole number of at least 1, or <c>consistent</c> to take the number from the first nested
///         block of the document. The option <c>indent-sequences</c> (default <c>true</c>) says whether a block
///         sequence that is the value of a mapping key has to be indented (<c>true</c>), must not be indented
///         (<c>false</c>), may be either (<c>whatever</c>), or may be either but the same way throughout the document
///         (<c>consistent</c>). The option <c>check-multi-line-strings</c> (default <c>false</c>) also checks the
///         continuation lines of scalars that span lines. The finding is
///         <c>wrong indentation: expected N but found M</c>, or <c>wrong indentation: expected at least N</c> when no
///         indentation can be right, at the column of the first character of the line (or of the first
///         non-space character of a continuation line).
///     </para>
///     <para>
///         The rule keeps a stack of the collections, keys, and values that are open and compares the first token of
///         each line with the indentation that the innermost one expects. Tokens that an empty scalar or the end of
///         a block would put on a line (and the start and end of the stream) are not on any line. The rule checks the
///         tokens of the document that the YAML scanner read before a failure, and only those that are followed by two
///         more tokens.
///     </para>
///     <para>
///         The indentation that the rule expects is computed once per document by
///         <see cref="GetExpectedIndentation"/>, which lists the expected and found indentation of every line that the
///         rule checks, and the rule reports the lines where they differ. The method is the input that a fix needs to
///         re-indent a document. The rule instance is immutable and safe for concurrent use; it is synchronous and
///         cannot be canceled.
///     </para>
///     <para>
///         The fix walks the document a second time with the number of spaces and the way of indenting sequences
///         that the first walk settled, and with the columns of the tokens as they will be after the fix: a line
///         moves to the indentation that its enclosing nodes now expect, and everything that belongs to the line
///         moves with it. These are the lines of a scalar that continues on further lines (a block scalar keeps its
///         relative indentation), and the comments on lines of their own, which move with the content line that
///         they are indented like (the one after them, or else the one before them). The findings that are
///         moved together are one fix, so a block is never half moved. A line of a block scalar that is indented
///         differently from the first line of the scalar is reported with <c>check-multi-line-strings</c> but has
///         no fix, because the relative indentation of the lines of a block scalar is data.
///     </para>
/// </remarks>
internal sealed class IndentationRule : IFixableRule
{
    /// <summary>
    ///     The name of the word for the number of spaces taken from the document.
    /// </summary>
    private const string Consistent = "consistent";

    /// <summary>
    ///     The indentation that a sequence value is given when the number of spaces is not known yet and the sequence
    ///     is not indented: it has to be indented, but how far is not known. The negative value makes every
    ///     indentation of the sequence wrong, and the finding says "expected at least" instead of a number.
    /// </summary>
    private const int UnknownIndent = -1;

    /// <summary>
    ///     The number of spaces that the fix uses when the document does not show any nested level.
    /// </summary>
    private const int DefaultSpaces = 2;

    /// <summary>
    ///     The number of spaces of each level, or <see langword="null"/> to take it from the document.
    /// </summary>
    private readonly int? _spaces;

    /// <summary>
    ///     How a block sequence that is the value of a mapping key is indented.
    /// </summary>
    private readonly SequenceIndent _indentSequences;

    /// <summary>
    ///     Whether the continuation lines of multi-line scalars are checked.
    /// </summary>
    private readonly bool _checkMultiLineStrings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="IndentationRule"/> class.
    /// </summary>
    /// <param name="spaces">The number of spaces of each level, or <see langword="null"/> to take it from the document.</param>
    /// <param name="indentSequences">How a block sequence that is the value of a mapping key is indented.</param>
    /// <param name="checkMultiLineStrings">Whether the continuation lines of multi-line scalars are checked.</param>
    private IndentationRule(int? spaces, SequenceIndent indentSequences, bool checkMultiLineStrings)
    {
        _spaces = spaces;
        _indentSequences = indentSequences;
        _checkMultiLineStrings = checkMultiLineStrings;
    }

    /// <summary>
    ///     How a block sequence that is the value of a mapping key is indented.
    /// </summary>
    private enum SequenceIndent
    {
        /// <summary>The sequence has to be indented.</summary>
        Indented,

        /// <summary>The sequence must not be indented.</summary>
        NotIndented,

        /// <summary>Either is accepted.</summary>
        Whatever,

        /// <summary>Either is accepted, but the first sequence of the document decides.</summary>
        Consistent
    }

    /// <summary>
    ///     The kinds of entries on the stack of open nodes.
    /// </summary>
    private enum NodeKind
    {
        /// <summary>The document.</summary>
        Root,

        /// <summary>A block mapping.</summary>
        BlockMapping,

        /// <summary>A flow mapping.</summary>
        FlowMapping,

        /// <summary>A block sequence.</summary>
        BlockSequence,

        /// <summary>A flow sequence.</summary>
        FlowSequence,

        /// <summary>An entry of a block sequence.</summary>
        BlockEntry,

        /// <summary>The key of a mapping entry.</summary>
        Key,

        /// <summary>The value of a mapping entry.</summary>
        Value
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>spaces</c>, <c>indent-sequences</c>, and <c>check-multi-line-strings</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("indentation", options =>
    {
        var reader = new OptionReader(options, "spaces", "indent-sequences", "check-multi-line-strings");
        var spaces = reader.ReadIntegerOrWord("spaces", null, Consistent, minimum: 1);
        var sequences = reader.ReadBooleanOrWord("indent-sequences", "true", "whatever", Consistent) switch
        {
            "true" => SequenceIndent.Indented,
            "false" => SequenceIndent.NotIndented,
            "whatever" => SequenceIndent.Whatever,
            _ => SequenceIndent.Consistent
        };
        var checkStrings = reader.ReadBoolean("check-multi-line-strings", false);
        return RuleCreation.FromReader(reader, () => new IndentationRule(spaces, sequences, checkStrings));
    }, RuleFixability.Partial);

    /// <inheritdoc/>
    public string Id => "indentation";

    /// <inheritdoc/>
    public FixPhase Phase => FixPhase.Layout;

    /// <inheritdoc/>
    public DataRelaxation Relaxation => DataRelaxation.None;

    /// <inheritdoc/>
    public FixSafety Safety => FixSafety.Safe;

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return GetExpectedIndentation(document)
            .Where(line => line.Found != line.Expected)
            .Select(line => new RuleFinding(line.Line, line.Found + 1, line.Message));
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return AnalyzeLines(document);
    }

    /// <summary>
    ///     Computes the indentation that every checked line of a document should have.
    /// </summary>
    /// <param name="document">The document to analyze. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     One entry for each line that starts with content (or, with the multi-line string check, continues a
    ///     scalar), in token order, with the number of spaces the line has and the number that the rule expects.
    ///     The expected number is negative when no indentation can be right.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    internal IReadOnlyList<IndentedLine> GetExpectedIndentation(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var walker = new Walker(document, _spaces, _indentSequences, _checkMultiLineStrings, false);
        return walker.Run();
    }

    /// <summary>
    ///     Finds the lines with a wrong indentation and the edits that re-indent them.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The fixes in line order, one for each finding.</returns>
    private IEnumerable<RuleFix> AnalyzeLines(SourceDocument document)
    {
        var walker = new Walker(document, _spaces, _indentSequences, _checkMultiLineStrings, false);
        var findings = walker.Run()
            .Where(line => line.Found != line.Expected)
            .OrderBy(line => line.Line)
            .ToList();
        if (findings.Count == 0)
        {
            return [];
        }

        // The second walk uses what the first one settled, and the columns that the tokens will have
        var fixWalker = new Walker(document, walker.Spaces ?? DefaultSpaces, walker.Sequences, _checkMultiLineStrings, true);
        fixWalker.Run();
        var planned = IndentationLineMover.Plan(document, fixWalker.GetShifts());

        // The edits of a line belong to the last finding at or before the line that causes them, so that the
        // lines of a block move with the finding that moves the block
        var groups = new List<TextEdit>[findings.Count];
        foreach (var (owner, edit) in planned)
        {
            var index = findings.FindLastIndex(finding => finding.Line <= owner);
            (groups[Math.Max(index, 0)] ??= []).Add(edit);
        }

        return findings.Select((finding, index) =>
        {
            var result = new RuleFinding(finding.Line, finding.Found + 1, finding.Message);
            return groups[index] is { Count: > 0 } edits ? new RuleFix(result, edits) : RuleFix.Unfixable(result);
        });
    }


    /// <summary>
    ///     The expected and found indentation of one line.
    /// </summary>
    /// <param name="Line">The line number, counted from 1.</param>
    /// <param name="Found">The number of characters that precede the content of the line.</param>
    /// <param name="Expected">The indentation that the rule expects; negative when no indentation is right.</param>
    /// <param name="IsContinuation">Whether the line continues a scalar that started on an earlier line.</param>
    internal readonly record struct IndentedLine(int Line, int Found, int Expected, bool IsContinuation)
    {
        /// <summary>
        ///     Gets the text of the finding for a line whose indentation is not as expected.
        /// </summary>
        public string Message => Expected < 0
            ? $"wrong indentation: expected at least {Found + 1}"
            : $"wrong indentation: expected {Expected} but found {Found}";
    }

    /// <summary>
    ///     An open node of the document.
    /// </summary>
    private sealed class Node
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="Node"/> class.
        /// </summary>
        /// <param name="kind">The kind of node.</param>
        /// <param name="indent">The indentation that the lines of the node have.</param>
        /// <param name="lineIndent">The indentation of the line that opened a flow collection.</param>
        public Node(NodeKind kind, int indent, int lineIndent = 0)
        {
            Kind = kind;
            Indent = indent;
            RawIndent = indent;
            LineIndent = lineIndent;
        }

        /// <summary>
        ///     Gets the kind of node.
        /// </summary>
        public NodeKind Kind { get; }

        /// <summary>
        ///     Gets the indentation that the lines of the node have.
        /// </summary>
        public int Indent { get; }

        /// <summary>
        ///     Gets the indentation that the lines of the node have in the document as it is, which differs from
        ///     <see cref="Indent"/> only while the fix walks the document with the columns that it will have.
        /// </summary>
        public int RawIndent { get; init; }

        /// <summary>
        ///     Gets the indentation of the line that opened a flow collection.
        /// </summary>
        public int LineIndent { get; }

        /// <summary>
        ///     Gets or sets a value indicating whether the key was written with a question mark.
        /// </summary>
        public bool ExplicitKey { get; set; }

        /// <summary>
        ///     Gets or sets a value indicating whether the sequence has no token of its own: it is the value of a
        ///     mapping key and is not indented.
        /// </summary>
        public bool ImplicitSequence { get; set; }
    }

    /// <summary>
    ///     One walk over the tokens of a document with its own state.
    /// </summary>
    private sealed class Walker
    {
        /// <summary>
        ///     The document.
        /// </summary>
        private readonly SourceDocument _document;

        /// <summary>
        ///     The token view of the document.
        /// </summary>
        private readonly TokenStream _stream;

        /// <summary>
        ///     Whether the continuation lines of multi-line scalars are checked.
        /// </summary>
        private readonly bool _checkMultiLineStrings;

        /// <summary>
        ///     The open nodes, innermost last.
        /// </summary>
        private readonly List<Node> _stack = [new Node(NodeKind.Root, 0)];

        /// <summary>
        ///     The lines found so far.
        /// </summary>
        private readonly List<IndentedLine> _lines = [];


        /// <summary>
        ///     The number of spaces of each level, or <see langword="null"/> while it is not known yet.
        /// </summary>
        private int? _spaces;

        /// <summary>
        ///     How a block sequence that is the value of a mapping key is indented; may be settled by the document.
        /// </summary>
        private SequenceIndent _indentSequences;

        /// <summary>
        ///     The last line that has content, counted from 1, or -1.
        /// </summary>
        private int _currentLine = -1;

        /// <summary>
        ///     The indentation of the last line that started with content.
        /// </summary>
        private int _currentLineIndent;

        /// <summary>
        ///     Whether the walk is the one of the fix: it uses the columns that the tokens will have after the
        ///     lines before them are moved, and records how far each line moves.
        /// </summary>
        private readonly bool _fixing;

        /// <summary>
        ///     The number of characters that each line moves by, for the lines whose content the fix moves.
        /// </summary>
        private readonly Dictionary<int, int> _deltas = [];

        /// <summary>
        ///     For each line that moves, the line whose finding causes the move.
        /// </summary>
        private readonly Dictionary<int, int> _owners = [];

        /// <summary>
        ///     The lines of the block scalars, which hold content that is spaces.
        /// </summary>
        private readonly List<BlockScalarLines> _blocks = [];

        /// <summary>
        ///     Initializes a new instance of the <see cref="Walker"/> class.
        /// </summary>
        /// <param name="document">The document to walk.</param>
        /// <param name="spaces">The number of spaces of each level, or <see langword="null"/> to take it from the document.</param>
        /// <param name="indentSequences">How a block sequence that is the value of a mapping key is indented.</param>
        /// <param name="checkMultiLineStrings">Whether the continuation lines of multi-line scalars are checked.</param>
        /// <param name="fixing">Whether the walk plans the fix.</param>
        public Walker(
            SourceDocument document,
            int? spaces,
            SequenceIndent indentSequences,
            bool checkMultiLineStrings,
            bool fixing)
        {
            _document = document;
            _stream = document.Tokens;
            _spaces = spaces;
            _indentSequences = indentSequences;
            _checkMultiLineStrings = checkMultiLineStrings;
            _fixing = fixing;
        }

        /// <summary>
        ///     Gets the number of spaces of each level as the walk settled it, or <see langword="null"/> when the
        ///     document shows no nested level.
        /// </summary>
        public int? Spaces => _spaces;

        /// <summary>
        ///     Gets the way of indenting sequences as the walk settled it.
        /// </summary>
        public SequenceIndent Sequences => _indentSequences;

        /// <summary>
        ///     Gets the line moves that the walk recorded.
        /// </summary>
        /// <returns>The moves; only meaningful for the walk of the fix.</returns>
        public IndentationShifts GetShifts() => new(
            _deltas,
            _owners,
            _blocks,
            _lines.Where(line => !line.IsContinuation).OrderBy(line => line.Line).ToList());

        /// <summary>
        ///     Gets the innermost open node.
        /// </summary>
        private Node Top => _stack[^1];

        /// <summary>
        ///     Walks the checked tokens.
        /// </summary>
        /// <returns>The lines in token order.</returns>
        public IReadOnlyList<IndentedLine> Run()
        {
            var tokens = _stream.Tokens;
            for (var i = 0; i < _stream.CheckedCount; i++)
            {
                var previous = i > 0 ? tokens[i - 1] : null;
                var next = i + 1 < tokens.Count ? tokens[i + 1] : null;
                var afterNext = i + 2 < tokens.Count ? tokens[i + 2] : null;
                Step(tokens[i], previous, next, afterNext);
            }

            return _lines.AsReadOnly();
        }

        /// <summary>
        ///     Processes one token: checks its line, then updates the stack.
        /// </summary>
        /// <param name="token">The token.</param>
        /// <param name="previous">The token before it, or <see langword="null"/>.</param>
        /// <param name="next">The token after it, or <see langword="null"/>.</param>
        /// <param name="afterNext">The token after the next one, or <see langword="null"/>.</param>
        private void Step(SourceToken token, SourceToken? previous, SourceToken? next, SourceToken? afterNext)
        {
            var visible = IsVisible(token);
            var firstInLine = visible && token.Start.Line > _currentLine;
            var found = token.Start.Column - 1;
            if (firstInLine)
            {
                CheckFirstInLine(token, found);
            }

            if (token.Kind == TokenKind.Scalar)
            {
                if (_fixing)
                {
                    PlanScalar(token);
                }
                else if (_checkMultiLineStrings)
                {
                    CheckScalar(token);
                }
            }

            if (visible)
            {
                _currentLine = RealEndLine(token);
                if (firstInLine)
                {
                    _currentLineIndent = found + _deltas.GetValueOrDefault(token.Start.Line);
                }
            }

            Open(token, previous, next, afterNext);
            Close(token, next);
        }

        /// <summary>
        ///     Gets the column of a token, counted from 0, as it is in the document, or, in the walk of the fix,
        ///     as it will be after the line of the token moves.
        /// </summary>
        /// <param name="token">The token.</param>
        /// <returns>The column.</returns>
        private int Col(SourceToken token) =>
            token.Start.Column - 1 + (_fixing ? _deltas.GetValueOrDefault(token.Start.Line) : 0);

        /// <summary>
        ///     Records the indentation of the line that a token starts.
        /// </summary>
        /// <param name="token">The first token of the line.</param>
        /// <param name="found">The column of the token, counted from 0.</param>
        private void CheckFirstInLine(SourceToken token, int found)
        {
            var expected = Top.Indent;
            if (token.Kind is TokenKind.FlowMappingEnd or TokenKind.FlowSequenceEnd)
            {
                expected = Top.LineIndent;
            }
            else if (Top.Kind == NodeKind.Key && Top.ExplicitKey && token.Kind != TokenKind.Value)
            {
                expected = Detect(expected, token.Start.Column - 1);
            }

            _lines.Add(new IndentedLine(token.Start.Line, found, expected, false));
            if (_fixing)
            {
                _deltas[token.Start.Line] = expected < 0 ? 0 : expected - found;
                _owners[token.Start.Line] = token.Start.Line;
            }
        }

        /// <summary>
        ///     Decides the indentation of a nested level and settles the number of spaces when it is not known yet.
        /// </summary>
        /// <param name="baseIndent">The indentation of the enclosing level.</param>
        /// <param name="nextColumn">The column of the first token of the nested level, counted from 0.</param>
        /// <returns>The indentation of the nested level.</returns>
        private int Detect(int baseIndent, int nextColumn)
        {
            _spaces ??= nextColumn - baseIndent;
            return baseIndent + _spaces.Value;
        }

        /// <summary>
        ///     Determines whether a token is on a line: the start and end of the stream, the ends of blocks, and
        ///     scalars without characters are not.
        /// </summary>
        /// <param name="token">The token.</param>
        /// <returns><see langword="true"/> when the token is content of a line.</returns>
        private bool IsVisible(SourceToken token)
        {
            if (token.Kind is TokenKind.StreamStart or TokenKind.StreamEnd or TokenKind.BlockEnd)
            {
                return false;
            }

            return token.Kind != TokenKind.Scalar || !IsEmptyScalar(token);
        }

        /// <summary>
        ///     Determines whether a scalar has an empty value.
        /// </summary>
        /// <param name="token">The scalar token.</param>
        /// <returns><see langword="true"/> for an empty quoted scalar and for a block scalar without content.</returns>
        private bool IsEmptyScalar(SourceToken token)
        {
            var text = _document.Text.AsSpan(token.Start.Index, token.End.Index - token.Start.Index);
            switch (token.ScalarStyle)
            {
                case TokenScalarStyle.SingleQuoted:
                case TokenScalarStyle.DoubleQuoted:
                    return text.Length <= 2;
                case TokenScalarStyle.Literal:
                case TokenScalarStyle.Folded:
                    // The header is the first line; a value that is kept (+) holds its line breaks
                    var firstBreak = text.IndexOfAny('\r', '\n');
                    var header = firstBreak < 0 ? text : text[..firstBreak];
                    return !header.Contains('+') && (firstBreak < 0 || text[firstBreak..].Trim(" \t\r\n").IsEmpty);
                default:
                    return false;
            }
        }

        /// <summary>
        ///     Finds the line on which a token really ends: a scalar may end after the line breaks that follow it.
        /// </summary>
        /// <param name="token">The token.</param>
        /// <returns>The line number, counted from 1.</returns>
        private int RealEndLine(SourceToken token)
        {
            var endLine = token.End.Line;
            if (token.Kind != TokenKind.Scalar)
            {
                return endLine;
            }

            var text = _document.Text;
            var position = token.End.Index - 1;
            while (position >= token.Start.Index - 1 && position >= 0 && char.IsWhiteSpace(text[position]))
            {
                if (text[position] == '\n')
                {
                    endLine--;
                }

                position--;
            }

            return endLine;
        }

        /// <summary>
        ///     Records the indentation of the continuation lines of a scalar that spans lines.
        /// </summary>
        /// <param name="token">The scalar token.</param>
        private void CheckScalar(SourceToken token)
        {
            int? expected = null;
            foreach (var (line, indent) in ContinuationLines(token))
            {
                expected ??= ExpectedScalarIndent(token, indent);
                _lines.Add(new IndentedLine(line, indent, expected.Value, true));
            }
        }

        /// <summary>
        ///     Plans how far the lines that follow the first line of a scalar move: a block scalar keeps the
        ///     relative indentation of its lines, and the lines of the other scalars follow the line of the scalar
        ///     or, when the continuation lines are checked, are indented as the check expects.
        /// </summary>
        /// <param name="token">The scalar token.</param>
        private void PlanScalar(SourceToken token)
        {
            if (token.Start.Line == token.End.Line)
            {
                return;
            }

            var lines = ContinuationLines(token).ToList();
            var isBlock = token.ScalarStyle is TokenScalarStyle.Literal or TokenScalarStyle.Folded;

            // The spaces on the last lines of a block scalar can be content (when the line breaks are kept)
            var lastLine = RealEndLine(token);
            if (isBlock)
            {
                var endLine = token.End.Column == 1 ? token.End.Line - 1 : token.End.Line;
                lastLine = Math.Max(token.Start.Line, endLine);
            }
            var startDelta = _deltas.GetValueOrDefault(token.Start.Line);
            var blockDelta = startDelta;
            var blockOwner = token.Start.Line;
            if (isBlock)
            {
                // The checked block scalar moves as a whole until its first line is where the check expects it;
                // an indentation indicator is relative to the parent, so the scalar then moves with the parent
                if (_checkMultiLineStrings && lines.Count > 0 && !HasIndentationIndicator(token))
                {
                    var expectedFirst = ExpectedScalarIndent(token, lines[0].Indent);
                    blockDelta = expectedFirst < 0 ? startDelta : expectedFirst - lines[0].Indent;
                    blockOwner = lines[0].Line;
                }

                _blocks.Add(new BlockScalarLines(token.Start.Line + 1, lastLine, lines.Count > 0 ? lines[0].Indent : int.MaxValue));
            }

            int? expected = null;
            var indents = lines.ToDictionary(entry => entry.Line, entry => entry.Indent);
            for (var line = token.Start.Line + 1; line <= lastLine; line++)
            {
                var delta = blockDelta;
                var owner = blockOwner;
                if (!isBlock && _checkMultiLineStrings && indents.TryGetValue(line, out var indent))
                {
                    expected ??= ExpectedScalarIndent(token, indent);
                    delta = expected.Value - indent;
                    owner = line;
                }

                _deltas[line] = delta;
                _owners[line] = owner;
            }
        }

        /// <summary>
        ///     Determines whether a block scalar has an indentation indicator in its header.
        /// </summary>
        /// <param name="token">The block scalar token.</param>
        /// <returns><see langword="true"/> when a digit follows the style indicator.</returns>
        private bool HasIndentationIndicator(SourceToken token)
        {
            var text = _document.Text.AsSpan(token.Start.Index, token.End.Index - token.Start.Index);
            var firstBreak = text.IndexOfAny('\r', '\n');
            var header = firstBreak < 0 ? text : text[..firstBreak];
            return header.IndexOfAnyInRange('1', '9') >= 0;
        }

        /// <summary>
        ///     Finds the lines of a scalar that follow its first line and have content.
        /// </summary>
        /// <param name="token">The scalar token.</param>
        /// <returns>The line number and the number of leading spaces of each such line.</returns>
        private IEnumerable<(int Line, int Indent)> ContinuationLines(SourceToken token)
        {
            if (token.Start.Line == token.End.Line)
            {
                yield break;
            }

            var text = _document.Text;
            var lineNumber = token.Start.Line;
            var lineStart = token.Start.Index;
            while (true)
            {
                // Find the next line break inside the scalar, not counting a break that is its last character
                var limit = token.End.Index - 1;
                var feed = lineStart < limit ? text.IndexOf('\n', lineStart, limit - lineStart) : -1;
                if (feed < 0)
                {
                    break;
                }

                lineStart = feed + 1;
                lineNumber++;
                var indent = 0;
                while (lineStart + indent < text.Length && text[lineStart + indent] == ' ')
                {
                    indent++;
                }

                // A line without content does not count; the line break of a CRLF pair is not content either
                if (lineStart + indent >= text.Length
                    || text[lineStart + indent] == '\n'
                    || (text[lineStart + indent] == '\r' && lineStart + indent + 1 < text.Length && text[lineStart + indent + 1] == '\n'))
                {
                    continue;
                }

                yield return (lineNumber, indent);
            }
        }

        /// <summary>
        ///     Computes the indentation that the continuation lines of a scalar should have.
        /// </summary>
        /// <param name="token">The scalar token.</param>
        /// <param name="found">The indentation of the first continuation line that has content.</param>
        /// <returns>The expected indentation.</returns>
        private int ExpectedScalarIndent(SourceToken token, int found)
        {
            // The number of spaces is settled by the first nested level that the document shows
            int Settle(int baseIndent)
            {
                _spaces ??= found - baseIndent;
                return baseIndent + _spaces.Value;
            }

            switch (token.ScalarStyle)
            {
                case TokenScalarStyle.Plain:
                    return Col(token);
                case TokenScalarStyle.SingleQuoted:
                case TokenScalarStyle.DoubleQuoted:
                    return Col(token) + 1;
            }

            var top = Top;
            switch (top.Kind)
            {
                case NodeKind.Key:
                    // Only the key of a question mark holds a block scalar, and its text follows the scalar indicator
                    return Settle(Col(token));
                case NodeKind.Value when token.Start.Line > _currentLine:
                    // The block scalar starts on a line of its own
                    return Settle(top.Indent);
                case NodeKind.Value:
                    // The block scalar follows its key on the same line
                    return _stack[^2].ExplicitKey ? Settle(Col(token)) : Settle(_stack[^2].Indent);
                default:
                    return Settle(top.Indent);
            }
        }

        /// <summary>
        ///     Opens the nodes that a token starts.
        /// </summary>
        /// <param name="token">The token.</param>
        /// <param name="previous">The token before it, or <see langword="null"/>.</param>
        /// <param name="next">The token after it, or <see langword="null"/>.</param>
        /// <param name="afterNext">The token after the next one, or <see langword="null"/>.</param>
        private void Open(SourceToken token, SourceToken? previous, SourceToken? next, SourceToken? afterNext)
        {
            switch (token.Kind)
            {
                case TokenKind.BlockMappingStart:
                    _stack.Add(new Node(NodeKind.BlockMapping, Col(token)) { RawIndent = token.Start.Column - 1 });
                    break;
                case TokenKind.BlockSequenceStart:
                    _stack.Add(new Node(NodeKind.BlockSequence, Col(token)) { RawIndent = token.Start.Column - 1 });
                    break;
                case TokenKind.FlowMappingStart:
                    OpenFlow(token, next, NodeKind.FlowMapping);
                    break;
                case TokenKind.FlowSequenceStart:
                    OpenFlow(token, next, NodeKind.FlowSequence);
                    break;
                case TokenKind.BlockEntry:
                    OpenBlockEntry(token, next);
                    break;
                case TokenKind.Key:
                    _stack.Add(new Node(NodeKind.Key, Top.Indent) { ExplicitKey = token.IsExplicitKey, RawIndent = Top.RawIndent });
                    break;
                case TokenKind.Value:
                    OpenValue(previous, next, afterNext);
                    break;
            }
        }

        /// <summary>
        ///     Opens a flow collection.
        /// </summary>
        /// <param name="token">The opening bracket or brace.</param>
        /// <param name="next">The token after it.</param>
        /// <param name="kind">The kind of node to open.</param>
        private void OpenFlow(SourceToken token, SourceToken? next, NodeKind kind)
        {
            // The content of an empty collection is its closing bracket, which counts as the next token
            var nextColumn = next is null ? Col(token) : Col(next);
            var indent = next is not null && next.Start.Line == token.Start.Line
                ? nextColumn
                : Detect(_currentLineIndent, nextColumn);
            _stack.Add(new Node(kind, indent, _currentLineIndent));
        }

        /// <summary>
        ///     Opens the entry of a block sequence.
        /// </summary>
        /// <param name="token">The hyphen.</param>
        /// <param name="next">The token after it.</param>
        private void OpenBlockEntry(SourceToken token, SourceToken? next)
        {
            // An empty entry has no content to indent
            if (next is null || next.Kind is TokenKind.BlockEntry or TokenKind.BlockEnd)
            {
                return;
            }

            // A sequence that is not indented has no start token; it is made up here
            if (Top.Kind != NodeKind.BlockSequence)
            {
                _stack.Add(new Node(NodeKind.BlockSequence, Col(token)) { ImplicitSequence = true, RawIndent = token.Start.Column - 1 });
            }

            // Content on the line of the hyphen, or below it at the same column, sets its own indentation
            var sameLine = next.Start.Line == token.End.Line;
            int indent;
            if (sameLine)
            {
                indent = Col(next);
            }
            else if (next.Start.Column == token.Start.Column)
            {
                indent = Col(token);
            }
            else
            {
                indent = Detect(Col(token), next.Start.Column - 1);
            }

            _stack.Add(new Node(NodeKind.BlockEntry, indent));
        }

        /// <summary>
        ///     Opens the value of a mapping entry.
        /// </summary>
        /// <param name="previous">The token before the colon.</param>
        /// <param name="next">The token after the colon.</param>
        /// <param name="afterNext">The token after the next one.</param>
        private void OpenValue(SourceToken? previous, SourceToken? next, SourceToken? afterNext)
        {
            // A colon that does not follow a key (the scanner reads it so in text that is not valid YAML) has no
            // value to indent
            if (Top.Kind != NodeKind.Key || previous is null || next is null)
            {
                return;
            }

            // An anchor or tag that ends its line belongs to the value on the next line
            if (next.Kind is TokenKind.Anchor or TokenKind.Tag
                && afterNext is not null
                && next.Start.Line == previous.Start.Line
                && next.Start.Line < afterNext.Start.Line)
            {
                next = afterNext;
            }

            // An empty value has no content to indent
            if (next.Kind is TokenKind.BlockEnd or TokenKind.FlowMappingEnd or TokenKind.FlowSequenceEnd or TokenKind.Key)
            {
                return;
            }

            var key = Top;
            int indent;
            if (key.ExplicitKey)
            {
                indent = Detect(key.Indent, next.Start.Column - 1);
            }
            else if (next.Start.Line == previous.Start.Line)
            {
                indent = Col(next);
            }
            else if (next.Kind is TokenKind.BlockSequenceStart or TokenKind.BlockEntry)
            {
                indent = SequenceValueIndent(key.Indent, key.RawIndent, next.Start.Column - 1);
            }
            else
            {
                indent = Detect(key.Indent, next.Start.Column - 1);
            }

            _stack.Add(new Node(NodeKind.Value, indent));
        }

        /// <summary>
        ///     Decides the indentation of a block sequence that is the value of a mapping key.
        /// </summary>
        /// <param name="keyIndent">The indentation of the key.</param>
        /// <param name="rawKeyIndent">The indentation of the key in the document as it is.</param>
        /// <param name="column">The column of the first hyphen in the document as it is, counted from 0.</param>
        /// <returns>The indentation of the entries.</returns>
        private int SequenceValueIndent(int keyIndent, int rawKeyIndent, int column)
        {
            switch (_indentSequences)
            {
                case SequenceIndent.NotIndented:
                    return keyIndent;
                case SequenceIndent.Indented:
                    // The number of spaces is not known yet and the first sequence is not indented: it should be
                    // indented, but nothing says how far
                    return _spaces is null && column - rawKeyIndent == 0
                        ? UnknownIndent
                        : Detect(keyIndent, column);
                default:
                    if (column == rawKeyIndent)
                    {
                        if (_indentSequences == SequenceIndent.Consistent)
                        {
                            _indentSequences = SequenceIndent.NotIndented;
                        }

                        return keyIndent;
                    }

                    if (_indentSequences == SequenceIndent.Consistent)
                    {
                        _indentSequences = SequenceIndent.Indented;
                    }

                    return Detect(keyIndent, column);
            }
        }

        /// <summary>
        ///     Closes the nodes that a token ends.
        /// </summary>
        /// <param name="token">The token.</param>
        /// <param name="next">The token after it, or <see langword="null"/>.</param>
        private void Close(SourceToken token, SourceToken? next)
        {
            var consumed = false;
            while (true)
            {
                var top = Top;
                if (!consumed && IsClosedBy(top, token))
                {
                    _stack.RemoveAt(_stack.Count - 1);
                    consumed = true;
                }
                else if (top.Kind == NodeKind.BlockEntry
                    && token.Kind != TokenKind.BlockEntry
                    && _stack[^2].ImplicitSequence
                    && token.Kind is not (TokenKind.Anchor or TokenKind.Tag)
                    && next?.Kind != TokenKind.BlockEntry)
                {
                    // The entry and the sequence that was made up for it end together
                    _stack.RemoveAt(_stack.Count - 1);
                    _stack.RemoveAt(_stack.Count - 1);
                }
                else if (IsEndedBefore(top, token, next))
                {
                    _stack.RemoveAt(_stack.Count - 1);
                }
                else
                {
                    break;
                }
            }
        }

        /// <summary>
        ///     Determines whether a token is the closing token of the innermost open node.
        /// </summary>
        /// <param name="top">The innermost open node.</param>
        /// <param name="token">The token.</param>
        /// <returns><see langword="true"/> when the token ends the node.</returns>
        private static bool IsClosedBy(Node top, SourceToken token) => top.Kind switch
        {
            NodeKind.FlowSequence => token.Kind == TokenKind.FlowSequenceEnd,
            NodeKind.FlowMapping => token.Kind == TokenKind.FlowMappingEnd,
            NodeKind.BlockMapping or NodeKind.BlockSequence => token.Kind == TokenKind.BlockEnd && !top.ImplicitSequence,
            _ => false
        };

        /// <summary>
        ///     Determines whether the innermost open node ends because of the token that follows it.
        /// </summary>
        /// <param name="top">The innermost open node.</param>
        /// <param name="token">The current token.</param>
        /// <param name="next">The token after it, or <see langword="null"/>.</param>
        /// <returns><see langword="true"/> when the node has no more content.</returns>
        private static bool IsEndedBefore(Node top, SourceToken token, SourceToken? next) => top.Kind switch
        {
            NodeKind.BlockEntry => next?.Kind is TokenKind.BlockEntry or TokenKind.BlockEnd,
            NodeKind.Value => token.Kind is not (TokenKind.Value or TokenKind.Anchor or TokenKind.Tag) && next?.Kind != TokenKind.Value,
            NodeKind.Key => next?.Kind is TokenKind.BlockEnd or TokenKind.FlowMappingEnd or TokenKind.FlowSequenceEnd or TokenKind.Key,
            _ => false
        };
    }
}
