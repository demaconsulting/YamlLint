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
///     Plans, in one pass over a text, the spaces that make the strict YAML reader accept the layouts that the readers of
///     the yamllint ecosystem accept.
/// </summary>
/// <remarks>
///     <para>
///         The plan is made by a small lexer that follows the lines of the text once and keeps only what it needs to find
///         the places: whether it is in a flow collection, in a quoted scalar, in a block scalar, or in a plain scalar
///         that continues on the next line, the column where the outermost open flow collection starts, and the column of
///         the entry that owns a block scalar. It does not build any structure and never reads a character twice
///         (apart from the look-ahead of one token), so the work is proportional to the length of the text, and the
///         number of spaces it plans is bounded by a multiple of that length.
///     </para>
///     <para>
///         The places are the first token of a line inside a flow collection (a closing indicator, a comma, a quoted
///         scalar, an alias, an anchor, a tag, or a question mark is indented to the column of the collection; the start
///         of a nested collection gets one space), the continuation lines of a quoted scalar (a single-quoted scalar is
///         indented up to its opening quote, a double-quoted scalar gets one space for each character of white space
///         after the spaces that start the line, so that a tab counts as a column), the place after the closing brace
///         of a flow mapping or the closing quote of a single-quoted scalar when a comment follows it directly, and the
///         colon of an alias that is a key and is followed directly by it. A plain scalar of a flow collection that is
///         not indented, a double-quoted continuation that is not indented, and a comment glued to anything else are
///         not planned: the reader of this library before SharpYaml rejected them too.
///     </para>
/// </remarks>
internal static class LenientLayout
{
    /// <summary>
    ///     The most spaces that are planned for one line: a block that is indented deeper than this is not relaxed.
    /// </summary>
    internal const int MaxSpacesPerLine = 128;

    /// <summary>
    ///     The most spaces that are planned for a text, for each character of the text, plus <see cref="BudgetBase"/>.
    /// </summary>
    internal const int BudgetPerCharacter = 32;

    /// <summary>
    ///     The spaces that are planned for any text, on top of the budget that its length gives.
    /// </summary>
    internal const int BudgetBase = 1024;

    /// <summary>
    ///     The most spaces that are planned for any text, whatever its length.
    /// </summary>
    internal const int MaxBudget = 64 * 1024 * 1024;

