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
///     One token of the YAML token stream: its kind and the exact extent of its text in the document.
/// </summary>
/// <remarks>
///     <para>
///         The extent is half open: <see cref="Start"/> is the position of the first character and
///         <see cref="End"/> the position just after the last one, so the text between two tokens on one line is
///         the difference of the offsets. A token without text, such as the end of a block collection or the
///         start of a simple key, has an extent of length 0. The extents are normalized by the token reader so
///         that rules and later fixes can rely on them: brackets and braces are one character wide, a document
///         end marker is three characters wide, and a directive ends with its text.
///     </para>
///     <para>
///         Instances are immutable and safe for concurrent use.
///     </para>
/// </remarks>
internal sealed class SourceToken
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="SourceToken"/> class.
    /// </summary>
    /// <param name="kind">The kind of the token.</param>
    /// <param name="start">The position of the first character of the token.</param>
    /// <param name="end">The position just after the last character of the token.</param>
    /// <param name="scalarStyle">The style of a scalar token; <see cref="TokenScalarStyle.None"/> for any other kind.</param>
    /// <param name="value">
    ///     The decoded value of a scalar token, the name of an anchor or alias token (without <c>&amp;</c> or
    ///     <c>*</c>), or the handle and suffix of a tag token; the empty string for any other kind.
    /// </param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="end"/> is before <paramref name="start"/>.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public SourceToken(
        TokenKind kind,
        SourcePosition start,
        SourcePosition end,
        TokenScalarStyle scalarStyle = TokenScalarStyle.None,
        string value = "")
    {
        ArgumentNullException.ThrowIfNull(value);
        if (end.Index < start.Index)
        {
            throw new ArgumentException("The end of a token must not be before its start.", nameof(end));
        }

        Kind = kind;
        Start = start;
        End = end;
        ScalarStyle = scalarStyle;
        Value = value;
    }

    /// <summary>
    ///     Gets the kind of the token.
    /// </summary>
    public TokenKind Kind { get; }

    /// <summary>
    ///     Gets the position of the first character of the token.
    /// </summary>
    public SourcePosition Start { get; }

    /// <summary>
    ///     Gets the position just after the last character of the token; equal to <see cref="Start"/> for a
    ///     token without text.
    /// </summary>
    public SourcePosition End { get; }

    /// <summary>
    ///     Gets the style of a scalar token, or <see cref="TokenScalarStyle.None"/> for any other kind.
    /// </summary>
    public TokenScalarStyle ScalarStyle { get; }

    /// <summary>
    ///     Gets the decoded value of a scalar token (escapes resolved, line breaks folded), the name of an
    ///     anchor or alias token without its <c>&amp;</c> or <c>*</c>, or the handle and suffix of a tag token;
    ///     the empty string for any other kind.
    /// </summary>
    public string Value { get; }

    /// <summary>
    ///     Gets a value indicating whether the token is the question mark of an explicit key, as opposed to the
    ///     empty token that stands at the start of a simple key.
    /// </summary>
    public bool IsExplicitKey => Kind == TokenKind.Key && End.Index > Start.Index;

    /// <summary>
    ///     Gets a value indicating whether the token is a literal or folded block scalar.
    /// </summary>
    public bool IsBlockScalar => Kind == TokenKind.Scalar && ScalarStyle is TokenScalarStyle.Literal or TokenScalarStyle.Folded;
}
