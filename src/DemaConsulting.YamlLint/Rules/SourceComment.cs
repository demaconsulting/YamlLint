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
///     One comment of a document, with the exact extent of its text and its place between the tokens.
/// </summary>
/// <remarks>
///     <para>
///         A comment is not a token: the comment rules need its text and its neighbors, not its place in the
///         token order. <see cref="Start"/> is the number sign and <see cref="End"/> the end of the comment
///         text, which includes trailing spaces but not the line terminator. <see cref="TokenBefore"/> and
///         <see cref="TokenAfter"/> are indexes into <see cref="TokenStream.Tokens"/> of the last token that
///         starts at or before the comment and of the token after it; <see cref="TokenAfter"/> equals the
///         number of tokens when the scanner failed before the next token.
///     </para>
///     <para>
///         Instances are immutable and safe for concurrent use.
///     </para>
/// </remarks>
internal sealed class SourceComment
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="SourceComment"/> class.
    /// </summary>
    /// <param name="start">The position of the number sign.</param>
    /// <param name="end">The position just after the last character of the comment text.</param>
    /// <param name="text">The text of the comment, from the number sign to the end of the line. Must not be <see langword="null"/>.</param>
    /// <param name="isInline">Whether the line has content before the comment.</param>
    /// <param name="tokenBefore">The index of the last token that starts at or before the comment.</param>
    /// <param name="tokenAfter">The index of the token after the comment.</param>
    /// <param name="previousInGap">The index of the previous comment that has the same token before it, or -1.</param>
    /// <param name="followsBlockScalar">Whether the token before the comment is a literal or folded block scalar.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public SourceComment(
        SourcePosition start,
        SourcePosition end,
        string text,
        bool isInline,
        int tokenBefore,
        int tokenAfter,
        int previousInGap,
        bool followsBlockScalar)
    {
        ArgumentNullException.ThrowIfNull(text);
        Start = start;
        End = end;
        Text = text;
        IsInline = isInline;
        TokenBefore = tokenBefore;
        TokenAfter = tokenAfter;
        PreviousInGap = previousInGap;
        FollowsBlockScalar = followsBlockScalar;
    }

    /// <summary>
    ///     Gets the position of the number sign that starts the comment.
    /// </summary>
    public SourcePosition Start { get; }

    /// <summary>
    ///     Gets the position just after the last character of the comment text, before the line terminator.
    /// </summary>
    public SourcePosition End { get; }

    /// <summary>
    ///     Gets the text of the comment, from the number sign to the end of the line without its terminator.
    /// </summary>
    public string Text { get; }

    /// <summary>
    ///     Gets a value indicating whether anything other than white space is before the comment on its line.
    /// </summary>
    public bool IsInline { get; }

    /// <summary>
    ///     Gets the index into <see cref="TokenStream.Tokens"/> of the last token that starts at or before the
    ///     comment.
    /// </summary>
    public int TokenBefore { get; }

    /// <summary>
    ///     Gets the index into <see cref="TokenStream.Tokens"/> of the token after the comment; the number of
    ///     tokens when the scanner failed before it.
    /// </summary>
    public int TokenAfter { get; }

    /// <summary>
    ///     Gets the index into <see cref="TokenStream.Comments"/> of the previous comment that has the same
    ///     token before it, or -1 when this is the first comment after that token.
    /// </summary>
    public int PreviousInGap { get; }

    /// <summary>
    ///     Gets a value indicating whether the token before the comment is a literal or folded block scalar.
    /// </summary>
    public bool FollowsBlockScalar { get; }
}
