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
using SharpYaml.Tokens;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     The token view of a document: the tokens and comments that the YAML scanner reads from its text, with
///     exact positions, as the token-based rules check them.
/// </summary>
/// <remarks>
///     <para>
///         The stream is read once with the YAML scanner. The scanner does not report comments; the reader finds
///         them in the text between two tokens, where a number sign that follows white space or starts a line
///         begins a comment that ends before the line break, and in the header of a block scalar. The scanner marks
///         are not used as they are: some tokens have no extent (brackets, braces, the document end marker,
///         directives), and the marks at the end of text without a final line break are one line too far. The reader
///         therefore takes only the offset of each mark and computes the line and column with
///         <see cref="SourceDocument.GetPosition"/>, and it normalizes the extent of those tokens, so that every
///         <see cref="SourceToken"/> says exactly which characters it covers. Comments are not tokens: they are
///         listed separately, in text order, each with the index of the tokens before and after it. A comment in
///         the header of a block scalar (<c>key: | # comment</c>) is not a comment of the document and is left
///         out.
///     </para>
///     <para>
///         The reader never throws for text that is not well-formed YAML. It stops at the first exception of the
///         scanner and keeps what was read, with the reason in <see cref="Failure"/>. It also
///         stops, in the same way, at the first place where the scanner of PyYAML (and so Python yamllint) would
///         stop although the scanner of this library reads on, such as a tab between tokens; see
///         <see cref="PyYamlStrictness"/>.
///         Because the scanner can still hold back tokens that depend on later text, the rules check only the
///         tokens that were followed by at least two more tokens: <see cref="CheckedCount"/> is the number of
///         tokens that may be checked, and comments after those tokens are left out. A stream without failure is
///         checked completely.
///     </para>
///     <para>
///         Instances are immutable and safe for concurrent use; the lists are read-only wrappers that cannot be
///         changed by casting. Reading is synchronous, CPU bound, and cannot be canceled.
///     </para>
/// </remarks>
internal sealed class TokenStream
{
    /// <summary>
    ///     The number of tokens that the scanner may still hold back after a failure.
    /// </summary>
    private const int Lag = 2;

    /// <summary>
    ///     The length of the document end marker <c>...</c>.
    /// </summary>
    private const int DocumentEndLength = 3;

    /// <summary>
    ///     The reason of the scanner for a colon where no mapping value may start.
    /// </summary>
    private const string MappingValueReason = "Mapping values are not allowed in this context.";

    /// <summary>
    ///     The reason that the reader of YAML before SharpYaml gave for a comma directly after a tag in a flow collection.
    /// </summary>
    private const string TagCommaReason = "unexpected comma at end of tag";

    /// <summary>
    ///     Initializes a new instance of the <see cref="TokenStream"/> class.
    /// </summary>
    /// <param name="tokens">The tokens in stream order.</param>
    /// <param name="comments">The comments in text order.</param>
    /// <param name="failure">The failure of the scanner, or <see langword="null"/>.</param>
    /// <param name="rejectedEnd">The offset where the text ends that the scanner rejected at its failure.</param>
    private TokenStream(
        IReadOnlyList<SourceToken> tokens,
        IReadOnlyList<SourceComment> comments,
        TokenFailure? failure,
        int rejectedEnd)
    {
        Tokens = tokens;
        Comments = comments;
        Failure = failure;
        RejectedEnd = rejectedEnd;
        CheckedCount = CountChecked(tokens.Count, failure is not null);
    }

    /// <summary>
    ///     Gets the tokens in stream order, from the start of the stream on. The start offsets never decrease.
    /// </summary>
    public IReadOnlyList<SourceToken> Tokens { get; }

    /// <summary>
    ///     Gets the comments of the document in text order.
    /// </summary>
    public IReadOnlyList<SourceComment> Comments { get; }

    /// <summary>
    ///     Gets the failure that stopped the scanner (or that would have stopped the scanner of PyYAML), or
    ///     <see langword="null"/> when the whole text was read.
    /// </summary>
    public TokenFailure? Failure { get; }

    /// <summary>
    ///     Gets the offset where the text ends that the scanner rejected at its failure; a failure of PyYAML in that text
    ///     replaces the reason of the scanner. Meaningful only with a <see cref="Failure"/>.
    /// </summary>
    public int RejectedEnd { get; }