    /// <summary>
    ///     Plans the spaces of a text.
    /// </summary>
    /// <param name="text">The text. Must not be <see langword="null"/>.</param>
    /// <returns>The offsets in the text where spaces are added and how many, in ascending order of the offset.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public static List<(int Offset, int Count)> Plan(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var planner = new Planner(text);
        planner.Run();
        return planner.Insertions;
    }

    /// <summary>
    ///     Plans the spaces of a text, and the characters of tags that the strict reader does not accept and the reader
    ///     before it did.
    /// </summary>
    /// <param name="text">The text. Must not be <see langword="null"/>.</param>
    /// <param name="replaced">Receives the offsets of the characters of tags (an exclamation mark, a bracket, or a comma inside a tag) to replace by a letter, in ascending order.</param>
    /// <returns>The offsets in the text where spaces are added and how many, in ascending order of the offset.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public static List<(int Offset, int Count)> Plan(string text, out List<int> replaced)
    {
        ArgumentNullException.ThrowIfNull(text);
        var planner = new Planner(text);
        planner.Run();
        replaced = planner.Replacements;
        return planner.Insertions;
    }

    /// <summary>
    ///     What the lexer is in at the start of a line.
    /// </summary>
    private enum Mode
    {
        /// <summary>Block context: lines that start entries, scalars, and the start of flow collections.</summary>
        Block,

        /// <summary>Inside a flow collection.</summary>
        Flow,

        /// <summary>Inside a single-quoted scalar that continues on the next line.</summary>
        Single,

        /// <summary>Inside a double-quoted scalar that continues on the next line.</summary>
        Double,

        /// <summary>Inside the body of a literal or folded block scalar.</summary>
        BlockScalar,
    }

    /// <summary>
    ///     The state of one pass over a text.
    /// </summary>
    private sealed class Planner
    {
        /// <summary>The text.</summary>
        private readonly string _t;

        /// <summary>The length of the text.</summary>
        private readonly int _n;

        /// <summary>What is left of the budget of spaces.</summary>
        private long _budget;

        /// <summary>What the lexer is in at the start of the next line.</summary>
        private Mode _mode = Mode.Block;

        /// <summary>The number of flow collections that are open.</summary>
        private int _flowDepth;

        /// <summary>The column where the outermost open flow collection starts.</summary>
        private int _outerCol;

        /// <summary>Whether the last token of the flow collection was a quoted scalar.</summary>
        private bool _flowLastQuoted;

        /// <summary>Whether the last line of the flow collection ended in a plain scalar, which can continue.</summary>
        private bool _flowPlainOpen;

        /// <summary>The column of the opening quote of the quoted scalar that continues.</summary>
        private int _quoteCol;

        /// <summary>Whether the quoted scalar that continues is in a flow collection.</summary>
        private bool _quoteInFlow;

        /// <summary>The indentation of the collection that owns the block scalar, or -1.</summary>
        private int _scalarOwner;

        /// <summary>The indentation of the lines of the block scalar, or -1 while it is not known.</summary>
        private int _scalarBody;

        /// <summary>Whether the last line of a block context ended in a plain scalar, which can continue.</summary>
        private bool _plainOpen;

        /// <summary>The indentation that a continuation line of the plain scalar has to exceed.</summary>
        private int _plainOwner;

        /// <summary>The indentation of the owner of a node that the previous line left open, or -2.</summary>
        private int _carryOwner = -2;

        /// <summary>Whether any content was seen, which ends the directives of a stream.</summary>
        private bool _seenContent;

        /// <summary>Whether a node may start at the next token of the block line.</summary>
        private bool _atNode;

        /// <summary>The column of the last entry indicator of the block line, or -1.</summary>
        private int _lineMarker;

        /// <summary>The column of the last key of the block line, or -1.</summary>
        private int _lineKey;

        /// <summary>The column of the first token of the node that the block line is in, or -1.</summary>
        private int _lineNode;

        /// <summary>What the previous line left as the owner of a node, taken at the start of this line.</summary>
        private int _lineCarry = -2;

        /// <summary>
        ///     Initializes a new instance of the <see cref="Planner"/> class.
        /// </summary>
        /// <param name="text">The text.</param>
        public Planner(string text)
        {
            _t = text;
            _n = text.Length;
            _budget = Math.Min(((long)BudgetPerCharacter * text.Length) + BudgetBase, MaxBudget);
        }

        /// <summary>
        ///     Gets the planned spaces.
        /// </summary>
        public List<(int Offset, int Count)> Insertions { get; } = [];

        /// <summary>
        ///     Gets the offsets of the characters of tags to replace.
        /// </summary>
        public List<int> Replacements { get; } = [];

        /// <summary>
        ///     Reads every line of the text once.
        /// </summary>
        public void Run()
        {
            var i = 0;
            while (i < _n)
            {
                var end = i;
                while (end < _n && _t[end] is not ('\n' or '\r'))
                {
                    end++;
                }

                var next = end;
                if (next < _n)
                {
                    next += _t[next] == '\r' && next + 1 < _n && _t[next + 1] == '\n' ? 2 : 1;
                }

                ProcessLine(i, end);
                i = next;
            }
        }

        /// <summary>
        ///     Plans the spaces of one line.
        /// </summary>
        /// <param name="ls">The offset of the start of the line.</param>
        /// <param name="e">The offset of the end of the line, before its line break.</param>
        private void ProcessLine(int ls, int e)
        {
            var spaces = 0;
            while (ls + spaces < e && _t[ls + spaces] == ' ')
            {
                spaces++;
            }

            var blank = IsBlank(ls + spaces, e);
            if (_mode == Mode.BlockScalar)
            {
                if (!EndsBlockScalar(ls, e, spaces, blank))
                {
                    return;
                }

                _mode = Mode.Block;
            }

            switch (_mode)
            {
                case Mode.Single or Mode.Double:
                    ContinueQuoted(ls, e, spaces, blank);
                    break;
                case Mode.Flow:
                    ProcessFlowLine(ls, e, spaces, blank);
                    break;
                default:
                    ProcessBlockLine(ls, e, spaces, blank);
                    break;
            }
        }

        /// <summary>
        ///     Tells whether a line ends the block scalar that the previous lines were the body of.
        /// </summary>
        /// <param name="ls">The start of the line.</param>
        /// <param name="e">The end of the line.</param>
        /// <param name="spaces">The number of spaces that start the line.</param>
        /// <param name="blank">Whether the line has only white space.</param>
        /// <returns><see langword="true"/> when the line is not part of the body.</returns>
        private bool EndsBlockScalar(int ls, int e, int spaces, bool blank)
        {
            if (spaces == 0 && IsDocumentMarker(ls, e))
            {
                return true;
            }

            if (blank)
            {
                return false;
            }

            if (_scalarBody < 0)
            {
                if (spaces > _scalarOwner)
                {
                    _scalarBody = spaces;
                    return false;
                }

                return true;
            }

            return spaces < _scalarBody;
        }

        /// <summary>
        ///     Plans the spaces of a line in block context and reads the rest of it.
        /// </summary>
        /// <param name="ls">The start of the line.</param>
        /// <param name="e">The end of the line.</param>
        /// <param name="spaces">The number of spaces that start the line.</param>
        /// <param name="blank">Whether the line has only white space.</param>
        private void ProcessBlockLine(int ls, int e, int spaces, bool blank)
        {
            if (blank)
            {
                return;
            }

            var p = ls + spaces;
            if (_t[p] == '#')
            {
                _plainOpen = false;
                return;
            }

            _lineMarker = -1;
            _lineKey = -1;
            _lineNode = -1;
            _atNode = true;
            if (spaces == 0 && IsDocumentMarker(ls, e))
            {
                _plainOpen = false;
                _carryOwner = -2;
                _seenContent = true;
                if (_t[ls] == '.')
                {
                    return;
                }

                p += 3;
            }
            else if (spaces == 0 && _t[p] == '%' && !_seenContent && !_plainOpen)
            {
                return;
            }
            else if (_plainOpen)
            {
                if (spaces > _plainOwner)
                {
                    ContinuePlain(p, e);
                    return;
                }

                _plainOpen = false;
            }

            _seenContent = true;
            _lineCarry = _carryOwner;
            _carryOwner = -2;
            LexBlock(ls, p, e);
        }

        /// <summary>
        ///     Reads a continuation line of a plain scalar of block context.
        /// </summary>
        /// <param name="p">The start of the text of the line.</param>
        /// <param name="e">The end of the line.</param>
        private void ContinuePlain(int p, int e)
        {
            for (var q = p; q < e; q++)
            {
                if (_t[q] is ' ' or '\t' && q + 1 < e && _t[q + 1] == '#')
                {
                    _plainOpen = false;
                    return;
                }
            }
        }

        /// <summary>
        ///     Reads the tokens of a line in block context.
        /// </summary>
        /// <param name="ls">The start of the line.</param>
        /// <param name="p">The offset to read from.</param>
        /// <param name="e">The end of the line.</param>
        private void LexBlock(int ls, int p, int e)
        {
            while (p < e)
            {
                var c = _t[p];
                if (c is ' ' or '\t')
                {
                    p++;
                    continue;
                }

                if (c == '#')
                {
                    break;
                }

                if (!_atNode)
                {
                    if (c == ':' && BlankOrEnd(p + 1, e))
                    {
                        _lineKey = _lineNode;
                        _lineNode = -1;
                        _atNode = true;
                        p++;
                        continue;
                    }

                    break;
                }

                if (c is '-' or '?' or ':' && BlankOrEnd(p + 1, e))
                {
                    _lineMarker = p - ls;
                    _lineKey = -1;
                    _lineNode = -1;
                    p++;
                    continue;
                }

                if (_lineNode < 0)
                {
                    _lineNode = p - ls;
                }

                switch (c)
                {
                    case '&' or '!':
                        p = SkipProperty(p, e, c);
                        continue;
                    case '*':
                        p = LexAlias(p, e, blockContext: true);
                        continue;
                    case '|' or '>' when IsBlockScalarHeader(p, e, out var digit):
                        _mode = Mode.BlockScalar;
                        _scalarOwner = Owner();
                        _scalarBody = ScalarBodyIndent(digit);
                        _carryOwner = -2;
                        _atNode = false;
                        return;
                    case '"' or '\'':
                        var close = FindQuoteEnd(p + 1, e, c);
                        if (close < 0)
                        {
                            _mode = c == '\'' ? Mode.Single : Mode.Double;
                            _quoteCol = p - ls;
                            _quoteInFlow = false;
                            _atNode = false;
                            return;
                        }

                        p = close + 1;
                        if (c == '\'' && p < e && _t[p] == '#')
                        {
                            Add(p, 1);
                        }

                        _atNode = false;
                        continue;
                    case '[' or '{':
                        _flowDepth = 1;
                        _outerCol = p - ls;
                        _mode = Mode.Flow;
                        _flowLastQuoted = false;
                        _flowPlainOpen = false;
                        p = LexFlow(ls, p + 1, e, false);
                        if (_mode == Mode.Flow)
                        {
                            return;
                        }

                        _atNode = false;
                        continue;
                    default:
                        p = LexBlockPlain(p, e);
                        if (p < 0)
                        {
                            return;
                        }

                        continue;
                }
            }

            if (_atNode)
            {
                _carryOwner = Owner();
            }
        }

        /// <summary>
        ///     Reads a plain scalar of block context.
        /// </summary>
        /// <param name="p">The start of the scalar.</param>
        /// <param name="e">The end of the line.</param>
        /// <returns>The offset after the colon when the scalar is a key; -1 when the scalar ends the line.</returns>
        private int LexBlockPlain(int p, int e)
        {
            var q = p;
            var ended = false;
            while (q < e)
            {
                var ch = _t[q];
                if (ch == ':' && BlankOrEnd(q + 1, e))
                {
                    _lineKey = _lineNode;
                    _lineNode = -1;
                    _atNode = true;
                    return q + 1;
                }

                if (ch is ' ' or '\t' && q + 1 < e && _t[q + 1] == '#')
                {
                    ended = true;
                    break;
                }

                q++;
            }

            _atNode = false;
            if (!ended)
            {
                _plainOpen = true;
                _plainOwner = Owner();
            }

            return -1;
        }

        /// <summary>
        ///     Gets the indentation of the collection that owns the node that the line is in.
        /// </summary>
        /// <returns>The column of the key, the entry indicator, or the key of the previous line; -1 for a top-level node.</returns>
        private int Owner()
        {
            if (_lineKey >= 0)
            {
                return _lineKey;
            }

            if (_lineMarker >= 0)
            {
                return _lineMarker;
            }

            return _lineCarry >= 0 ? _lineCarry : -1;
        }

        /// <summary>
        ///     Tells whether an indicator starts the header of a block scalar.
        /// </summary>
        /// <param name="p">The offset of <c>|</c> or <c>&gt;</c>.</param>
        /// <param name="e">The end of the line.</param>
        /// <param name="digit">Receives the indentation indicator, or 0.</param>
        /// <returns><see langword="true"/> when only indicators and a comment follow on the line.</returns>
        private bool IsBlockScalarHeader(int p, int e, out int digit)
        {
            digit = 0;
            var q = p + 1;
            var count = 0;
            while (q < e && count < 2 && _t[q] is '+' or '-' or >= '1' and <= '9')
            {
                if (_t[q] is >= '1' and <= '9')
                {
                    digit = _t[q] - '0';
                }

                q++;
                count++;
            }

            while (q < e && _t[q] is ' ' or '\t')
            {
                q++;
            }

            return q >= e || _t[q] == '#';
        }

        /// <summary>
        ///     Skips an anchor or a tag.
        /// </summary>
        /// <param name="p">The offset of <c>&amp;</c> or <c>!</c>.</param>
        /// <param name="e">The end of the line.</param>
        /// <param name="kind">The indicator.</param>
        /// <returns>The offset after the property.</returns>
        private int SkipProperty(int p, int e, char kind)
        {
            var q = p + 1;
            if (kind == '!' && q < e && _t[q] == '<')
            {
                while (q < e && _t[q] != '>')
                {
                    q++;
                }

                return Math.Min(q + 1, e);
            }

            while (q < e && _t[q] is not (' ' or '\t'))
            {
                q++;
            }

            if (kind == '!')
            {
                PlanTagCharacters(p, q);
            }

            return q;
        }

        /// <summary>
        ///     Plans the replacement of the characters that the reader before SharpYaml took into a tag, and that SharpYaml does
        ///     not: in a tag of the secondary handle (two exclamation marks) an exclamation mark, in a tag that has no handle a
        ///     bracket, and in both a comma that is not the last character. The tags of a named handle are left alone, as the
        ///     reader before SharpYaml rejected these characters in them.
        /// </summary>
        /// <param name="p">The offset of the exclamation mark that starts the tag.</param>
        /// <param name="q">The offset after the tag.</param>
        private void PlanTagCharacters(int p, int q)
        {
            var suffix = p + 1;
            var secondary = false;
            if (suffix < q && _t[suffix] == '!')
            {
                suffix++;
                secondary = true;
                if (suffix == q)
                {
                    // A tag that is only the two exclamation marks has no suffix, which is no tag for SharpYaml
                    Replacements.Add(p + 1);
                }
            }
            else
            {
                // A word and an exclamation mark after it name a handle, whose tags are not relaxed
                var word = suffix;
                while (word < q && (char.IsAsciiLetterOrDigit(_t[word]) || _t[word] == '-'))
                {
                    word++;
                }

                if (word < q && _t[word] == '!')
                {
                    return;
                }
            }

            for (var i = suffix; i < q; i++)
            {
                if (IsReplaceableTagCharacter(i, q, secondary))
                {
                    Replacements.Add(i);
                }
            }
        }

        /// <summary>
        ///     Tells whether a character of the suffix of a tag is one that the reader before SharpYaml accepted.
        /// </summary>
        /// <param name="i">The offset of the character.</param>
        /// <param name="q">The offset after the tag.</param>
        /// <param name="secondary">Whether the tag has the secondary handle.</param>
        /// <returns><see langword="true"/> for an exclamation mark after the secondary handle, a bracket in a tag without a handle, and a comma that is not the last character.</returns>
        private bool IsReplaceableTagCharacter(int i, int q, bool secondary)
        {
            var c = _t[i];
            if (c == ',')
            {
                return i < q - 1;
            }

            return secondary ? c == '!' : c is '[' or ']';
        }

        /// <summary>
        ///     Reads an alias; when the name ends in the colon of a key, plans a space before the colon.
        /// </summary>
        /// <param name="p">The offset of <c>*</c>.</param>
        /// <param name="e">The end of the line.</param>
        /// <param name="blockContext">Whether the alias is in block context, where the key is noted.</param>
        /// <returns>The offset after the alias, and after the colon when it was a key.</returns>
        private int LexAlias(int p, int e, bool blockContext)
        {
            var q = p + 1;
            while (q < e && _t[q] is not (' ' or '\t') && (blockContext || !IsFlowIndicator(_t[q])))
            {
                q++;
            }

            if (q - 1 > p && _t[q - 1] == ':' && BlankOrEnd(q, e))
            {
                Add(q - 1, 1);
                if (blockContext)
                {
                    _lineKey = _lineNode;
                    _lineNode = -1;
                    _atNode = true;
                }

                return q;
            }

            if (blockContext)
            {
                _atNode = false;
            }

            return q;
        }

        /// <summary>
        ///     Gets the indentation of the lines of a block scalar from its indentation indicator.
        /// </summary>
        /// <param name="digit">The indentation indicator, or 0 when there is none.</param>
        /// <returns>The indentation, or -1 when it is found from the first line with text.</returns>
        private int ScalarBodyIndent(int digit)
        {
            if (digit == 0)
            {
                return -1;
            }

            return _scalarOwner >= 0 ? _scalarOwner + digit : digit;
        }

        /// <summary>
        ///     Plans the spaces of the first token of a line inside a flow collection and reads the line.
        /// </summary>
        /// <param name="ls">The start of the line.</param>
        /// <param name="e">The end of the line.</param>
        /// <param name="spaces">The number of spaces that start the line.</param>
        /// <param name="blank">Whether the line has only white space.</param>
        private void ProcessFlowLine(int ls, int e, int spaces, bool blank)
        {
            if (blank)
            {
                return;
            }

            var p = ls + spaces;
            var c = _t[p];
            if (c == '#')
            {
                return;
            }

            var continuation = _flowPlainOpen && c is not (',' or ']' or '}' or '[' or '{');
            if (!continuation)
            {
                switch (c)
                {
                    case ']' or '}' or '"' or '\'' or ',' or '*' or '&' or '!' or '?':
                        Add(ls, Math.Clamp(_outerCol - spaces, 1, MaxSpacesPerLine));
                        break;
                    case '[' or '{':
                        Add(ls, 1);
                        break;
                    default:
                        break;
                }
            }

            p = LexFlow(ls, p, e, continuation);
            if (_mode == Mode.Block)
            {
                _atNode = false;
                LexBlock(ls, p, e);
            }
        }

        /// <summary>
        ///     Reads the tokens of a line inside a flow collection.
        /// </summary>
        /// <param name="ls">The start of the line.</param>
        /// <param name="p">The offset to read from.</param>
        /// <param name="e">The end of the line.</param>
        /// <param name="forcePlain">Whether the first token is the continuation of a plain scalar.</param>
        /// <returns>The offset where the lexer stopped: after the closing indicator of the outermost collection, or the end of the line.</returns>
        private int LexFlow(int ls, int p, int e, bool forcePlain)
        {
            while (p < e)
            {
                var c = _t[p];
                if (c is ' ' or '\t')
                {
                    p++;
                    continue;
                }

                if (c == '#')
                {
                    return e;
                }

                if (forcePlain)
                {
                    forcePlain = false;
                    p = LexFlowPlain(p, e);
                    continue;
                }

                switch (c)
                {
                    case '[' or '{':
                        _flowDepth++;
                        _flowLastQuoted = false;
                        _flowPlainOpen = false;
                        p++;
                        continue;
                    case ']' or '}':
                        _flowPlainOpen = false;
                        _flowLastQuoted = false;
                        p++;
                        if (c == '}' && p < e && _t[p] == '#')
                        {
                            Add(p, 1);
                        }

                        if (--_flowDepth == 0)
                        {
                            _mode = Mode.Block;
                            return p;
                        }

                        continue;
                    case ',' or ':' when c == ',' || BlankOrEnd(p + 1, e) || IsFlowIndicator(_t[p + 1]) || _flowLastQuoted:
                        _flowLastQuoted = false;
                        _flowPlainOpen = false;
                        p++;
                        continue;
                    case '"' or '\'':
                        var close = FindQuoteEnd(p + 1, e, c);
                        _flowPlainOpen = false;
                        if (close < 0)
                        {
                            _mode = c == '\'' ? Mode.Single : Mode.Double;
                            _quoteCol = p - ls;
                            _quoteInFlow = true;
                            return e;
                        }

                        p = close + 1;
                        _flowLastQuoted = true;
                        if (c == '\'' && p < e && _t[p] == '#')
                        {
                            Add(p, 1);
                        }

                        continue;
                    case '?' when BlankOrEnd(p + 1, e):
                        _flowPlainOpen = false;
                        p++;
                        continue;
                    case '&' or '!':
                        _flowPlainOpen = false;
                        p = SkipFlowProperty(p, e, c);
                        continue;
                    case '*':
                        _flowPlainOpen = false;
                        _flowLastQuoted = false;
                        p = LexAlias(p, e, blockContext: false);
                        continue;
                    default:
                        p = LexFlowPlain(p, e);
                        continue;
                }
            }

            return p;
        }

        /// <summary>
        ///     Skips an anchor or a tag inside a flow collection, which ends at white space or a flow indicator.
        /// </summary>
        /// <param name="p">The offset of <c>&amp;</c> or <c>!</c>.</param>
        /// <param name="e">The end of the line.</param>
        /// <param name="kind">The indicator.</param>
        /// <returns>The offset after the property.</returns>
        private int SkipFlowProperty(int p, int e, char kind)
        {
            var q = p + 1;
            if (kind == '!' && q < e && _t[q] == '<')
            {
                while (q < e && _t[q] != '>')
                {
                    q++;
                }

                return Math.Min(q + 1, e);
            }

            while (q < e && _t[q] is not (' ' or '\t') && !IsFlowIndicator(_t[q]))
            {
                q++;
            }

            return q;
        }

        /// <summary>
        ///     Tells whether a plain scalar of a flow collection ends before a character.
        /// </summary>
        /// <param name="q">The offset of the character.</param>
        /// <param name="e">The end of the line.</param>
        /// <returns><see langword="true"/> for a flow indicator, a colon that ends a key, and white space before a comment.</returns>
        private bool EndsFlowPlain(int q, int e)
        {
            var ch = _t[q];
            if (IsFlowIndicator(ch))
            {
                return true;
            }

            if (ch == ':')
            {
                return BlankOrEnd(q + 1, e) || IsFlowIndicator(_t[q + 1]);
            }

            return ch is ' ' or '\t' && q + 1 < e && _t[q + 1] == '#';
        }

        /// <summary>
        ///     Reads a plain scalar inside a flow collection.
        /// </summary>
        /// <param name="p">The start of the scalar, or of the continuation line.</param>
        /// <param name="e">The end of the line.</param>
        /// <returns>The offset where the scalar ends.</returns>
        private int LexFlowPlain(int p, int e)
        {
            var q = p;
            var hitEnd = true;
            while (q < e)
            {
                if (EndsFlowPlain(q, e))
                {
                    hitEnd = false;
                    break;
                }

                q++;
            }

            if (q == p)
            {
                q = p + 1;
            }

            _flowLastQuoted = false;
            _flowPlainOpen = hitEnd;
            return q;
        }

        /// <summary>
        ///     Plans the spaces of a continuation line of a quoted scalar and reads the rest of the line.
        /// </summary>
        /// <param name="ls">The start of the line.</param>
        /// <param name="e">The end of the line.</param>
        /// <param name="spaces">The number of spaces that start the line.</param>
        /// <param name="blank">Whether the line has only white space.</param>
        private void ContinueQuoted(int ls, int e, int spaces, bool blank)
        {
            if (blank)
            {
                return;
            }

            var single = _mode == Mode.Single;
            if (single)
            {
                Add(ls, Math.Min(_quoteCol - spaces, MaxSpacesPerLine));
            }
            else
            {
                var b = ls + spaces;
                while (b < e && _t[b] is ' ' or '\t')
                {
                    b++;
                }

                Add(ls, Math.Min(b - ls - spaces, MaxSpacesPerLine));
            }

            var close = FindQuoteEnd(ls, e, single ? '\'' : '"');
            if (close < 0)
            {
                return;
            }

            var p = close + 1;
            if (single && p < e && _t[p] == '#')
            {
                Add(p, 1);
            }

            if (_quoteInFlow)
            {
                _mode = Mode.Flow;
                _flowLastQuoted = true;
                _flowPlainOpen = false;
                p = LexFlow(ls, p, e, false);
                if (_mode == Mode.Block)
                {
                    _atNode = false;
                    LexBlock(ls, p, e);
                }
            }
            else
            {
                _mode = Mode.Block;
                _atNode = false;
                LexBlock(ls, p, e);
            }
        }

        /// <summary>
        ///     Finds the closing quote of a quoted scalar on a line.
        /// </summary>
        /// <param name="from">The offset to search from, after the opening quote or at the start of a continuation line.</param>
        /// <param name="e">The end of the line.</param>
        /// <param name="quote">The quote character.</param>
        /// <returns>The offset of the closing quote, or -1 when the scalar continues on the next line.</returns>
        private int FindQuoteEnd(int from, int e, char quote)
        {
            var q = from;
            while (q < e)
            {
                var ch = _t[q];
                if (quote == '"' && ch == '\\')
                {
                    q += 2;
                    continue;
                }

                if (ch == quote)
                {
                    if (quote == '\'' && q + 1 < e && _t[q + 1] == '\'')
                    {
                        q += 2;
                        continue;
                    }

                    return q;
                }

                q++;
            }

            return -1;
        }

        /// <summary>
        ///     Plans spaces at an offset, within the budget.
        /// </summary>
        /// <param name="offset">The offset in the text.</param>
        /// <param name="count">The number of spaces.</param>
        private void Add(int offset, int count)
        {
            if (count <= 0 || _budget < count)
            {
                return;
            }

            _budget -= count;
            var last = Insertions.Count - 1;
            if (last >= 0 && Insertions[last].Offset == offset)
            {
                Insertions[last] = (offset, Insertions[last].Count + count);
            }
            else
            {
                Insertions.Add((offset, count));
            }
        }

        /// <summary>
        ///     Tells whether a line starts a document or ends one.
        /// </summary>
        /// <param name="ls">The start of the line.</param>
        /// <param name="e">The end of the line.</param>
        /// <returns><see langword="true"/> for <c>---</c> or <c>...</c> at the start of the line, followed by white space or the end.</returns>
        private bool IsDocumentMarker(int ls, int e) =>
            e - ls >= 3 && _t[ls] is '-' or '.' && _t[ls + 1] == _t[ls] && _t[ls + 2] == _t[ls]
            && (e - ls == 3 || _t[ls + 3] is ' ' or '\t');

        /// <summary>
        ///     Tells whether a range holds only spaces and tabs.
        /// </summary>
        /// <param name="from">The start of the range.</param>
        /// <param name="to">The end of the range.</param>
        /// <returns><see langword="true"/> when the range is empty or white space.</returns>
        private bool IsBlank(int from, int to)
        {
            for (var i = from; i < to; i++)
            {
                if (_t[i] is not (' ' or '\t'))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        ///     Tells whether the offset is the end of the line or white space.
        /// </summary>
        /// <param name="i">The offset.</param>
        /// <param name="e">The end of the line.</param>
        /// <returns><see langword="true"/> when no character follows on the line, or it is a space or a tab.</returns>
        private bool BlankOrEnd(int i, int e) => i >= e || _t[i] is ' ' or '\t';

        /// <summary>
        ///     Tells whether a character is a flow indicator.
        /// </summary>
        /// <param name="c">The character.</param>
        /// <returns><see langword="true"/> for a comma, a bracket, or a brace.</returns>
        private static bool IsFlowIndicator(char c) => c is ',' or '[' or ']' or '{' or '}';
    }
}
