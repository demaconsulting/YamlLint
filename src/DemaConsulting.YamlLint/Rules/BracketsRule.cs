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
///     The <c>brackets</c> rule: forbids flow sequences, or limits the spaces inside the brackets <c>[</c> and
///     <c>]</c>.
/// </summary>
/// <remarks>
///     <para>
///         The rule is <see cref="FlowCollectionRule"/> for flow sequences, which describes the options and the
///         findings. Its messages are <c>forbidden flow sequence</c>, <c>too few spaces inside brackets</c>,
///         <c>too many spaces inside brackets</c>, <c>too few spaces inside empty brackets</c>, and
///         <c>too many spaces inside empty brackets</c>. The options are <c>forbid</c> (<c>true</c>, <c>false</c>, or
///         <c>non-empty</c>; default <c>false</c>), <c>min-spaces-inside</c> (default 0), <c>max-spaces-inside</c>
///         (default 0), <c>min-spaces-inside-empty</c> (default -1), and <c>max-spaces-inside-empty</c> (default -1).
///         The instance is immutable and safe for concurrent use; it is synchronous and cannot be canceled.
///     </para>
/// </remarks>
internal sealed class BracketsRule : FlowCollectionRule
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="BracketsRule"/> class.
    /// </summary>
    /// <param name="options">The validated options.</param>
    private BracketsRule(FlowCollectionOptions options)
        : base("brackets", TokenKind.FlowSequenceStart, TokenKind.FlowSequenceEnd, "flow sequence", "brackets", options)
    {
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>forbid</c>, <c>min-spaces-inside</c>, <c>max-spaces-inside</c>, <c>min-spaces-inside-empty</c>, and
    ///     <c>max-spaces-inside-empty</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("brackets", options => CreateRule(options, o => new BracketsRule(o)), RuleFixability.Partial);
}
