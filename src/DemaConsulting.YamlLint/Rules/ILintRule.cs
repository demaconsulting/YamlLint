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
///     The contract that every lint rule implements: a rule examines a document and reports findings.
/// </summary>
/// <remarks>
///     The contract is deliberately small so that adding a rule is a local change: one class that
///     implements this interface plus one entry in the rule catalog. A rule instance is created once for
///     a set of options and is then used for many documents, so implementations must be immutable and
///     safe for concurrent use. Rules are synchronous and CPU bound; they perform no I/O and cannot be
///     canceled.
/// </remarks>
internal interface ILintRule
{
    /// <summary>
    ///     Gets the identifier of the rule, such as <c>line-length</c>, which is also its yamllint name.
    /// </summary>
    string Id { get; }

    /// <summary>
    ///     Checks a document and reports every violation of this rule.
    /// </summary>
    /// <param name="document">The document to check. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     The findings in document order (by line, then column); an empty sequence when the document
    ///     complies. The sequence may be lazily evaluated, so callers enumerate it once.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    IEnumerable<RuleFinding> Check(SourceDocument document);
}
