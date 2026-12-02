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
using YamlDotNet.Core.Tokens;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     The token view of a document: the tokens and comments that the YAML scanner reads from its text, with
///     exact positions, as the token-based rules check them.
/// </summary>
/// <remarks>
///     <para>
///         The stream is read once with the YAML scanner, which reports comments. The scanner marks are not used
///         as they are: some tokens have no extent (brackets, braces, the document end marker, directives), and
///         the marks at the end of text without a final line break are one line too far. The reader therefore
///         takes only the offset of each mark and computes the line and column with
///         <see cref="SourceDocument.GetPosition"/>, and it normalizes the extent of those tokens, so that every
///         <see cref="SourceToken"/> says exactly which characters it covers. Comments are not tokens: they are
///         listed separately, in text order, each with the index of the tokens before and after it. A comment in
///         the header of a block scalar (<c>key: | # comment</c>) is not a comment of the document and is left
///         out.
///     </para>
///     <para>
///         The reader never throws for text that is not well-formed YAML. It stops at the first exception or
///         error token of the scanner and keeps what was read, with the reason in <see cref="Failure"/>. It also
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
    ///     Initializes a new instance of the <see cref="TokenStream"/> class.
    /// </summary>
    /// <param name="tokens">The tokens in stream order.</param>
    /// <param name="comments">The comments in text order.</param>
    /// <param name="failure">The failure of the scanner, or <see langword="null"/>.</param>
    private TokenStream(
        IReadOnlyList<SourceToken> tokens,
        IReadOnlyList<SourceComment> comments,
        TokenFailure? failure)
    {
        Tokens = tokens;
        Comments = comments;
        Failure = failure;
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
        var scanned = Scan(text, out var failureIndex, out var failureMessage);

        // Map the tokens, and set the comments aside
        var tokens = new List<SourceToken>();
        var comments = new List<Comment>();
        foreach (var token in scanned)
        {
            if (token is Comment comment)
            {
                comments.Add(comment);
            }
            else if (Map(document, token) is { } mapped)
            {
                tokens.Add(mapped);
            }
        }

        var failure = failureMessage is null
            ? null
            : new TokenFailure(document.GetPosition(Math.Clamp(failureIndex, 0, text.Length)), failureMessage);

        EnforceOrder(document, tokens);

        // The scanner of this library reads some text that the scanner of PyYAML, and so yamllint, stops at; the
        // tokens end there too, so that the rules check the same tokens as yamllint does
        if (failure is null)
        {
            var extents = comments
                .Select(c => (Math.Clamp((int)c.Start.Index, 0, text.Length), Math.Clamp((int)c.End.Index, 0, text.Length)))
                .ToList();
            failure = PyYamlStrictness.FindScannerFailure(document, tokens, extents);
            if (failure is not null)
            {
                tokens.RemoveAll(token => token.Start.Index >= failure.Position.Index);
            }
        }

        var checkedCount = CountChecked(tokens.Count, failure is not null);
        var readComments = ReadComments(document, tokens, comments, checkedCount);
        return new TokenStream(tokens.AsReadOnly(), readComments.AsReadOnly(), failure);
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
    ///     Runs the scanner over a text and keeps the tokens that it read before it stopped.
    /// </summary>
    /// <param name="text">The text to scan.</param>
    /// <param name="failureIndex">Receives the offset where the scanner stopped.</param>
    /// <param name="failureMessage">Receives the reason, or <see langword="null"/> when the scanner reached the end of the text.</param>
    /// <returns>The tokens, including comments, in the order that the scanner gave them.</returns>
    private static List<Token> Scan(string text, out int failureIndex, out string? failureMessage)
    {
        var scanned = new List<Token>();
        failureIndex = 0;
        failureMessage = null;
        using var reader = new StringReader(text);
        var scanner = new Scanner(reader, skipComments: false);
        try
        {
            while (scanner.MoveNext())
            {
                var token = scanner.Current!;

                // An error token can repeat without the scanner advancing, so the first one ends the scan
                if (token is Error error)
                {
                    failureIndex = (int)error.Start.Index;
                    failureMessage = error.Value;
                    break;
                }

                scanned.Add(token);
            }
        }
        catch (YamlException exception)
        {
            failureIndex = (int)exception.Start.Index;
            failureMessage = exception.Message;
        }
        catch (Exception exception) when (TokenFailure.IsParserFailure(exception))
        {
            // This failure carries no position (an InvalidOperationException, or an argument exception for a tag
            // that is not a URI): the end of the last token that was read is where the text stopped making sense
            failureIndex = scanned.Count == 0 ? 0 : (int)scanned[^1].End.Index;
            failureMessage = exception.Message;
        }

        return scanned;
    }

    /// <summary>
    ///     Maps a scanner token to a token of the stream with a normalized extent.
    /// </summary>
    /// <param name="document">The document that was scanned.</param>
    /// <param name="token">The scanner token, not a comment.</param>
    /// <returns>The mapped token, or <see langword="null"/> for a scanner token that has no kind of its own.</returns>
    private static SourceToken? Map(SourceDocument document, Token token)
    {
        var length = document.Text.Length;
        var start = Math.Clamp((int)token.Start.Index, 0, length);
        var end = Math.Clamp((int)token.End.Index, start, length);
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
                value = alias.Value.Value;
                break;
            case Anchor anchor:
                kind = TokenKind.Anchor;
                value = anchor.Value.Value;
                break;
            case Tag tag:
                kind = TokenKind.Tag;
                value = tag.Handle + tag.Suffix;
                break;
            case YamlDotNet.Core.Tokens.Scalar scalar:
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
    /// <param name="scanned">The comment tokens in the order that the scanner gave them.</param>
    /// <param name="checkedCount">The number of tokens that may be checked.</param>
    /// <returns>The comments in text order, without those in a block scalar header and those after the checked tokens.</returns>
    private static List<SourceComment> ReadComments(
        SourceDocument document,
        List<SourceToken> tokens,
        List<Comment> scanned,
        int checkedCount)
    {
        var result = new List<SourceComment>();
        if (tokens.Count == 0)
        {
            return result;
        }

        var length = document.Text.Length;
        var previousBefore = -1;
        foreach (var comment in scanned.OrderBy(c => c.Start.Index))
        {
            var start = Math.Clamp((int)comment.Start.Index, 0, length);
            var before = LastTokenStartingAtOrBefore(tokens, start);

            // The scanner reports the comment in the header of a block scalar before the scalar, but it is
            // inside the extent of the scalar and is not a comment of the document
            if (before < 0 || (tokens[before].Kind == TokenKind.Scalar && start < tokens[before].End.Index))
            {
                continue;
            }

            if (before >= checkedCount)
            {
                continue;
            }

            var end = Math.Clamp((int)comment.End.Index, start, length);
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
