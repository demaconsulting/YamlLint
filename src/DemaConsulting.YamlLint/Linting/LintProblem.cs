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

using DemaConsulting.YamlLint.Configuration;

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     A problem that the linter found in a file: where it is, how serious it is, which rule found it, and
///     what is wrong.
/// </summary>
/// <remarks>
///     The identifier of a rule that this version checks is one of <see cref="Rules.RuleCatalog.ImplementedRuleIds"/>.
///     The <c>yamllint</c> command-line tool explains a rule with <c>yamllint help &lt;rule-id&gt;</c>; the library
///     itself carries no help text.
///     The pseudo-rule <c>syntax</c> reports YAML that does not parse; it is always checked, always reports
///     at <see cref="RuleLevel.Error"/>, and is not part of the rule catalog. The record is immutable and
///     safe for concurrent use.
/// </remarks>
/// <param name="FilePath">
///     The path of the file as it is shown to users: with <c>/</c> as separator when the problem comes from
///     <see cref="YamlLinter.LintFilesAsync"/>, and exactly the display path that the caller gave to
///     <see cref="YamlLinter.LintText"/> otherwise.
/// </param>
/// <param name="Line">The 1-based line number of the problem.</param>
/// <param name="Column">The 1-based column number of the problem, counted in characters of the line.</param>
/// <param name="Level">The level at which the problem is reported.</param>
/// <param name="RuleId">The identifier of the rule that found the problem, such as <c>line-length</c>, or <c>syntax</c>.</param>
/// <param name="Message">The message that describes the problem, using the wording of yamllint.</param>
/// <param name="Fixable">
///     <see langword="true"/> when the fixing engine has a fix for this problem that a plain fixing run applies, so that <c>YamlFixer</c> (in the
///     <c>DemaConsulting.YamlLint.Fixing</c> namespace) will try it; <see langword="false"/> otherwise, which is
///     the value of every problem of a rule without a fix, of a kind of problem that the fix of a rule leaves
///     to the user, of a problem that only an unsafe fix can remove (see <paramref name="UnsafeFixable"/>), and of the <c>syntax</c> problem. The fix of a problem is still refused when it would change
///     the loaded data of the file beyond what the rule declares. The default is <see langword="false"/>.
/// </param>
/// <param name="UnsafeFixable">
///     <see langword="true"/> when the problem has a fix that the fixing engine applies only when unsafe fixes
///     are enabled (<c>FixOptions.UnsafeFixes</c>), because the fix changes how a value is written or the order of
///     the keys; never <see langword="true"/> together with <paramref name="Fixable"/>. The default is
///     <see langword="false"/>.
/// </param>
public sealed record LintProblem(
    string FilePath,
    int Line,
    int Column,
    RuleLevel Level,
    string RuleId,
    string Message,
    bool Fixable = false,
    bool UnsafeFixable = false);
