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

using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     The result of checking one document for the fixing engine: the problems, and the fixes of the problems
///     that have one.
/// </summary>
/// <remarks>
///     The problems are the ones that <see cref="DocumentLinter.Lint"/> returns. Instances are created by
///     <see cref="DocumentLinter.Analyze"/> and are immutable once created; the lists are not copied, so
///     callers must not change them.
/// </remarks>
/// <param name="Problems">The problems ordered by line, column, and rule identifier.</param>
/// <param name="Fixes">The fixes of the fixable problems, in the order of the rules and then of the document.</param>
/// <param name="HasSyntaxError">Whether the document does not parse, which is when the fixing engine leaves it alone.</param>
internal sealed record DocumentAnalysis(
    IReadOnlyList<LintProblem> Problems,
    IReadOnlyList<PlannedFix> Fixes,
    bool HasSyntaxError)
{
    /// <summary>
    ///     Gets the problems that their rule cannot fix, with the reason that the rule gives, in the order of the
    ///     rules and then of the document; empty for a document with a syntax error or a skipped file.
    /// </summary>
    public IReadOnlyList<UnfixedProblem> Unfixed { get; init; } = [];
}

/// <summary>
///     A problem that its rule cannot fix, together with the reason that the rule gives.
/// </summary>
/// <param name="Problem">The problem.</param>
/// <param name="Reason">Why the rule cannot fix it, in words for a user.</param>
internal sealed record UnfixedProblem(LintProblem Problem, string Reason);
