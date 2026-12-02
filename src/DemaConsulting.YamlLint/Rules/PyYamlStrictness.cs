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

using System.Globalization;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Finds text that the YAML scanner of this library accepts (YAML 1.2) but that PyYAML, and therefore Python
///     yamllint (YAML 1.1), reports as a syntax error.
/// </summary>
/// <remarks>
///     <para>
///         The YAML reader of this library follows YAML 1.2 and is more permissive than PyYAML in a few well-known
///         places. This unit is the strictness layer that closes the gap for the places that can be matched
///         exactly: it reads the tokens and the text that the reader produced and reports the position and the reason
///         that PyYAML gives for the same text. It never rejects text that PyYAML accepts, and it does not
///         replace the reader: the text that the reader rejects is reported by the reader.
///     </para>
///     <para>
///         The failures are of two kinds, as in PyYAML. A scanner failure (a tab where a token must start, an anchor
///         name with a character that is not allowed, a malformed <c>%YAML</c> directive, a directive that a
///         block scalar without indentation leaves behind) stops the token stream at that place; the
///         <see cref="TokenStream"/> applies it, so that the rules check the tokens before it, as yamllint does. A
///         parser failure (a document marker out of place, a key that is missing, a colon or a question mark in a
///         flow collection that PyYAML reads differently, a block scalar at the top level whose content is not
///         indented) does not stop the token stream; the syntax check reports it.
///     </para>
///     <para>
///         The reasons are the problem texts of PyYAML, so a message here can be compared with the one of yamllint;
///         where one reason would not be exact for every text that reaches the same check, the message describes the
///         cause instead. The unit is stateless, synchronous, and safe for concurrent use.
///     </para>
/// </remarks>
internal static class PyYamlStrictness
{
    /// <summary>
    ///     The characters that may follow an anchor or alias name, besides white space and the end of the line, in PyYAML.
    /// </summary>
    private const string NameTerminators = "?:,]}%@`";

    /// <summary>
    ///     The message of a tab that is outside any token and any comment.
    /// </summary>
    private const string TabMessage = "found character '\\t' that cannot start any token";

    /// <summary>
    ///     The message of a block scalar at the top level whose content is not indented.
    /// </summary>
    private const string TopLevelScalarMessage =
        "the content of a block scalar at the top level of a document must be indented by at least one space";

    /// <summary>
    ///     The message of a value indicator where PyYAML expects the content of a node.
    /// </summary>
    private const string NodeContentMessage = "expected the node content, but found ':'";