    /// <summary>
    ///     Gets the number of leading tokens that rules may check: all tokens when the scanner did not fail,
    ///     otherwise all but the last two.
    /// </summary>
    public int CheckedCount { get; }

    /// <summary>
    ///     Reads the token view of a document.
    /// </summary>
    /// <param name="document">The document to read. Must not be <see langword="null"/>.</param>
    /// <returns>The tokens and comments; reading never fails for text that is not well-formed YAML.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public static TokenStream Read(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var text = document.Text;
        var scan = Scan(text);

        // Map the tokens
        var tokens = new List<SourceToken>();
        foreach (var token in scan.Tokens)
        {
            if (Map(document, token, scan.Relaxed) is { } mapped)
            {
                tokens.Add(mapped);
            }
        }

        var comments = scan.Comments;
        var failure = scan.FailureMessage is null
            ? null
            : new TokenFailure(document.GetPosition(Math.Clamp(scan.FailureIndex, 0, text.Length)), scan.FailureMessage);

        EnforceOrder(document, tokens);

        // The scanner of this library reads some text that the scanner of PyYAML, and so yamllint, stops at; the
        // tokens end there too, so that the rules check the same tokens as yamllint does. When the scanner failed
        // itself, PyYAML may have stopped earlier, or in the text that the scanner rejected (a tab, a malformed
        // directive): its failure, which has the reason that yamllint reports, is the one that counts
        var extents = comments
            .Select(c => (Math.Clamp(c.Start, 0, text.Length), Math.Clamp(c.End, 0, text.Length)))
            .ToList();
        var pyYaml = PyYamlStrictness.FindScannerFailure(
            document,
            WithRejectedDirective(document, tokens, scan, failure, out var rejectedEnd),
            extents);
        if (pyYaml is not null && (failure is null || pyYaml.Position.Index <= rejectedEnd))
        {
            failure = pyYaml;
            tokens.RemoveAll(token => token.Start.Index >= pyYaml.Position.Index);
        }

