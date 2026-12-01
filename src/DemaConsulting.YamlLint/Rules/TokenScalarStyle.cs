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
///     The style in which a scalar token is written.
/// </summary>
/// <remarks>
///     The style tells rules how to treat the text of a scalar: a literal or folded scalar spans several
///     lines and ends at the start of a line, and a comment after it is not indented like content. The
///     enumeration is immutable and safe for concurrent use.
/// </remarks>
internal enum TokenScalarStyle
{
    /// <summary>
    ///     The token is not a scalar.
    /// </summary>
    None,

    /// <summary>
    ///     A plain scalar, written without quotes.
    /// </summary>
    Plain,

    /// <summary>
    ///     A scalar in single quotes.
    /// </summary>
    SingleQuoted,

    /// <summary>
    ///     A scalar in double quotes.
    /// </summary>
    DoubleQuoted,

    /// <summary>
    ///     A literal block scalar, introduced by <c>|</c>.
    /// </summary>
    Literal,

    /// <summary>
    ///     A folded block scalar, introduced by <c>&gt;</c>.
    /// </summary>
    Folded
}
