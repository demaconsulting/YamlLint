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
///     Which flow collections a rule forbids: the value of the option <c>forbid</c> of the rules for braces and
///     brackets.
/// </summary>
/// <remarks>
///     The option is <c>false</c> (nothing is forbidden), <c>true</c> (every flow collection is forbidden), or the
///     text <c>non-empty</c> (a flow collection is forbidden unless it is empty). The enumeration is immutable and
///     safe for concurrent use.
/// </remarks>
internal enum ForbidMode
{
    /// <summary>
    ///     No flow collection is forbidden; the option is <c>false</c>.
    /// </summary>
    No,

    /// <summary>
    ///     Every flow collection is forbidden; the option is <c>true</c>.
    /// </summary>
    All,

    /// <summary>
    ///     Every flow collection that is not empty is forbidden; the option is <c>non-empty</c>.
    /// </summary>
    NonEmpty
}
