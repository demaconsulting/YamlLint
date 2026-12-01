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
///     A string whose quoting the <c>quoted-strings</c> rule objects to, with what a fixer needs to correct it.
/// </summary>
/// <remarks>
///     The token index refers to <see cref="TokenStream.Tokens"/>. A fixer that adds quotes writes
///     <see cref="Value"/> in <see cref="AllowedStyle"/> (or a style of its choice when that is
///     <see langword="null"/>), and one that removes quotes writes it as a plain scalar; both keep the value. A
///     fixer must still check <see cref="ScalarQuoting.RequiresQuotes"/> before it removes quotes from a string that
///     another option forces to be quoted. Instances are immutable and safe for concurrent use.
/// </remarks>
/// <param name="TokenIndex">The index of the scalar token.</param>
/// <param name="IsKey">Whether the string is a key of a mapping.</param>
/// <param name="Value">The decoded value of the string.</param>
/// <param name="Style">The style that the string is written in.</param>
/// <param name="InFlow">Whether the string is inside a flow collection.</param>
/// <param name="Issue">What is wrong with the quoting.</param>
/// <param name="AllowedStyle">For <see cref="QuotingIssue.NotQuoted"/> and <see cref="QuotingIssue.WrongQuoteType"/>, the only quoted style that the options allow, or <see langword="null"/> when any quoted style is allowed; <see langword="null"/> for <see cref="QuotingIssue.RedundantlyQuoted"/>.</param>
/// <param name="Message">The message that the rule reports.</param>
internal sealed record QuotingDecision(
    int TokenIndex,
    bool IsKey,
    string Value,
    TokenScalarStyle Style,
    bool InFlow,
    QuotingIssue Issue,
    TokenScalarStyle? AllowedStyle,
    string Message);
