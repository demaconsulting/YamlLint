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
///     A fix of a reported problem, ready for the fixing engine: the rule that made it, the edits, and the
///     problem that it removes.
/// </summary>
/// <remarks>
///     Directives and ignore patterns have already been applied: a fix exists only for a problem that is
///     reported. Instances are immutable and safe for concurrent use.
/// </remarks>
/// <param name="Rule">The fixable rule that found the problem.</param>
/// <param name="Fix">The finding with its edits.</param>
/// <param name="Problem">The problem as it is reported, which the fix removes.</param>
internal sealed record PlannedFix(IFixableRule Rule, RuleFix Fix, LintProblem Problem);
