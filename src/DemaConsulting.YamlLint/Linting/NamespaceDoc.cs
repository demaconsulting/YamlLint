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

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     Linting itself: <c>YamlLinter</c>, the entry point that lints a text (<c>LintText</c>) or a set of files
///     (<c>LintFilesAsync</c>) with a <c>YamlLintSettings</c>, and the types that carry the answer: <c>LintResult</c>
///     and its <c>LintProblem</c> values. <c>LintFilesRequest</c> is the input of <c>LintFilesAsync</c>. Start at
///     <c>YamlLinter</c>.
/// </summary>
/// <remarks>
///     <para>
///         The common pattern is three steps:
///     </para>
///     <list type="number">
///         <item><description>
///             Get the settings: <c>YamlLintSettings.Default</c>, a copy of it with changed rules, or a configuration
///             file loaded with <c>SettingsLoader</c> (see <c>DemaConsulting.YamlLint.Configuration</c>).
///         </description></item>
///         <item><description>
///             Lint. <c>YamlLinter.LintText(text, displayPath, settings)</c> lints text that you already have and
///             returns the result at once. <c>YamlLinter.LintFilesAsync(request, cancellationToken)</c> takes a
///             <c>LintFilesRequest</c> (the settings, the files and directories in <c>Paths</c>, and optionally
///             <c>WorkingDirectory</c> and <c>SettingsRoot</c>), selects the files (see
///             <c>DemaConsulting.YamlLint.FileSelection</c>), reads and lints each one, and gives one
///             <c>LintResult</c>. An empty <c>Paths</c> lints the working directory.
///         </description></item>
///         <item><description>
///             Read the result: <c>LintResult.Problems</c> (what is wrong), <c>LintResult.Failures</c> (files that could
///             not be checked), <c>FilesChecked</c>, <c>ErrorCount</c>, and <c>WarningCount</c>.
///         </description></item>
///     </list>
///     <para>
///         <b>A problem</b> (<c>LintProblem</c>) has <c>FilePath</c> (as shown to users, with <c>/</c> separators),
///         <c>Line</c> and <c>Column</c> (both 1-based; the column counts characters), <c>Level</c>
///         (<c>RuleLevel.Error</c> or <c>RuleLevel.Warning</c>, the level the settings give the rule), <c>RuleId</c>
///         (for example <c>line-length</c>; it is one of <c>RuleCatalog.ImplementedRuleIds</c> or the pseudo-rule
///         <c>syntax</c> for YAML that does not parse, which is always checked and always reports an error), and
///         <c>Message</c> (yamllint's wording). A <c>LintResult</c> orders its problems by file (in the order they
///         were checked), then line, column, and rule id, so the same input always gives the same output.
///         <b>The help command:</b> the <c>yamllint</c> command-line tool (package
///         <c>DemaConsulting.YamlLint.Tool</c>) explains each rule with <c>yamllint help &lt;RuleId&gt;</c>, for
///         example <c>yamllint help line-length</c>; an application that shows problems to people can print that
///         command beside <c>RuleId</c>. The library itself has no help text.
///     </para>
///     <para>
///         <b>Problems and failures are different.</b> A problem says that a file that was checked does not comply; a
///         <c>FileFailure</c> (in <c>DemaConsulting.YamlLint.FileSelection</c>) says that a path could not be checked at
///         all: it does not exist, cannot be read, or is not text in a supported encoding. A failure never stops the
///         run; the other files are still linted. A caller decides what to do: the tool treats a failure like an
///         error. A typical exit code is 1 when <c>ErrorCount &gt; 0</c> or <c>Failures.Count &gt; 0</c>, and, only in
///         a strict mode, also when <c>WarningCount &gt; 0</c>.
///     </para>
///     <para>
///         <b>Settings that matter here.</b> Which rules run, and at which level, comes from the settings. The
///         ignore patterns and file patterns of the settings select <em>files</em>, so <c>LintFilesAsync</c> applies
///         them and <c>LintText</c> does not; the per-rule <c>ignore</c> patterns apply to both, matched against the
///         <c>displayPath</c> of <c>LintText</c>. Comment directives in the YAML (<c># yamllint disable</c>,
///         <c># yamllint enable</c>, <c># yamllint disable-line</c>, <c># yamllint disable-file</c>, each optionally
///         followed by <c>rule:name</c> items) switch rules off for a range of lines, as in yamllint; <c>disable-file</c>
///         counts only when it is the whole first line of the file. A rule that is
///         enabled but not implemented by this version is accepted and silently not checked; the implemented rules are
///         listed in <c>DemaConsulting.YamlLint.Rules</c>.
///     </para>
///     <para>
///         <b>Key rules.</b> Invalid options of an enabled rule are a caller error: both <c>LintText</c> and
///         <c>LintFilesAsync</c> throw one <c>ArgumentException</c> that lists every problem (<c>LintFilesAsync</c>
///         throws it from the call itself, not from the returned task), before anything is checked. Null arguments throw
///         <c>ArgumentNullException</c>. Cancellation is the only exception that the returned task throws:
///         <c>OperationCanceledException</c>, observed between files and while a file is read; <c>LintText</c> is
///         synchronous, CPU bound, and cannot be canceled. A byte order mark is ignored, and files are decoded as UTF-8
///         (or UTF-16 and UTF-32 with a byte order mark); text that cannot be decoded is a failure. Files are linted
///         one after another, so a run is deterministic but not parallel; to lint in parallel, split the paths and call
///         <c>LintFilesAsync</c> once per part. Everything is thread-safe: <c>YamlLinter</c> keeps no state, and the
///         settings, requests, and results are immutable, so one settings instance can be shared by any number of
///         concurrent calls. <c>LintFilesAsync</c> reads files and writes nothing.
///     </para>
/// </remarks>
/// <example>
///     Lint a folder with the nearest configuration (or the defaults), print every problem in the
///     <c>file:line:column: level: message [rule]</c> style, and compute an exit code. Lint a single string the same
///     way with <c>YamlLinter.LintText</c>.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using System.Threading;
/// using DemaConsulting.YamlLint.Configuration;
/// using DemaConsulting.YamlLint.Linting;
///
/// // 1. Settings: the nearest configuration file, else yamllint's defaults
/// string workingDirectory = Directory.GetCurrentDirectory();
/// string? configPath = SettingsLocator.Find(workingDirectory);
/// YamlLintSettings settings = YamlLintSettings.Default;
/// string settingsRoot = workingDirectory;
/// if (configPath is not null)
/// {
///     SettingsLoadResult load = await SettingsLoader.LoadFileAsync(configPath);
///     if (!load.Succeeded)
///     {
///         foreach (SettingsDiagnostic diagnostic in load.Diagnostics)
///         {
///             Console.Error.WriteLine(diagnostic);
///         }
///
///         return 1;
///     }
///
///     settings = load.Settings!;
///     settingsRoot = Path.GetDirectoryName(Path.GetFullPath(configPath))!;
/// }
///
/// // 2. Lint. Paths are files or folders; none means the working directory.
/// using var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(1));
/// LintResult result;
/// try
/// {
///     result = await YamlLinter.LintFilesAsync(
///         new LintFilesRequest
///         {
///             Settings = settings,
///             Paths = ["src", "config.yaml"],
///             WorkingDirectory = workingDirectory,
///             SettingsRoot = settingsRoot,
///         },
///         cancellation.Token);
/// }
/// catch (ArgumentException exception)
/// {
///     // An enabled rule has invalid options; the message lists every problem
///     Console.Error.WriteLine(exception.Message);
///     return 1;
/// }
///
/// // 3. Read the result
/// foreach (LintProblem problem in result.Problems)
/// {
///     Console.WriteLine($"{problem.FilePath}:{problem.Line}:{problem.Column}: {problem.Level} {problem.Message} [{problem.RuleId}]");
/// }
///
/// foreach (var failure in result.Failures)
/// {
///     Console.Error.WriteLine($"{failure.Path}: {failure.Message}");
/// }
///
/// Console.WriteLine($"{result.FilesChecked} files checked, {result.ErrorCount} errors, {result.WarningCount} warnings");
/// return result.ErrorCount > 0 || result.Failures.Count > 0 ? 1 : 0;
/// </code>
///     Lint a string that has no file:
///     <code language="csharp">
/// using System;
/// using DemaConsulting.YamlLint.Configuration;
/// using DemaConsulting.YamlLint.Linting;
///
/// LintResult result = YamlLinter.LintText("key: value   \n", "config/app.yaml", YamlLintSettings.Default);
/// foreach (LintProblem problem in result.Problems)
/// {
///     // config/app.yaml:1:11: Error trailing spaces [trailing-spaces]
///     Console.WriteLine($"{problem.FilePath}:{problem.Line}:{problem.Column}: {problem.Level} {problem.Message} [{problem.RuleId}]");
/// }
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
