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
///     The check of the white space between two neighboring tokens, which the rules for colons, commas, hyphens,
///     braces, and brackets share.
/// </summary>
/// <remarks>
///     <para>
///         The rules for colons, commas, hyphens, braces, and brackets all ask the same question about two
///         neighboring tokens: when they are on the same line, are there too few or too many characters between
///         them? <see cref="Between"/> answers it once so that the rules report the same position for the same
///         violation. Too many characters are reported at the last character before the second token (the last
///         space), too few at the second token itself, and each as a 1-based column in code points. A limit of
///         <c>-1</c> switches the check of that direction off. When the maximum and the minimum are both
///         violated, which cannot happen for a coherent pair of limits, the maximum is reported.
///     </para>
///     <para>
///         <see cref="Previous"/> and <see cref="Next"/> give the neighbors of a token that a rule may look at.
///         The class is static, stateless, and safe for concurrent use.
///     </para>
/// </remarks>
internal static class TokenSpacing
{
    /// <summary>
    ///     The limit value that switches a check off.
    /// </summary>
    public const int Off = -1;

    /// <summary>
    ///     Checks the characters between two neighboring tokens.
    /// </summary>
    /// <param name="first">The token on the left. Must not be <see langword="null"/>.</param>
    /// <param name="second">The token on the right. Must not be <see langword="null"/>.</param>
    /// <param name="minimum">The fewest characters allowed between the tokens, or <see cref="Off"/>.</param>
    /// <param name="maximum">The most characters allowed between the tokens, or <see cref="Off"/>.</param>
    /// <param name="tooFew">The message when there are fewer characters than <paramref name="minimum"/>.</param>
    /// <param name="tooMany">The message when there are more characters than <paramref name="maximum"/>.</param>
    /// <returns>
    ///     The finding, on the line of the two tokens; or <see langword="null"/> when the tokens are on different
    ///     lines (the end of the first on another line than the start of the second), the first token is a block
    ///     scalar, or the gap is within the limits.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="first"/>, <paramref name="second"/>, <paramref name="tooFew"/>, or
    ///     <paramref name="tooMany"/> is <see langword="null"/>.
    /// </exception>
    public static RuleFinding? Between(
        SourceToken first,
        SourceToken second,
        int minimum,
        int maximum,
        string tooFew,
        string tooMany)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        ArgumentNullException.ThrowIfNull(tooFew);
        ArgumentNullException.ThrowIfNull(tooMany);

        // Only tokens that share a line can have spaces between them; a line break is not a space. A block scalar
        // swallows the indentation of the line that follows it, so nothing separates it from a token on that line
        if (first.End.Line != second.Start.Line || first.IsBlockScalar)
        {
            return null;
        }

        var spaces = second.Start.Index - first.End.Index;
        if (maximum != Off && spaces > maximum)
        {
            return new RuleFinding(second.Start.Line, second.Start.Column - 1, tooMany);
        }

        return minimum != Off && spaces < minimum
            ? new RuleFinding(second.Start.Line, second.Start.Column, tooFew)
            : null;
    }

    /// <summary>
    ///     Checks the characters between two neighboring tokens and builds the edit that puts the gap right.
    /// </summary>
    /// <param name="document">The document that the tokens were read from. Must not be <see langword="null"/>.</param>
    /// <param name="first">The token on the left. Must not be <see langword="null"/>.</param>
    /// <param name="second">The token on the right. Must not be <see langword="null"/>.</param>
    /// <param name="minimum">The fewest characters allowed between the tokens, or <see cref="Off"/>.</param>
    /// <param name="maximum">The most characters allowed between the tokens, or <see cref="Off"/>.</param>
    /// <param name="tooFew">The message when there are fewer characters than <paramref name="minimum"/>.</param>
    /// <param name="tooMany">The message when there are more characters than <paramref name="maximum"/>.</param>
    /// <returns>
    ///     <see langword="null"/> when <see cref="Between"/> finds nothing; otherwise the finding of
    ///     <see cref="Between"/> with the edit that replaces the gap by the allowed number of spaces (the
    ///     maximum for a gap that is too wide, the minimum for one that is too narrow). The finding has no edit
    ///     when the gap is not made of spaces and tabs only.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="document"/>, <paramref name="first"/>, <paramref name="second"/>,
    ///     <paramref name="tooFew"/>, or <paramref name="tooMany"/> is <see langword="null"/>.
    /// </exception>
    public static RuleFix? Evaluate(
        SourceDocument document,
        SourceToken first,
        SourceToken second,
        int minimum,
        int maximum,
        string tooFew,
        string tooMany)
    {
        ArgumentNullException.ThrowIfNull(document);

        var finding = Between(first, second, minimum, maximum, tooFew, tooMany);
        if (finding is null)
        {
            return null;
        }

        // Only a gap of blanks is replaced, so that a fix can never delete content
        var gapStart = first.End.Index;
        var gapEnd = second.Start.Index;
        if (gapEnd < gapStart || document.Text.AsSpan(gapStart, gapEnd - gapStart).ContainsAnyExcept(' ', '\t'))
        {
            return RuleFix.Unfixable(finding.Value);
        }

        var target = maximum != Off && gapEnd - gapStart > maximum ? maximum : minimum;
        return RuleFix.Of(finding.Value, TextEdit.Replace(gapStart, gapEnd, new string(' ', target)));
    }

    /// <summary>
    ///     Gets the token before a token of a stream.
    /// </summary>
    /// <param name="stream">The token view. Must not be <see langword="null"/>.</param>
    /// <param name="index">The index of the token in <see cref="TokenStream.Tokens"/>.</param>
    /// <returns>The token at <c>index - 1</c>, or <see langword="null"/> for the first token.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> is outside the tokens.</exception>
    public static SourceToken? Previous(TokenStream stream, int index)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, stream.Tokens.Count);
        return index > 0 ? stream.Tokens[index - 1] : null;
    }

    /// <summary>
    ///     Gets the token after a token of a stream.
    /// </summary>
    /// <param name="stream">The token view. Must not be <see langword="null"/>.</param>
    /// <param name="index">The index of the token in <see cref="TokenStream.Tokens"/>.</param>
    /// <returns>The token at <c>index + 1</c>, or <see langword="null"/> for the last token that was read.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> is outside the tokens.</exception>
    public static SourceToken? Next(TokenStream stream, int index)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, stream.Tokens.Count);
        return index + 1 < stream.Tokens.Count ? stream.Tokens[index + 1] : null;
    }
}