    /// <summary>
    ///     Finds the first failure that the PyYAML scanner reports for a text that this library's reader accepts.
    /// </summary>
    /// <param name="document">The document whose text was scanned. Must not be <see langword="null"/>.</param>
    /// <param name="tokens">The tokens of the document, in stream order. Must not be <see langword="null"/>.</param>
    /// <param name="comments">
    ///     The extents of the comments of the document as pairs of the offset of the number sign and the offset after
    ///     the last character. Must not be <see langword="null"/>.
    /// </param>
    /// <returns>The first failure in the text, or <see langword="null"/> when the PyYAML scanner reads the text.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public static TokenFailure? FindScannerFailure(
        SourceDocument document,
        IReadOnlyList<SourceToken> tokens,
        IReadOnlyList<(int Start, int End)> comments)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(tokens);
        ArgumentNullException.ThrowIfNull(comments);

        // The failure that comes first in the text is the one that PyYAML meets; on a tie, the more specific one
        var best = FindYamlDirective(document.Text, tokens);
        best = Earlier(best, FindAnchorName(document.Text, tokens));
        best = Earlier(best, FindDirectiveName(document.Text, tokens));
        best = Earlier(best, FindReservedStart(document.Text, tokens));
        best = Earlier(best, FindTopLevelScalarFailure(document, tokens, scannerLevel: true));
        best = Earlier(best, FindTab(document.Text, tokens, comments));
        return ToFailure(document, best);
    }

    /// <summary>
    ///     Finds the first failure that the PyYAML parser reports for tokens that this library's reader produced.
    /// </summary>
    /// <param name="document">The document whose tokens are checked. Must not be <see langword="null"/>.</param>
    /// <returns>The first failure in the stream, or <see langword="null"/> when the PyYAML parser accepts the tokens.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public static TokenFailure? FindParserFailure(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        // After a failure of the scanner the stream is cut where PyYAML stopped. The last token may start a possible
        // key that the scanner of PyYAML has not resolved: it holds the key and the tokens behind it back, and meets
        // the failure before the parser can judge them, so a failure of the parser there is not one
        var tokens = document.Tokens.Tokens;
        var best = FindDocumentMarkerFailure(document, tokens);
        best = Earlier(best, FindTopLevelScalarFailure(document, tokens, scannerLevel: false));
        best = Earlier(best, FindCollectionFailure(document, tokens));
        if (best is { } found && document.Tokens.Failure is not null && found.Index >= PendingKeyStart(tokens))
        {
            best = null;
        }

        return ToFailure(document, best);
    }

    /// <summary>
    ///     Finds where the possible simple key that is still open at the end of a cut token stream starts.
    /// </summary>
    /// <param name="tokens">The tokens of a document whose stream was cut at a failure of the scanner.</param>
    /// <returns>
    ///     The offset where the key starts, including the tags and anchors before it, or <see cref="int.MaxValue"/>
    ///     when the last token cannot start a key or closes one.
    /// </returns>
    private static int PendingKeyStart(IReadOnlyList<SourceToken> tokens)
    {
        var last = tokens.Count - 1;
        if (last < 0 || tokens[last].Kind is not (TokenKind.Scalar or TokenKind.Alias or TokenKind.Anchor or TokenKind.Tag
            or TokenKind.FlowSequenceStart or TokenKind.FlowMappingStart))
        {
            return int.MaxValue;
        }

        // Anchors and tags go with the node, so the key starts at the first of them
        var first = last;
        while (first > 0 && tokens[first - 1].Kind is TokenKind.Anchor or TokenKind.Tag)
        {
            first--;
        }

        return tokens[first].Start.Index;
    }

    /// <summary>
    ///     Picks the failure with the lower offset; the first one wins a tie.
    /// </summary>
    /// <param name="current">The failure so far, or <see langword="null"/>.</param>
    /// <param name="candidate">The failure to compare, or <see langword="null"/>.</param>
    /// <returns>The failure that is earlier in the text.</returns>
    private static Problem? Earlier(Problem? current, Problem? candidate) =>
        candidate is { } later && (current is not { } first || later.Index < first.Index) ? candidate : current;

    /// <summary>
    ///     Turns a problem into a failure with a position.
    /// </summary>
    /// <param name="document">The document that the offset belongs to.</param>
    /// <param name="problem">The problem, or <see langword="null"/>.</param>
    /// <returns>The failure, or <see langword="null"/> when there is no problem.</returns>
    private static TokenFailure? ToFailure(SourceDocument document, Problem? problem) =>
        problem is { } found
            ? new TokenFailure(document.GetPosition(Math.Clamp(found.Index, 0, document.Text.Length)), found.Message)
            : null;

    /// <summary>
    ///     Finds the first tab that is not inside a quoted scalar, a block scalar, or a comment.
    /// </summary>
    /// <remarks>
    ///     PyYAML skips only spaces between tokens, and it ends a plain scalar at a tab, so a tab anywhere else (between
    ///     tokens, after a value, inside a plain scalar, or in the indentation) cannot start a token. Whether a tab inside
    ///     the header or the content of a block scalar is accepted depends on the indentation, so it is left alone.
    /// </remarks>
    /// <param name="text">The text of the document.</param>
    /// <param name="tokens">The tokens of the document.</param>
    /// <param name="comments">The extents of the comments.</param>
    /// <returns>The problem at the first such tab, or <see langword="null"/> when there is none.</returns>
    private static Problem? FindTab(
        string text,
        IReadOnlyList<SourceToken> tokens,
        IReadOnlyList<(int Start, int End)> comments)
    {
        var first = text.IndexOf('\t');
        if (first < 0)
        {
            return null;
        }

        // The places where a tab is accepted, merged in text order: comments, quoted scalars, and the content of block
        // scalars (the header line of a block scalar takes only spaces and a comment)
        var spans = new List<(int Start, int End)>(comments);
        spans.AddRange(tokens
            .Where(token => token.Kind == TokenKind.Scalar && token.ScalarStyle != TokenScalarStyle.Plain)
            .Select(token => (token.IsBlockScalar ? HeaderEnd(text, token) : token.Start.Index, token.End.Index)));
        spans.Sort();
        var merged = new List<(int Start, int End)>();
        foreach (var span in spans)
        {
            if (merged.Count > 0 && span.Start <= merged[^1].End)
            {
                merged[^1] = (merged[^1].Start, Math.Max(merged[^1].End, span.End));
            }
            else
            {
                merged.Add(span);
            }
        }

        var next = 0;
        for (var tab = first; tab >= 0;)
        {
            while (next < merged.Count && merged[next].End <= tab)
            {
                next++;
            }

            if (next >= merged.Count || merged[next].Start > tab)
            {
                // PyYAML skips the rest of the line of a directive that it does not read (the reader skips it as well)
                var lineEnd = text.IndexOf('\n', tab);
                var lineStart = text.LastIndexOf('\n', tab) + 1;
                if (text[lineStart] == '%'
                    && !IsDirective(text, lineStart, lineEnd < 0 ? text.Length : lineEnd, "%YAML")
                    && !IsDirective(text, lineStart, lineEnd < 0 ? text.Length : lineEnd, "%TAG"))
                {
                    tab = lineEnd < 0 ? -1 : text.IndexOf('\t', lineEnd);
                    continue;
                }

                return new Problem(tab, DescribeTab(text, tokens, tab));
            }

            // The tab is accepted: continue after the span that holds it
            tab = text.IndexOf('\t', merged[next].End);
        }

        return null;
    }

    /// <summary>
    ///     Determines whether the text at an offset is a given directive name, followed by a space or the end of the line.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="start">The offset of the percent sign.</param>
    /// <param name="end">The end of the directive.</param>
    /// <param name="name">The name with the percent sign.</param>
    /// <returns><see langword="true"/> when the name is there and ends the word.</returns>
    private static bool IsDirective(string text, int start, int end, string name) =>
        string.CompareOrdinal(text, start, name, 0, name.Length) == 0
        && (end <= start + name.Length || text[start + name.Length] is ' ' or '\t');

    /// <summary>
    ///     Finds the end of the header line of a block scalar.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="scalar">The block scalar token.</param>
    /// <returns>The offset of the line break that ends the header, or the end of the scalar when there is none.</returns>
    private static int HeaderEnd(string text, SourceToken scalar)
    {
        var end = text.IndexOf('\n', scalar.Start.Index);
        return end < 0 || end > scalar.End.Index ? scalar.End.Index : end;
    }

    /// <summary>
    ///     Builds the message for a tab: the generic one, or the one that PyYAML gives for a tab in a block scalar header.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="tokens">The tokens of the document.</param>
    /// <param name="tab">The offset of the tab.</param>
    /// <returns>The reason of the PyYAML error.</returns>
    private static string DescribeTab(string text, IReadOnlyList<SourceToken> tokens, int tab)
    {
        var header = tokens.FirstOrDefault(token =>
            token.IsBlockScalar && token.Start.Index < tab && tab < HeaderEnd(text, token));
        if (header is null)
        {
            return TabMessage;
        }

        // A tab right after the indicators of the header, or after spaces that follow them
        var i = header.Start.Index + 1;
        while (i < tab && text[i] is '+' or '-' or (>= '0' and <= '9'))
        {
            i++;
        }

        return i == tab
            ? "expected chomping or indentation indicators, but found '\\t'"
            : "expected a comment or a line break, but found '\\t'";
    }

    /// <summary>
    ///     Finds the first anchor or alias name that PyYAML does not read as a name.
    /// </summary>
    /// <remarks>
    ///     PyYAML reads letters, digits, hyphens, and underscores as an anchor name, and the name must be followed by
    ///     white space, the end of the line, or one of a few indicators. A name that stops at another character is a
    ///     scanner error, as is an empty name. A name that stops at one of the indicators (such as <c>&amp;a:</c>) is
    ///     read differently by PyYAML, not rejected at the name, so it is left alone.
    /// </remarks>
    /// <param name="text">The text of the document.</param>
    /// <param name="tokens">The tokens of the document.</param>
    /// <returns>The problem at the first bad name, or <see langword="null"/> when there is none.</returns>
    private static Problem? FindAnchorName(string text, IReadOnlyList<SourceToken> tokens)
    {
        foreach (var token in tokens)
        {
            if (token.Kind is not (TokenKind.Anchor or TokenKind.Alias))
            {
                continue;
            }

            var name = token.Value;
            var length = 0;
            while (length < name.Length && IsNameCharacter(name[length]))
            {
                length++;
            }

            if (length == name.Length)
            {
                continue;
            }

            // An empty name is always an error; a name that stops at an indicator is read differently, not rejected
            var index = token.Start.Index + 1 + length;
            if (length > 0 && NameTerminators.Contains(name[length]))
            {
                continue;
            }

            if (index < text.Length)
            {
                return new Problem(index, "expected alphabetic or numeric character, but found " + Repr(text, index));
            }
        }

        return null;
    }

    /// <summary>
    ///     Finds the first directive line whose name PyYAML does not read as a name.
    /// </summary>
    /// <remarks>
    ///     A line that starts with a percent sign is a directive, also one that the reader skips (a directive it does not
    ///     know, which has no token). PyYAML reads letters, digits, hyphens, and underscores as the name, and the name
    ///     must be followed by a space or the end of the line, so a tab after the name is a scanner error.
    /// </remarks>
    /// <param name="text">The text of the document.</param>
    /// <param name="tokens">The tokens of the document.</param>
    /// <returns>The problem at the first bad name, or <see langword="null"/> when there is none.</returns>
    private static Problem? FindDirectiveName(string text, IReadOnlyList<SourceToken> tokens)
    {
        var from = 0;
        foreach (var token in tokens)
        {
            // The text between the tokens holds the directives that the reader skipped
            for (var p = text.IndexOf('%', from, Math.Max(0, token.Start.Index - from));
                 p >= 0;
                 p = p + 1 < token.Start.Index ? text.IndexOf('%', p + 1, token.Start.Index - p - 1) : -1)
            {
                if ((p == 0 || text[p - 1] == '\n') && CheckDirectiveName(text, p) is { } skipped)
                {
                    return skipped;
                }
            }

            if (token.Kind == TokenKind.Directive && CheckDirectiveName(text, token.Start.Index) is { } known)
            {
                return known;
            }

            from = Math.Max(from, token.End.Index);
        }

        return null;
    }

    /// <summary>
    ///     Checks the name of the directive that starts at an offset.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="start">The offset of the percent sign.</param>
    /// <returns>The problem at the character that ends the name wrongly, or <see langword="null"/> when the name is fine.</returns>
    private static Problem? CheckDirectiveName(string text, int start)
    {
        var end = start + 1;
        while (end < text.Length && IsNameCharacter(text[end]))
        {
            end++;
        }

        return end == start + 1 || (end < text.Length && text[end] is not (' ' or '\r' or '\n'))
            ? new Problem(end, "expected alphabetic or numeric character, but found " + Repr(text, end))
            : null;
    }

    /// <summary>
    ///     Finds the first plain scalar that starts with a character that PyYAML reserves.
    /// </summary>
    /// <remarks>
    ///     A percent sign, an at sign, and a backtick cannot start a plain scalar in PyYAML, and the percent sign
    ///     is a directive only at the start of a line. The reader accepts such a scalar, for example the value of
    ///     <c>format: %Y</c>.
    /// </remarks>
    /// <param name="text">The text of the document.</param>
    /// <param name="tokens">The tokens of the document.</param>
    /// <returns>The problem at the first such scalar, or <see langword="null"/> when there is none.</returns>
    private static Problem? FindReservedStart(string text, IReadOnlyList<SourceToken> tokens)
    {
        foreach (var token in tokens)
        {
            if (token is { Kind: TokenKind.Scalar, ScalarStyle: TokenScalarStyle.Plain }
                && token.End.Index > token.Start.Index
                && text[token.Start.Index] is '%' or '@' or '`')
            {
                return new Problem(
                    token.Start.Index,
                    $"found character {Repr(text, token.Start.Index)} that cannot start any token");
            }
        }

        return null;
    }

    /// <summary>
    ///     Finds the first <c>%YAML</c> directive that PyYAML does not read.
    /// </summary>
    /// <remarks>
    ///     PyYAML reads the word <c>%YAML</c>, spaces, a number, a period, a number, spaces, and an optional comment, and
    ///     nothing else: another white space character, a missing number, or text after the version is a scanner error.
    /// </remarks>
    /// <param name="text">The text of the document.</param>
    /// <param name="tokens">The tokens of the document.</param>
    /// <returns>The problem at the first bad directive, or <see langword="null"/> when there is none.</returns>
    private static Problem? FindYamlDirective(string text, IReadOnlyList<SourceToken> tokens)
    {
        foreach (var token in tokens)
        {
            var start = token.Start.Index;
            var end = token.End.Index;
            if (token.Kind != TokenKind.Directive
                || string.CompareOrdinal(text, start, "%YAML", 0, 5) != 0
                || (end > start + 5 && text[start + 5] != ' '))
            {
                continue;
            }

            var i = start + 5;
            while (i < end && text[i] == ' ')
            {
                i++;
            }

            if (!IsDigitAt(text, i))
            {
                return new Problem(i, "expected a digit, but found " + Repr(text, i));
            }

            while (IsDigitAt(text, i))
            {
                i++;
            }

            if (i >= text.Length || text[i] != '.')
            {
                return new Problem(i, "expected a digit or '.', but found " + Repr(text, i));
            }

            i++;
            if (!IsDigitAt(text, i))
            {
                return new Problem(i, "expected a digit, but found " + Repr(text, i));
            }

            while (IsDigitAt(text, i))
            {
                i++;
            }

            if (i < end && text[i] != ' ')
            {
                return new Problem(i, "expected a digit or ' ', but found " + Repr(text, i));
            }

            while (i < end && text[i] == ' ')
            {
                i++;
            }

            // The extent of the directive stops before a comment, so anything left is text that PyYAML does not expect
            if (i < end)
            {
                return new Problem(i, "expected a comment or a line break, but found " + Repr(text, i));
            }
        }

        return null;
    }

    /// <summary>
    ///     Finds a block scalar at the top level of a document whose content is not indented.
    /// </summary>
    /// <remarks>
    ///     YAML 1.2 lets the content of a block scalar that is the whole document start in column 1. PyYAML requires at
    ///     least one space, so the scalar ends before its first line, and that line is read as the next token: a tab or
    ///     a directive with a bad name (a percent sign) is a scanner failure, a directive with a good name is left alone,
    ///     and anything else is a parser failure. A scalar with an indentation indicator is left alone.
    /// </remarks>
    /// <param name="document">The document that the tokens belong to.</param>
    /// <param name="tokens">The tokens of the document.</param>
    /// <param name="scannerLevel">
    ///     <see langword="true"/> to report only the scanner failure (a tab or a bad directive name),
    ///     <see langword="false"/> to report only the parser failure.
    /// </param>
    /// <returns>The problem at the first such scalar, or <see langword="null"/> when there is none.</returns>
    private static Problem? FindTopLevelScalarFailure(
        SourceDocument document,
        IReadOnlyList<SourceToken> tokens,
        bool scannerLevel)
    {
        for (var i = 0; i < tokens.Count; i++)
        {
            if (!tokens[i].IsBlockScalar || !IsTopLevel(tokens, i))
            {
                continue;
            }

            var found = FirstUnindentedLine(document, tokens[i]);
            if (found < 0)
            {
                continue;
            }

            // A line that starts with a percent sign is read as a directive, whose name PyYAML checks; a tab cannot
            // start a token
            var text = document.Text;
            if (text[found] == '\t')
            {
                return scannerLevel ? new Problem(found, TabMessage) : null;
            }

            if (text[found] != '%')
            {
                return scannerLevel ? null : new Problem(found, TopLevelScalarMessage);
            }

            var name = found + 1;
            while (name < text.Length && IsNameCharacter(text[name]))
            {
                name++;
            }

            var badName = name == found + 1 || (name < text.Length && text[name] is not (' ' or '\r' or '\n'));
            return scannerLevel && badName
                ? new Problem(name, "expected alphabetic or numeric character, but found " + Repr(text, name))
                : null;
        }

        return null;
    }

    /// <summary>
    ///     Determines whether the token at an index is the root node of its document.
    /// </summary>
    /// <param name="tokens">The tokens of the document.</param>
    /// <param name="index">The index of the token.</param>
    /// <returns>
    ///     <see langword="true"/> when only tags and anchors stand between the token and the start of the stream or of a
    ///     document.
    /// </returns>
    private static bool IsTopLevel(IReadOnlyList<SourceToken> tokens, int index)
    {
        // An anchor name that PyYAML would end early (at a colon, for example) makes the rest a different token
        var before = index - 1;
        while (before >= 0
               && (tokens[before].Kind == TokenKind.Tag
                   || (tokens[before].Kind == TokenKind.Anchor && tokens[before].Value.All(IsNameCharacter))))
        {
            before--;
        }

        return before < 0 || tokens[before].Kind is TokenKind.StreamStart or TokenKind.DocumentStart;
    }

    /// <summary>
    ///     Determines whether a line is a document start or end marker (three hyphens or periods, then a space or the end).
    /// </summary>
    /// <param name="line">The text of the line.</param>
    /// <returns><see langword="true"/> when the line is a marker, which ends a block scalar in column 1.</returns>
    private static bool IsDocumentMarker(string line) =>
        line.Length >= 3 && (line.StartsWith("---", StringComparison.Ordinal) || line.StartsWith("...", StringComparison.Ordinal))
        && (line.Length == 3 || line[3] is ' ' or '\t');

    /// <summary>
    ///     Determines whether the header of a block scalar has an indentation indicator.
    /// </summary>
    /// <remarks>
    ///     The indicator is the digit that follows the <c>|</c> or <c>&gt;</c>, before or after a chomping sign; a digit
    ///     elsewhere in the header (in an anchor name, for example) is not one.
    /// </remarks>
    /// <param name="text">The text of the document.</param>
    /// <param name="start">The offset of the block scalar token, which is its <c>|</c> or <c>&gt;</c>.</param>
    /// <returns><see langword="true"/> when a digit follows the style indicator, with an optional chomping sign in between.</returns>
    private static bool HasIndentationIndicator(string text, int start)
    {
        if (start < 0 || start >= text.Length || text[start] is not ('|' or '>'))
        {
            return false;
        }

        var next = start + 1;
        if (next < text.Length && text[next] is '+' or '-')
        {
            next++;
        }

        return next < text.Length && char.IsAsciiDigit(text[next]);
    }

    /// <summary>
    ///     Finds the offset where PyYAML meets the text that a top-level block scalar leaves behind.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="scalar">The block scalar token.</param>
    /// <returns>
    ///     The offset of the first character of the first content line when it is in column 1; the offset of the first
    ///     character of the first later line that is not a comment when the content starts with comment lines in
    ///     column 1; otherwise -1.
    /// </returns>
    private static int FirstUnindentedLine(SourceDocument document, SourceToken scalar)
    {
        var lines = document.Lines;
        if (HasIndentationIndicator(document.Text, scalar.Start.Index))
        {
            return -1;
        }

        // The first line with content decides where the content is indented
        var skippedComment = false;
        for (var n = scalar.Start.Line; n < lines.Count && lines[n].StartIndex < scalar.End.Index; n++)
        {
            var line = lines[n];
            var trimmed = line.Text.TrimStart(' ');
            if (trimmed.Length == 0)
            {
                continue;
            }

            if (skippedComment)
            {
                // Comment lines in column 1 are skipped by PyYAML, and the first line after them is the next token
                if (trimmed[0] != '#')
                {
                    return IsDocumentMarker(line.Text) ? -1 : line.StartIndex + (line.Text.Length - trimmed.Length);
                }

                continue;
            }

            if (line.Text[0] == ' ' || IsDocumentMarker(line.Text))
            {
                return -1;
            }

            if (line.Text[0] != '#')
            {
                return line.StartIndex;
            }

            skippedComment = true;
        }

        return -1;
    }

    /// <summary>
    ///     Finds the first document marker that PyYAML does not accept where it is.
    /// </summary>
    /// <remarks>
    ///     YAML 1.2 lets a document start without a start marker after a document end marker, and a stream start with
    ///     a document end marker. PyYAML requires a start marker for every document but the first, and content for the
    ///     first document.
    /// </remarks>
    /// <param name="document">The document that the tokens belong to.</param>
    /// <param name="tokens">The tokens of the document.</param>
    /// <returns>The problem at the first misplaced marker or at the content after it, or <see langword="null"/>.</returns>
    private static Problem? FindDocumentMarkerFailure(SourceDocument document, IReadOnlyList<SourceToken> tokens)
    {
        for (var i = 0; i < tokens.Count; i++)
        {
            var kind = tokens[i].Kind;
            if (kind is not (TokenKind.StreamStart or TokenKind.DocumentEnd or TokenKind.Directive))
            {
                continue;
            }

            if (kind == TokenKind.DocumentEnd && (i == 0 || (i == 1 && tokens[0].Kind == TokenKind.StreamStart)))
            {
                return new Problem(tokens[i].Start.Index, "expected the node content, but found '<document end>'");
            }

            if (i + 1 >= tokens.Count)
            {
                continue;
            }

            // A document needs its start marker after a document end marker and after a directive, whether the
            // directive is a token or one that the reader skips; only the first document may go without
            var next = tokens[i + 1];
            if (next.Kind is TokenKind.DocumentStart or TokenKind.Directive or TokenKind.DocumentEnd)
            {
                continue;
            }

            var directive = kind == TokenKind.Directive
                            || HasDirectiveLine(document.Text, tokens[i].End.Index, next.Start.Index);
            if (next.Kind == TokenKind.StreamEnd ? directive : kind != TokenKind.StreamStart || directive)
            {
                return new Problem(next.Start.Index, $"expected '<document start>', but found '{Id(next.Kind)}'");
            }
        }

        return null;
    }

    /// <summary>
    ///     Determines whether a part of the text holds a line that starts with a percent sign, which is a directive.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="start">The offset where the part starts.</param>
    /// <param name="end">The offset where the part ends.</param>
    /// <returns><see langword="true"/> when a line starts with a percent sign inside the part.</returns>
    private static bool HasDirectiveLine(string text, int start, int end)
    {
        for (var i = Math.Max(0, start); i < Math.Min(end, text.Length); i++)
        {
            if (text[i] == '%' && (i == 0 || text[i - 1] == '\n'))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     Finds the first key, value, or entry of a collection that the PyYAML parser reads differently.
    /// </summary>
    /// <remarks>
    ///     PyYAML has no empty implicit key (<c>: value</c>), and a colon always ends a key in a flow collection, so a
    ///     colon that has no key before it on the same line, or two colons in a row, or a colon at the start of an
    ///     entry, are errors; a plain scalar that starts with a colon in a flow collection is a colon and a scalar to
    ///     PyYAML. A question mark inside a plain scalar of a flow collection starts an explicit key in PyYAML, which
    ///     is an error in the middle of an entry, and so is a second node in one entry. A tag that ends with a comma
    ///     in a flow collection takes the comma into its name in PyYAML, so the entry goes on after that comma.
    /// </remarks>
    /// <param name="document">The document whose tokens are checked.</param>
    /// <param name="tokens">The tokens of the document.</param>
    /// <returns>The problem at the first such place, or <see langword="null"/> when there is none.</returns>
    private static Problem? FindCollectionFailure(SourceDocument document, IReadOnlyList<SourceToken> tokens)
    {
        var text = document.Text;
        var flow = new Stack<FlowEntry>();

        // The block collections that are open, innermost last; for a mapping, whether it has a key for its next colon
        var blocks = new List<bool>();
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            var inFlow = flow.TryPeek(out var entry);
            var message = (string?)null;

            // The reader loses a colon that follows a comma, or that follows a quoted key directly and is followed by a
            // colon, so it is read from the text between the tokens
            if (inFlow && i > 0 && LostColon(text, tokens[i - 1].End.Index, token.Start.Index) is var lost and >= 0)
            {
                // A colon right behind a node is the colon of that node as a key (the key token is lost with it)
                if (lost == tokens[i - 1].End.Index
                    && tokens[i - 1].Kind is TokenKind.Scalar or TokenKind.Alias or TokenKind.FlowSequenceEnd
                        or TokenKind.FlowMappingEnd)
                {
                    entry!.AdoptKey(tokens[i - 1].End.Line);
                }

                if (entry!.Colon(document.GetPosition(lost).Line) is { } lostMessage)
                {
                    return new Problem(lost, lostMessage);
                }
            }

            switch (token.Kind)
            {
                case TokenKind.BlockMappingStart or TokenKind.BlockSequenceStart:
                    blocks.Add(token.Kind == TokenKind.BlockSequenceStart);
                    break;
                case TokenKind.BlockEnd when blocks.Count > 0:
                    blocks.RemoveAt(blocks.Count - 1);
                    break;
                case TokenKind.Anchor when !inFlow:
                    if (ColonAfterAnchor(tokens, i) is { } colon)
                    {
                        return new Problem(colon.Start.Index, "mapping values are not allowed here");
                    }

                    break;
                case TokenKind.FlowSequenceStart or TokenKind.FlowMappingStart:
                    message = entry?.Node(Id(token.Kind));
                    flow.Push(new FlowEntry(token.Kind == TokenKind.FlowSequenceStart));
                    break;
                case TokenKind.FlowSequenceEnd or TokenKind.FlowMappingEnd:
                    if (inFlow)
                    {
                        flow.Pop();
                    }

                    break;
                case TokenKind.FlowEntry when inFlow:
                    // A comma that ends a tag belongs to the tag in PyYAML, so the entry goes on
                    if (i > 0 && tokens[i - 1].Kind == TokenKind.Tag && tokens[i - 1].End.Index == token.Start.Index
                        && text[token.Start.Index] == ',')
                    {
                        entry!.SwallowComma(tokens[i - 1].Start.Line);
                    }
                    else
                    {
                        entry!.Reset();
                    }

                    break;
                case TokenKind.Key:
                    if (!IsEmptyKey(tokens, i))
                    {
                        entry?.SetKey(token);
                        if (!inFlow && blocks.Count > 0)
                        {
                            blocks[^1] = true;
                        }
                    }

                    break;
                case TokenKind.Value when !inFlow && blocks.Count > 0:
                    // PyYAML has no empty implicit key: a colon needs a key, and a key has one colon
                    if (!blocks[^1])
                    {
                        return new Problem(token.Start.Index, "expected <block end>, but found ':'");
                    }

                    blocks[^1] = false;
                    break;
                case TokenKind.Value when inFlow:
                    message = entry!.Colon(token.Start.Line);
                    break;
                case TokenKind.Scalar when inFlow && token.End.Index > token.Start.Index:
                    if (FlowScalarProblem(text, token, entry!) is { } scalarProblem)
                    {
                        return scalarProblem;
                    }

                    break;
                case TokenKind.Tag or TokenKind.Anchor when inFlow:
                    message = entry!.Property(Id(token.Kind), token.Kind == TokenKind.Tag);
                    break;
                case TokenKind.Alias when inFlow:
                    message = entry!.Node(Id(token.Kind));
                    break;
            }

            if (message is not null)
            {
                return new Problem(token.Start.Index, message);
            }
        }

        return null;
    }

    /// <summary>
    ///     Finds a colon that stands alone between two tokens, which the reader of this library does not report as a token.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="start">The offset where the gap starts: the end of the token before it.</param>
    /// <param name="end">The offset where the gap ends: the start of the token after it.</param>
    /// <returns>The offset of the colon, or -1 when the gap is not white space and one colon.</returns>
    private static int LostColon(string text, int start, int end)
    {
        if (end <= start)
        {
            return -1;
        }

        var gap = text.AsSpan(start, end - start);
        var trimmed = gap.Trim(" \t\r\n");
        return trimmed.Length == 1 && trimmed[0] == ':' ? start + gap.IndexOf(':') : -1;
    }

    /// <summary>
    ///     Finds the colon of a second key on the line of an anchor whose name ends with a colon.
    /// </summary>
    /// <remarks>
    ///     The reader takes the colon in <c>&amp;a: key: value</c> into the anchor name; PyYAML ends the name before the
    ///     colon, which is then the colon of a key that has the anchor, and a second key on the same line is a
    ///     mapping value where none is allowed.
    /// </remarks>
    /// <param name="tokens">The tokens of the document.</param>
    /// <param name="index">The index of the anchor token.</param>
    /// <returns>The colon token, or <see langword="null"/> when the anchor does not end with a colon or has no such key.</returns>
    private static SourceToken? ColonAfterAnchor(IReadOnlyList<SourceToken> tokens, int index)
    {
        var anchor = tokens[index];
        var name = anchor.Value;
        if (name.Length < 2 || name[^1] != ':' || !name[..^1].All(IsNameCharacter))
        {
            return null;
        }

        for (var next = index + 1; next < tokens.Count && tokens[next].Start.Line == anchor.Start.Line; next++)
        {
            if (tokens[next].Kind == TokenKind.Value)
            {
                return tokens[next];
            }
        }

        return null;
    }

    /// <summary>
    ///     Checks a scalar of a flow collection for a leading colon or an inner question mark, and records it as a node.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="token">The scalar token, which is not empty.</param>
    /// <param name="entry">The entry of the collection that the scalar is in.</param>
    /// <returns>The problem, or <see langword="null"/> when PyYAML reads the scalar as a node.</returns>
    private static Problem? FlowScalarProblem(string text, SourceToken token, FlowEntry entry)
    {
        var start = token.Start.Index;
        if (token.ScalarStyle == TokenScalarStyle.Plain)
        {
            // A question mark that starts a token in a flow collection is a key indicator in PyYAML
            if (text[start] == '?' && entry.ExplicitKey() is { } keyMessage)
            {
                return new Problem(start, keyMessage);
            }

            // A colon that starts a token in a flow collection is a value indicator in PyYAML
            if (text[start] == ':' && entry.Colon(token.Start.Line) is { } colonMessage)
            {
                return new Problem(start, colonMessage);
            }

            // A question mark ends a plain scalar in a flow collection and then starts a key, which is an error
            // in the middle of an entry
            var question = text.IndexOf('?', start, token.End.Index - start);
            if (question > start)
            {
                return new Problem(question, $"expected ',' or '{entry.Closer}', but got '?'");
            }
        }

        return entry.Node(Id(TokenKind.Scalar)) is { } message ? new Problem(start, message) : null;
    }

    /// <summary>
    ///     Determines whether a key token is the empty simple key that the reader puts before a colon that has no key.
    /// </summary>
    /// <param name="tokens">The tokens of the document.</param>
    /// <param name="index">The index of the key token.</param>
    /// <returns>
    ///     <see langword="true"/> for a key that is not a question mark and that is directly followed by a colon, with
    ///     at most an empty plain scalar between them.
    /// </returns>
    private static bool IsEmptyKey(IReadOnlyList<SourceToken> tokens, int index)
    {
        if (tokens[index].IsExplicitKey || index + 1 >= tokens.Count)
        {
            return false;
        }

        var next = tokens[index + 1];
        if (next.Kind == TokenKind.Value)
        {
            return true;
        }

        return next is { Kind: TokenKind.Scalar, ScalarStyle: TokenScalarStyle.Plain }
               && next.End.Index == next.Start.Index
               && index + 2 < tokens.Count
               && tokens[index + 2].Kind == TokenKind.Value;
    }

    /// <summary>
    ///     Gets the name that PyYAML uses for a kind of token in its messages.
    /// </summary>
    /// <param name="kind">The kind of the token.</param>
    /// <returns>The name, such as <c>&lt;scalar&gt;</c> or <c>[</c>.</returns>
    private static string Id(TokenKind kind) => kind switch
    {
        TokenKind.StreamStart => "<stream start>",
        TokenKind.StreamEnd => "<stream end>",
        TokenKind.Directive => "<directive>",
        TokenKind.DocumentStart => "<document start>",
        TokenKind.DocumentEnd => "<document end>",
        TokenKind.BlockSequenceStart => "<block sequence start>",
        TokenKind.BlockMappingStart => "<block mapping start>",
        TokenKind.BlockEnd => "<block end>",
        TokenKind.FlowSequenceStart => "[",
        TokenKind.FlowSequenceEnd => "]",
        TokenKind.FlowMappingStart => "{",
        TokenKind.FlowMappingEnd => "}",
        TokenKind.BlockEntry => "-",
        TokenKind.FlowEntry => ",",
        TokenKind.Key => "?",
        TokenKind.Value => ":",
        TokenKind.Alias => "<alias>",
        TokenKind.Anchor => "<anchor>",
        TokenKind.Tag => "<tag>",
        _ => "<scalar>"
    };

    /// <summary>
    ///     Determines whether a character is allowed in an anchor or alias name by PyYAML.
    /// </summary>
    /// <param name="c">The character.</param>
    /// <returns><see langword="true"/> for an ASCII letter or digit, a hyphen, or an underscore.</returns>
    private static bool IsNameCharacter(char c) => char.IsAsciiLetterOrDigit(c) || c is '-' or '_';

    /// <summary>
    ///     Determines whether the character at an offset is an ASCII digit.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The offset.</param>
    /// <returns><see langword="true"/> when the offset is inside the text and holds a digit.</returns>
    private static bool IsDigitAt(string text, int index) => index < text.Length && char.IsAsciiDigit(text[index]);

    /// <summary>
    ///     Writes the character at an offset the way Python's <c>repr</c> does, as PyYAML quotes it in a message.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The offset; the end of the text is the character <c>\x00</c>.</param>
    /// <returns>The quoted character, with the escapes that Python uses for a line break, a tab, and a backslash.</returns>
    private static string Repr(string text, int index)
    {
        if (index >= text.Length)
        {
            return "'\\x00'";
        }

        var c = char.IsHighSurrogate(text[index]) && index + 1 < text.Length
            ? text.Substring(index, 2)
            : text[index].ToString(CultureInfo.InvariantCulture);
        return c switch
        {
            "\n" => "'\\n'",
            "\r" => "'\\r'",
            "\t" => "'\\t'",
            "\\" => "'\\\\'",
            "'" => "\"'\"",
            _ => $"'{c}'"
        };
    }

    /// <summary>
    ///     A failure at an offset of the text, before it has a position.
    /// </summary>
    /// <param name="Index">The 0-based offset of the failure.</param>
    /// <param name="Message">The reason, in the words of PyYAML.</param>
    private readonly record struct Problem(int Index, string Message);

    /// <summary>
    ///     The state of the entry that is being read in a flow collection.
    /// </summary>
    private sealed class FlowEntry
    {
        /// <summary>
        ///     Whether the entry has a key that a colon may follow.
        /// </summary>
        private bool _hasKey;

        /// <summary>
        ///     Whether the key is an explicit one (a question mark), which may be on another line than its colon.
        /// </summary>
        private bool _explicitKey;

        /// <summary>
        ///     The line where the simple key started.
        /// </summary>
        private int _keyLine;

        /// <summary>
        ///     The line of the tag whose comma ended the entry before the key of this entry, or -1.
        /// </summary>
        private int _keyLineOverride = -1;

        /// <summary>
        ///     Whether the entry has no content yet.
        /// </summary>
        private bool _empty = true;

        /// <summary>
        ///     Whether the last thing in the entry is a colon.
        /// </summary>
        private bool _afterColon;

        /// <summary>
        ///     Whether the entry holds a node (a scalar, an alias, or a collection) that is not followed by a colon yet.
        /// </summary>
        private bool _complete;

        /// <summary>
        ///     Whether the entry holds a tag that has no node yet.
        /// </summary>
        private bool _tag;

        /// <summary>
        ///     Initializes a new instance of the <see cref="FlowEntry"/> class.
        /// </summary>
        /// <param name="isSequence">Whether the collection is a flow sequence rather than a flow mapping.</param>
        public FlowEntry(bool isSequence)
        {
            Closer = isSequence ? ']' : '}';
        }

        /// <summary>
        ///     Gets the character that closes the collection.
        /// </summary>
        public char Closer { get; }

        /// <summary>
        ///     Starts the next entry, after a comma.
        /// </summary>
        public void Reset()
        {
            _hasKey = false;
            _explicitKey = false;
            _keyLineOverride = -1;
            _empty = true;
            _afterColon = false;
            _complete = false;
            _tag = false;
        }

        /// <summary>
        ///     Records a comma that PyYAML reads as the last character of a tag: the entry goes on.
        /// </summary>
        /// <param name="tagLine">The line of the tag, which is where a simple key of the entry would start.</param>
        public void SwallowComma(int tagLine)
        {
            if (!_hasKey)
            {
                _keyLineOverride = tagLine;
            }
        }

        /// <summary>
        ///     Records a node (a scalar, an alias, or the start of a collection) in the entry.
        /// </summary>
        /// <param name="id">The name that PyYAML gives the token.</param>
        /// <returns>The reason of the PyYAML error when the entry already has a node, otherwise <see langword="null"/>.</returns>
        public string? Node(string id)
        {
            if (_complete)
            {
                return $"expected ',' or '{Closer}', but got '{id}'";
            }

            _complete = true;
            _empty = false;
            _afterColon = false;
            _tag = false;
            return null;
        }

        /// <summary>
        ///     Records the properties of a node (a tag or an anchor) in the entry.
        /// </summary>
        /// <param name="id">The name that PyYAML gives the token.</param>
        /// <param name="isTag">Whether the property is a tag, of which a node has only one.</param>
        /// <returns>The reason of the PyYAML error when the property is out of place, otherwise <see langword="null"/>.</returns>
        public string? Property(string id, bool isTag)
        {
            if (_complete || (isTag && _tag))
            {
                return $"expected ',' or '{Closer}', but got '{id}'";
            }

            _tag |= isTag;
            _empty = false;
            return null;
        }

        /// <summary>
        ///     Records the key of the entry.
        /// </summary>
        /// <param name="key">The key token: a question mark or the empty token at the start of a simple key.</param>
        public void SetKey(SourceToken key)
        {
            _hasKey = true;
            _explicitKey = key.IsExplicitKey;
            _keyLine = _keyLineOverride >= 0 ? _keyLineOverride : key.Start.Line;
            _keyLineOverride = -1;
            _complete = false;
            if (_explicitKey)
            {
                _empty = false;
            }
        }

        /// <summary>
        ///     Records a question mark that PyYAML reads as the start of an explicit key, and says whether it rejects it.
        /// </summary>
        /// <returns>The reason of the PyYAML error, or <see langword="null"/> when the key is accepted.</returns>
        public string? ExplicitKey()
        {
            if (_afterColon)
            {
                return "expected the node content, but found '?'";
            }

            if (_complete)
            {
                return $"expected ',' or '{Closer}', but got '?'";
            }

            _hasKey = true;
            _explicitKey = true;
            _empty = false;
            return null;
        }

        /// <summary>
        ///     Records a key that the reader lost: a node directly followed by its colon.
        /// </summary>
        /// <param name="line">The line where the node ends.</param>
        public void AdoptKey(int line)
        {
            if (!_hasKey)
            {
                _hasKey = true;
                _explicitKey = false;
                _keyLine = line;
            }
        }

        /// <summary>
        ///     Records a colon in the entry and says whether PyYAML rejects it.
        /// </summary>
        /// <param name="line">The line of the colon.</param>
        /// <returns>The reason of the PyYAML error, or <see langword="null"/> when the colon is accepted.</returns>
        public string? Colon(int line)
        {
            // Without a key that is on the same line, PyYAML has no key for the colon
            if (!_hasKey || (!_explicitKey && _keyLine != line))
            {
                return _empty || _afterColon ? NodeContentMessage : $"expected ',' or '{Closer}', but got ':'";
            }

            // A colon that follows a colon wants a node first
            if (_afterColon)
            {
                return NodeContentMessage;
            }

            _afterColon = true;
            _empty = false;
            _complete = false;
            _tag = false;
            return null;
        }
    }
}
