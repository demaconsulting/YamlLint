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

namespace DemaConsulting.YamlLint.Fixing;

/// <summary>
///     Fixing. <c>YamlFixer</c> is THE entry point: it fixes a text (<c>FixText</c>) or a set of files
///     (<c>FixFilesAsync</c>) with a <c>YamlLintSettings</c>, without changing what the YAML loads to. The other
///     types carry the input and the answer: <c>FixFilesRequest</c> is the input of <c>FixFilesAsync</c> and
///     <c>FixOptions</c> bounds the work and opts in to the unsafe fixes; <c>FixedFile</c> is the answer for one file or
///     text, with the
///     <c>AppliedFix</c> and <c>RefusedFix</c> entries and the remaining <c>LintProblem</c> values, and
///     <c>FixResult</c> is the answer for a run over files. Start at <c>YamlFixer</c>.
/// </summary>
/// <remarks>
///     <para>
///         Fixing is a loop. The fixer lints the text, collects the fixes of the problems that have one, applies
///         the ones that do not overlap in one step, and lints again, until no fixable problem is left or a pass makes
///         no progress. After every pass it compares the data that the text loads to before and after, under the
///         rules of YAML 1.1 like yamllint's loader and under the core schema of YAML 1.2, and refuses a pass that
///         would change it; the refused fixes are
///         listed in <c>FixedFile.RefusedFixes</c> and their problems stay. The fixes of long lines are also refused
///         when they would add a problem of an enabled rule, and the problems that a rule cannot fix and explains are
///         listed there too, with the reason. A text that does not parse is never
///         changed; its syntax problem is reported. The settings decide which rules fix: a rule that is disabled,
///         ignored for the file, or switched off by a <c># yamllint</c> directive at a line does not change that line.
///     </para>
///     <para>
///         A file keeps its encoding, its byte order mark, and its line ending style, and is written only when its
///         text changed, through a temporary file in the same folder that replaces the original and keeps its
///         metadata where the platform supports it (the attributes and access control list on Windows, the
///         permission mode on Unix-like systems; the owner of a file is not preserved). A dry run
///         (<c>FixFilesRequest.WriteChanges</c> off) writes nothing and gives the fixed text, and
///         <c>FixedFile.ToUnifiedDiff</c> shows the change.
///     </para>
///     <para>
///         A plain fix run changes formatting only and never changes a value. Four rules have unsafe fixes, as
///         <c>RuleCatalog.GetFixSafety</c> tells: <c>truthy</c>, <c>octal-values</c>, and <c>float-values</c> rewrite
///         how a value is written (the YAML 1.1 value is kept, a YAML 1.2 loader may read the new spelling differently:
///         <c>yes</c> is text there), and <c>key-ordering</c> sorts the keys of a mapping. They are applied only when
///         <c>FixOptions.UnsafeFixes</c> is <see langword="true"/> (the default is <see langword="false"/>), and even
///         then only within the difference that their rule declares. <c>LintProblem.UnsafeFixable</c> tells which
///         problems only the unsafe fixes can repair. The rule <c>key-duplicates</c> is report-only: a repeated key is
///         never changed, with or without the unsafe fixes, because every way to resolve it changes the data in a way
///         that only the author can choose.
///     </para>
///     <para>
///         Fixing is available for 22 of the 23 rules that can be configured, as <c>RuleCatalog.GetFixability</c>
///         tells. Fixable
///         yes (every finding has a fix): <c>colons</c>, <c>commas</c>, <c>comments</c>,
///         <c>comments-indentation</c>, <c>empty-lines</c>, <c>hyphens</c>, <c>new-line-at-end-of-file</c>,
///         <c>new-lines</c>, and <c>truthy</c> (unsafe). Fixable partial (some findings stay for the
///         user): <c>anchors</c>, <c>braces</c>, <c>brackets</c>, <c>document-end</c>, <c>document-start</c>,
///         <c>empty-values</c>, <c>float-values</c> (unsafe), <c>indentation</c>, <c>key-ordering</c> (unsafe),
///         <c>line-length</c>, <c>octal-values</c> (unsafe), <c>quoted-strings</c>, and
///         <c>trailing-spaces</c> (not the spaces of a text line of a block scalar, which are data). Fixable none:
///         <c>key-duplicates</c>. The
///         <c>syntax</c> check has no fix, because a text that does not parse is never changed.
///         <c>LintProblem.Fixable</c> tells, for every problem of a lint run, whether a plain fix run has a fix for it.
///     </para>
/// </remarks>
/// <example>
/// <code>
/// using DemaConsulting.YamlLint.Configuration;
/// using DemaConsulting.YamlLint.Fixing;
///
/// FixedFile fixedFile = YamlFixer.FixText("key:   value   \n", "config/app.yaml", YamlLintSettings.Default);
/// Console.WriteLine(fixedFile.FixedText);                // key: value
/// Console.WriteLine(fixedFile.RemainingProblems.Count);  // 0
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