        var checkedCount = CountChecked(tokens.Count, failure is not null);
        var readComments = ReadComments(document, tokens, comments, checkedCount);
        return new TokenStream(tokens.AsReadOnly(), readComments.AsReadOnly(), failure, Math.Max(rejectedEnd, 0));
    }

    /// <summary>
    ///     Adds the directive that the scanner rejected to the tokens that PyYAML is asked about, so that it can name
    ///     what is wrong with it.
    /// </summary>
    /// <param name="document">The document that was scanned.</param>
    /// <param name="tokens">The tokens that the scanner read.</param>
    /// <param name="scan">What the scanner read.</param>
    /// <param name="failure">The failure of the scanner, or <see langword="null"/>.</param>
    /// <param name="rejectedEnd">Receives the offset up to which a failure of PyYAML counts as part of what the scanner rejected.</param>
    private static IReadOnlyList<SourceToken> WithRejectedDirective(
        SourceDocument document,
        List<SourceToken> tokens,
        ScanResult scan,
        TokenFailure? failure,
        out int rejectedEnd)
    {
        var text = document.Text;
        var start = scan.FailureIndex;
        rejectedEnd = scan.FailureEnd;
        if (failure is null || start < 0 || start >= text.Length || text[start] != '%'
            || (start > 0 && text[start - 1] is not ('\n' or '\r'))
            || tokens.Any(token => token.Kind != TokenKind.StreamStart && token.Start.Index >= start))
        {
            return tokens;
        }

        var end = DirectiveEnd(text, start);
        rejectedEnd = Math.Max(rejectedEnd, end);
        return [.. tokens, new SourceToken(TokenKind.Directive, document.GetPosition(start), document.GetPosition(end), TokenScalarStyle.None, string.Empty)];
    }

    /// <summary>
    ///     Makes the start offsets of the tokens non-decreasing.
    /// </summary>
    /// <remarks>
    ///     The scanner can give the empty simple key of a mapping entry that has no key (<c>: value</c>) the position
    ///     where an earlier simple key was possible, which is before the token that precedes it. Such a key is put at
    ///     the start of the token that follows it, where the key is in the text.
    /// </remarks>
    /// <param name="document">The document that was scanned.</param>
    /// <param name="tokens">The mapped tokens, replaced in place where a token starts before the one before it.</param>
    private static void EnforceOrder(SourceDocument document, List<SourceToken> tokens)
    {
        for (var i = 1; i < tokens.Count; i++)
        {
            var floor = tokens[i - 1].Start.Index;
            var token = tokens[i];
            if (token.Start.Index >= floor)
            {
                continue;
            }

            // The next token that starts at or after the floor gives the position; the end of the text is the last resort
            var index = floor;
            for (var j = i + 1; j < tokens.Count; j++)
            {
                if (tokens[j].Start.Index >= floor)
                {
                    index = tokens[j].Start.Index;
                    break;
                }
            }

            var end = Math.Max(index, token.End.Index);
            tokens[i] = new SourceToken(token.Kind, document.GetPosition(index), document.GetPosition(end), token.ScalarStyle, token.Value);
        }
    }

    /// <summary>
    ///     Counts the leading tokens that rules may check.
    /// </summary>
    /// <param name="count">The number of tokens that were read.</param>
    /// <param name="failed">Whether the scanner failed before the end of the text.</param>
    /// <returns>All tokens when the scanner did not fail; otherwise all but the last two, and never less than 0.</returns>
    private static int CountChecked(int count, bool failed) => failed ? Math.Max(0, count - Lag) : count;

    /// <summary>
    ///     What the scanner read from a text: the tokens, the comments, and where and why it stopped.
    /// </summary>
    /// <param name="Tokens">The tokens in the order that the scanner gave them, without comments.</param>
    /// <param name="Comments">The offsets of the start and the end of each comment, in text order.</param>
    /// <param name="FailureIndex">The offset where the scanner stopped; meaningful only with a failure message.</param>
    /// <param name="FailureEnd">The offset where the text that the scanner rejected ends; at least <paramref name="FailureIndex"/>.</param>
    /// <param name="FailureMessage">The reason, or <see langword="null"/> when the scanner reached the end of the text.</param>
    /// <param name="Relaxed">The text that the scanner read, and the means to map the marks of its tokens to the text.</param>
    internal sealed record ScanResult(
        IReadOnlyList<Token> Tokens,
        IReadOnlyList<(int Start, int End)> Comments,
        int FailureIndex,
        int FailureEnd,
        string? FailureMessage,
        RelaxedText Relaxed);

    /// <summary>
    ///     Runs the scanner over a text and keeps the tokens and the comments that it read before it stopped.
    /// </summary>
    /// <remarks>
    ///     The scanner of SharpYaml reports no comments. A comment is found where the text of the scanner has no
    ///     token: after the end of the last token that was read and before the start of the next one (where a number
    ///     sign always starts a comment, because the scanner has checked that it follows white space or starts a
    ///     line), and in the header of a block scalar, which the token of the scalar covers. A failure keeps the
    ///     comments up to the offset where the scanner stopped. When the scanner rejects the indentation of a flow
    ///     collection or of a quoted scalar, which other readers accept, the text is scanned again as the copy of
    ///     <see cref="RelaxedText"/>; the offsets of the comments and of the failure are those of the text, and the
    ///     marks of the tokens map back with <see cref="ScanResult.Relaxed"/>.
    /// </remarks>
    /// <param name="text">The text to scan.</param>
    /// <returns>The tokens, the comments, and the failure of the scanner, if any.</returns>
    internal static ScanResult Scan(string text)
    {
        // The line breaks of YAML 1.1 are the ones that the readers before SharpYaml had; every offset stays the same
        var source = LineBreaks.Normalize(text);
        var result = ScanText(source, RelaxedText.None(source), out var indentation);
        if (!indentation)
        {
            return result;
        }

        var relaxed = RelaxedText.Create(source);
        if (!relaxed.IsRelaxed)
        {
            return result;
        }

        // A failure of the copy before the first failure would be one that the spaces caused
        var second = ScanText(relaxed.Text, relaxed, out _);
        return second.FailureMessage is not null && second.FailureIndex < result.FailureIndex ? result : second;
    }

    /// <summary>
    ///     Scans one text, which is the text or its relaxed copy.
    /// </summary>
    /// <param name="text">The text to scan.</param>
    /// <param name="relaxed">The copy that <paramref name="text"/> is, to map the offsets back to the text.</param>
    /// <param name="indentation">Receives whether the scanner failed for an indentation reason that a copy cures.</param>
    /// <returns>The tokens, the comments, and the failure of the scanner, if any.</returns>
    private static ScanResult ScanText(string text, RelaxedText relaxed, out bool indentation)
    {
        var tokens = new List<Token>();
        var comments = new List<(int Start, int End)>();
        var failureIndex = 0;
        var failureEnd = 0;
        string? failureMessage = null;
        indentation = false;

        // The end of the text that the tokens read so far cover; the text after it, up to the next token, has no token
        var covered = 0;
        var stopped = false;
        try
        {
            using var reader = new StringReader(text);
            var scanner = new Scanner<LookAheadBuffer>(new LookAheadBuffer(reader, Scanner<LookAheadBuffer>.MaxBufferLength));
            while (scanner.MoveNext())
            {
                var token = scanner.Current;
                var start = Math.Clamp(token.Start.Index, 0, text.Length);
                if (start > covered)
                {
                    AddComments(text, covered, start, comments);
                }

                // A verbatim tag that is not a URI is not well-formed YAML, and the tokens end before it
                if (token is Tag { Handle.Length: 0 } tag && !ParsedEvents.IsValidTag(tag.Suffix))
                {
                    throw new InvalidOperationException(ParsedEvents.InvalidTagMessage);
                }

                // The reader of YAML that this library used before SharpYaml did not accept a comma and white space directly
                // after a tag in a flow collection, a closing brace directly after it, and, as PyYAML does not either, a
                // closing bracket; the tokens end before the tag, and the failure is after the comma or at the end
                if (tokens.Count > 0 && tokens[^1] is Tag { Handle.Length: > 0 } before && before.End.Index == token.Start.Index
                    && TagPunctuationFailure(text, before, token) is { } punctuation)
                {
                    tokens.RemoveAt(tokens.Count - 1);
                    failureIndex = punctuation.Index;
                    failureEnd = failureIndex;
                    failureMessage = punctuation.Message;
                    stopped = true;
                    break;
                }

                tokens.Add(token);
                if (token is Scalar { Style: ScalarStyle.Literal or ScalarStyle.Folded })
                {
                    AddHeaderComment(text, start, comments);
                }

                covered = Math.Max(covered, Math.Clamp(token.End.Index, start, text.Length));
            }

            if (!stopped)
            {
                AddComments(text, covered, text.Length, comments);
            }
        }
        catch (YamlException exception)
        {
            indentation = RelaxedText.IsCurableError(exception);
            failureIndex = exception.Start.Index;
            failureEnd = exception.End.Index;
            var reason = string.IsNullOrEmpty(exception.Reason) ? exception.Message : exception.Reason;
            failureMessage = TokenFailure.DescribeReason(reason, text, failureIndex);

            // A plain scalar that spans lines cannot be a key: the scanner of PyYAML holds the scalar back until the
            // colon after it has made it one, and meets the failure first, so the scalar is not part of the tokens
            if (exception.Reason == MappingValueReason
                && tokens.Count > 0
                && tokens[^1] is Scalar { Style: ScalarStyle.Plain } pending
                && pending.Start.Line != pending.End.Line)
            {
                tokens.RemoveAt(tokens.Count - 1);
            }

            AddComments(text, covered, Math.Clamp(failureIndex, covered, text.Length), comments);
        }
        catch (Exception exception) when (TokenFailure.IsParserFailure(exception))
        {
            // This failure carries no position: the end of the last token that was read is where the text stopped
            // making sense
            failureIndex = tokens.Count == 0 ? 0 : tokens[^1].End.Index;
            failureEnd = failureIndex;
            failureMessage = exception.Message;
        }

        return new ScanResult(
            tokens,
            [.. comments.Select(comment => (relaxed.ToOriginal(comment.Start), relaxed.ToOriginal(comment.End)))],
            relaxed.ToOriginal(failureIndex),
            relaxed.ToOriginal(Math.Max(failureEnd, failureIndex)),
            failureMessage,
            relaxed);
    }

    /// <summary>
    ///     Finds the failure that a punctuation token gives when it follows a shorthand tag directly.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="token">The token that follows it directly.</param>
    /// <returns>The offset and the reason of the failure, or <see langword="null"/> when the token is allowed there.</returns>
    private static (int Index, string Message)? TagPunctuationFailure(string text, Tag tag, Token token)
    {
        var at = Math.Clamp(token.Start.Index, 0, text.Length);
        switch (token)
        {
            case FlowEntry when at + 1 < text.Length && text[at + 1] is ' ' or '\t' or '#':
                return (at + 1, TagCommaReason);
            case FlowSequenceEnd:
                return (text.Length, "while parsing a flow sequence, did not find expected ',' or ']'");
            case FlowMappingEnd:
                return (Math.Clamp(tag.Start.Index, 0, text.Length), "while scanning a tag, did not find expected whitespace, comma or line break");
            default:
                return null;
        }
    }

    /// <summary>
    ///     Adds the comments of the text between two offsets that no token covers.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="from">The offset where the text without a token starts.</param>
    /// <param name="to">The offset where it ends.</param>
    /// <param name="comments">Receives the comments.</param>
    private static void AddComments(string text, int from, int to, List<(int Start, int End)> comments)
    {
        var index = from;
        while (index < to)
        {
            if (text[index] != '#')
            {
                index++;
                continue;
            }

            var end = index;
            while (end < to && text[end] is not ('\r' or '\n'))
            {
                end++;
            }

            comments.Add((index, end));
            index = end;
        }
    }

    /// <summary>
    ///     Adds the comment in the header of a block scalar, if there is one.
    /// </summary>
    /// <remarks>
    ///     The header is the line of the indicator (<c>|</c> or <c>&gt;</c>), with the chomping and indentation
    ///     indicators; a comment follows white space, as in <c>key: | # comment</c>.
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="start">The offset of the indicator.</param>
    /// <param name="comments">Receives the comment.</param>
    private static void AddHeaderComment(string text, int start, List<(int Start, int End)> comments)
    {
        var end = start;
        while (end < text.Length && text[end] is not ('\r' or '\n'))
        {
            end++;
        }

        for (var index = start + 1; index < end; index++)
        {
            if (text[index] == '#' && text[index - 1] is ' ' or '\t')
            {
                comments.Add((index, end));
                return;
            }
        }
    }

    /// <summary>
    ///     Maps a scanner token to a token of the stream with a normalized extent.
    /// </summary>
    /// <param name="document">The document that was scanned.</param>
    /// <param name="token">The scanner token, not a comment.</param>
    /// <param name="relaxed">The copy of the text that was scanned, to map the offsets of the token to the text.</param>
    /// <returns>The mapped token, or <see langword="null"/> for a scanner token that has no kind of its own.</returns>
    private static SourceToken? Map(SourceDocument document, Token token, RelaxedText relaxed)
    {
        var length = document.Text.Length;
        var start = Math.Clamp(relaxed.ToOriginal(token.Start.Index), 0, length);
        var end = Math.Clamp(relaxed.ToOriginal(token.End.Index), start, length);
        var style = TokenScalarStyle.None;
        var value = string.Empty;
        TokenKind kind;
        switch (token)
        {
            case StreamStart:
                kind = TokenKind.StreamStart;
                break;
            case StreamEnd:
                kind = TokenKind.StreamEnd;
                break;
            case VersionDirective or TagDirective:
                kind = TokenKind.Directive;
                end = DirectiveEnd(document.Text, start);
                break;
            case DocumentStart:
                kind = TokenKind.DocumentStart;
                break;
            case DocumentEnd:
                kind = TokenKind.DocumentEnd;
                end = Math.Min(start + DocumentEndLength, length);
                break;
            case BlockSequenceStart:
                kind = TokenKind.BlockSequenceStart;
                break;
            case BlockMappingStart:
                kind = TokenKind.BlockMappingStart;
                break;
            case BlockEnd:
                kind = TokenKind.BlockEnd;
                break;
            case FlowSequenceStart:
                kind = TokenKind.FlowSequenceStart;
                end = Math.Min(start + 1, length);
                break;
            case FlowSequenceEnd:
                kind = TokenKind.FlowSequenceEnd;
                end = Math.Min(start + 1, length);
                break;
            case FlowMappingStart:
                kind = TokenKind.FlowMappingStart;
                end = Math.Min(start + 1, length);
                break;
            case FlowMappingEnd:
                kind = TokenKind.FlowMappingEnd;
                end = Math.Min(start + 1, length);
                break;
            case BlockEntry:
                kind = TokenKind.BlockEntry;
                break;
            case FlowEntry:
                kind = TokenKind.FlowEntry;
                break;
            case Key:
                kind = TokenKind.Key;
                break;
            case Value:
                kind = TokenKind.Value;
                break;
            case AnchorAlias alias:
                kind = TokenKind.Alias;
                value = alias.Value;
                break;
            case Anchor anchor:
                kind = TokenKind.Anchor;
                value = anchor.Value;
                break;
            case Tag tag:
                kind = TokenKind.Tag;
                value = tag.Handle + tag.Suffix;

                // A character of the tag that was replaced for the reader is the character of the text again
                if (end - start == value.Length && string.CompareOrdinal(document.Text, start, value, 0, value.Length) != 0)
                {
                    value = document.Text.Substring(start, value.Length);
                }

                break;
            case Scalar scalar:
                kind = TokenKind.Scalar;
                style = MapStyle(scalar.Style);
                value = scalar.Value;
                break;
            default:
                return null;
        }

        return new SourceToken(kind, document.GetPosition(start), document.GetPosition(end), style, value);
    }

    /// <summary>
    ///     Maps the style of a scanner scalar.
    /// </summary>
    /// <param name="style">The scanner style.</param>
    /// <returns>The style of the stream; a scalar without a specific style is plain.</returns>
    private static TokenScalarStyle MapStyle(ScalarStyle style) => style switch
    {
        ScalarStyle.SingleQuoted => TokenScalarStyle.SingleQuoted,
        ScalarStyle.DoubleQuoted => TokenScalarStyle.DoubleQuoted,
        ScalarStyle.Literal => TokenScalarStyle.Literal,
        ScalarStyle.Folded => TokenScalarStyle.Folded,
        _ => TokenScalarStyle.Plain
    };

    /// <summary>
    ///     Finds the end of the text of a directive: the end of its line, before a trailing comment and the
    ///     white space that precedes it.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="start">The offset of the percent sign that starts the directive.</param>
    /// <returns>The offset just after the last character of the directive.</returns>
    private static int DirectiveEnd(string text, int start)
    {
        var end = start;
        while (end < text.Length && text[end] is not ('\n' or '\r'))
        {
            end++;
        }

        // A number sign that follows white space starts a comment, which is not part of the directive
        for (var i = start + 1; i < end; i++)
        {
            if (text[i] == '#' && text[i - 1] is ' ' or '\t')
            {
                end = i;
                break;
            }
        }

        while (end > start && text[end - 1] is ' ' or '\t')
        {
            end--;
        }

        return end;
    }

    /// <summary>
    ///     Builds the comments of the stream.
    /// </summary>
    /// <param name="document">The document that was scanned.</param>
    /// <param name="tokens">The tokens of the stream.</param>
    /// <param name="scanned">The offsets of the start and the end of the comments that the scanner text holds.</param>
    /// <param name="checkedCount">The number of tokens that may be checked.</param>
    /// <returns>The comments in text order, without those in a block scalar header and those after the checked tokens.</returns>
    private static List<SourceComment> ReadComments(
        SourceDocument document,
        List<SourceToken> tokens,
        IReadOnlyList<(int Start, int End)> scanned,
        int checkedCount)
    {
        var result = new List<SourceComment>();
        if (tokens.Count == 0)
        {
            return result;
        }

        var length = document.Text.Length;
        var previousBefore = -1;
        foreach (var comment in scanned.OrderBy(c => c.Start))
        {
            var start = Math.Clamp(comment.Start, 0, length);
            var before = LastTokenStartingAtOrBefore(tokens, start);

            // The comment in the header of a block scalar is inside the extent of the scalar and is not a comment of
            // the document
            if (before < 0 || (tokens[before].Kind == TokenKind.Scalar && start < tokens[before].End.Index))
            {
                continue;
            }

            if (before >= checkedCount)
            {
                continue;
            }

            var end = Math.Clamp(comment.End, start, length);
            var startPosition = document.GetPosition(start);
            var line = document.Lines[startPosition.Line - 1];
            var inline = line.Text[..(start - line.StartIndex)].Any(c => !char.IsWhiteSpace(c));
            var previous = before == previousBefore ? result.Count - 1 : -1;
            result.Add(new SourceComment(
                startPosition,
                document.GetPosition(end),
                document.Text[start..end],
                inline,
                before,
                before + 1,
                previous,
                tokens[before].IsBlockScalar));
            previousBefore = before;
        }

        return result;
    }

    /// <summary>
    ///     Finds the last token that starts at or before an offset.
    /// </summary>
    /// <param name="tokens">The tokens, whose start offsets never decrease.</param>
    /// <param name="index">The offset.</param>
    /// <returns>The index of the token, or -1 when no token starts at or before the offset.</returns>
    private static int LastTokenStartingAtOrBefore(List<SourceToken> tokens, int index)
    {
        // Binary search for the number of tokens that start at or before the offset
        var low = 0;
        var high = tokens.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (tokens[middle].Start.Index <= index)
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
}
