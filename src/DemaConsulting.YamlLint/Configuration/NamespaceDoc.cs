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

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     How a lint run is configured: <c>YamlLintSettings</c>, the settings of a whole run, <c>RuleSettings</c>, the
///     settings of one rule, and <c>SettingsResolver</c>, <c>SettingsLoader</c>, and <c>SettingsLocator</c>, which
///     find and read yamllint-format configuration files. Start at <c>SettingsResolver.ResolveAsync</c> to get the
///     configuration that applies to a directory, exactly as the <c>yamllint</c> tool does and ready for
///     <c>YamlLinter</c>; at <c>YamlLintSettings.Default</c> to lint with yamllint's usual rules; or at
///     <c>SettingsLoader.LoadFileAsync</c> to use one named file.
/// </summary>
/// <remarks>
///     <para>
///         There are four ways to get a <c>YamlLintSettings</c>, and all of them give an immutable, thread-safe value
///         that you hand to <c>YamlLinter</c> (in <c>DemaConsulting.YamlLint.Linting</c>, the entry point of the
///         library):
///     </para>
///     <list type="number">
///         <item><description>
///             <b>The configuration that applies to a directory.</b> <c>SettingsResolver.ResolveAsync(workingDirectory,
///             configFile, configData, cancellationToken)</c> picks the configuration the way the tool does and returns
///             a <c>SettingsResolveResult</c> with the settings, the <c>SettingsRoot</c> directory for
///             <c>LintFilesRequest.SettingsRoot</c>, and the diagnostics. This is the right choice for most
///             programs; see the end-to-end example in <c>DemaConsulting.YamlLint.Linting</c>.
///         </description></item>
///         <item><description>
///             <b>A preset.</b> <c>YamlLintSettings.Default</c> and <c>YamlLintSettings.Relaxed</c> are yamllint's
///             <c>default</c> and <c>relaxed</c> configurations. A new <c>YamlLintSettings</c> has <em>no</em> rule
///             enabled, as a yamllint configuration without <c>extends</c> does, so start from a preset unless you
///             want an explicit rule list.
///         </description></item>
///         <item><description>
///             <b>Code.</b> <c>WithRule(ruleId, RuleSettings)</c> returns a copy with one rule replaced and
///             <c>WithRules</c> transforms all of them. <c>RuleSettings.Enable(level, options)</c> and
///             <c>RuleSettings.Disable()</c> build the rule settings; an option is a name with an
///             <c>OptionValue</c> (see <c>DemaConsulting.YamlLint.Rules</c>). The 23 rule names are in
///             <c>RuleCatalog.RuleIds</c>; an unknown name throws <c>ArgumentException</c>.
///         </description></item>
///         <item><description>
///             <b>A configuration file or text.</b> <c>SettingsLoader.LoadFileAsync</c> reads a file,
///             <c>SettingsLoader.Parse</c> maps YAML text, and <c>SettingsLoader.ParseConfigData</c> accepts what
///             yamllint's <c>--config-data</c> accepts: a preset name or YAML text. The result is a
///             <c>SettingsLoadResult</c>, which does not know the directory of the file; use the resolver when you
///             need that.
///         </description></item>
///     </list>
///     <para>
///         <b>What the presets enable.</b> <c>YamlLintSettings.Default</c> is yamllint's <c>default</c> configuration
///         and <c>YamlLintSettings.Relaxed</c> is <c>relaxed</c>, which is <c>default</c> with some rules softened or
///         off, as <c>extends: relaxed</c> does in a configuration file. A new <c>YamlLintSettings</c> enables no rule.
///         The levels of the 23 rules that this version checks are these; the options that a preset sets are in the
///         last column, and every option that is not listed has the default of the rule (see
///         <c>DemaConsulting.YamlLint.Rules</c>). <c>default</c> enables <c>anchors</c>, <c>indentation</c>,
///         <c>key-duplicates</c>, and <c>truthy</c> (the last as a warning), and <c>relaxed</c> disables
///         <c>truthy</c>.
///     </para>
///     <list type="table">
///         <listheader><term>Rule id</term><description><c>default</c> / <c>relaxed</c> (options that <c>relaxed</c> sets)</description></listheader>
///         <item><term><c>anchors</c></term><description>error / error</description></item>
///         <item><term><c>braces</c></term><description>error / warning (<c>max-spaces-inside</c> 1)</description></item>
///         <item><term><c>brackets</c></term><description>error / warning (<c>max-spaces-inside</c> 1)</description></item>
///         <item><term><c>colons</c></term><description>error / warning</description></item>
///         <item><term><c>commas</c></term><description>error / warning</description></item>
///         <item><term><c>comments</c></term><description>warning / off</description></item>
///         <item><term><c>comments-indentation</c></term><description>warning / off</description></item>
///         <item><term><c>document-end</c></term><description>off / off</description></item>
///         <item><term><c>document-start</c></term><description>warning / off</description></item>
///         <item><term><c>empty-lines</c></term><description>error / warning</description></item>
///         <item><term><c>empty-values</c></term><description>off / off</description></item>
///         <item><term><c>float-values</c></term><description>off / off</description></item>
///         <item><term><c>hyphens</c></term><description>error / warning</description></item>
///         <item><term><c>indentation</c></term><description>error / warning (<c>indent-sequences</c> consistent)</description></item>
///         <item><term><c>key-duplicates</c></term><description>error / error</description></item>
///         <item><term><c>key-ordering</c></term><description>off / off</description></item>
///         <item><term><c>line-length</c></term><description>error / warning (<c>allow-non-breakable-inline-mappings</c> true)</description></item>
///         <item><term><c>new-line-at-end-of-file</c></term><description>error / error</description></item>
///         <item><term><c>new-lines</c></term><description>error / error</description></item>
///         <item><term><c>octal-values</c></term><description>off / off</description></item>
///         <item><term><c>quoted-strings</c></term><description>off / off</description></item>
///         <item><term><c>trailing-spaces</c></term><description>error / error</description></item>
///         <item><term><c>truthy</c></term><description>warning / off</description></item>
///     </list>
///     <para>
///         <b>Errors are data, not exceptions.</b> A configuration problem (invalid YAML, an unknown key or rule name,
///         an invalid option, a missing file, an <c>extends</c> cycle) never throws. Check
///         <c>Succeeded</c> on the <c>SettingsResolveResult</c> or the <c>SettingsLoadResult</c>: when it is
///         <see langword="false"/>, <c>Settings</c> is
///         <see langword="null"/> (a configuration with an error is never partly applied) and <c>Diagnostics</c>
///         lists <em>every</em> error, each a <c>SettingsDiagnostic</c> with the file, the 1-based line and column when
///         known, and the message. <c>SettingsDiagnostic.ToString()</c> prints <c>file(line,column): error: message</c>,
///         which editors and CI log parsers make clickable. <c>SettingsDiagnostic.FilePath</c> is the path as it was
///         passed in, not a full path: the string given to <c>LoadFileAsync</c> or as <c>configFile</c>, the full path
///         of a file that the search found, and <c>&lt;config-data&gt;</c> for inline data. Only null or empty
///         arguments and cancellation throw.
///     </para>
///     <para>
///         <b>The configuration format</b> is yamllint's: a YAML mapping with the keys <c>extends</c> (<c>default</c>,
///         <c>relaxed</c>, or a path relative to the file), <c>rules</c> (each rule is <c>enable</c>, <c>disable</c>, or a
///         mapping with <c>level</c> of <c>error</c> or <c>warning</c>, <c>ignore</c> or <c>ignore-from-file</c>, and the
///         rule's options), <c>ignore</c> or <c>ignore-from-file</c> (gitignore-style patterns for the whole run),
///         <c>yaml-files</c> (the patterns that decide which files a directory search lints; by default
///         <c>*.yaml</c>, <c>*.yml</c>, and <c>.yamllint</c>), and <c>locale</c>. Any other key is an error. Every rule
///         name of yamllint is accepted, with its options, so existing yamllint
///         configurations load.
///     </para>
///     <para>
///         <b>Finding and applying a configuration file.</b> <c>SettingsResolver.ResolveAsync</c> uses this order, which
///         is the order of the <c>yamllint</c> tool: an explicit file (<c>configFile</c>, as with <c>-c</c>), else explicit
///         data (<c>configData</c>, as with <c>-d</c>), else <c>SettingsLocator.Find(directory)</c>, which returns the
///         full path of the nearest <c>.yamllint</c>, <c>.yamllint.yaml</c>, or <c>.yamllint.yml</c> in the directory or
///         one of its parents (or <see langword="null"/>), else <c>YamlLintSettings.Default</c>. The patterns in
///         <c>ignore</c> are relative to the directory of the configuration file, and the result's
///         <c>SettingsRoot</c> is that directory (the full path of the working directory for data and defaults), so
///         pass it as <c>LintFilesRequest.SettingsRoot</c> (see <c>DemaConsulting.YamlLint.Linting</c>). Unlike
///         yamllint, the search does not stop at the home directory and ignores the <c>YAMLLINT_CONFIG_FILE</c>
///         environment variable and user-level configuration.
///     </para>
///     <para>
///         <b>Key rules.</b> Everything here is immutable: a <c>with</c> expression, <c>WithRule</c>, and
///         <c>WithRules</c> return copies, and collections assigned to the settings are copied. All members are safe to
///         call from many threads at once. <c>Parse</c> and <c>ParseConfigData</c> are synchronous and read files only
///         when the configuration names one (<c>extends</c> with a path, <c>ignore-from-file</c>);
///         <c>ResolveAsync</c>, <c>LoadFileAsync</c>, and <c>SettingsLocator.Find</c> read the file system and write
///         nothing, and only <c>ResolveAsync</c> and <c>LoadFileAsync</c> accept a <c>CancellationToken</c>. The
///         settings are the input of <c>YamlLinter.LintText</c> and <c>YamlLinter.LintFilesAsync</c>; the options that
///         each implemented rule accepts, and their valid ranges, are listed in the remarks of
///         <c>DemaConsulting.YamlLint.Rules</c>.
///     </para>
/// </remarks>
/// <example>
///     Resolve the configuration that applies to the current directory, report every error, and otherwise tighten one
///     rule in code. A project without a configuration file gets yamllint's default rules. To lint with the result,
///     see the example in <c>DemaConsulting.YamlLint.Linting</c>.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using System.Threading;
/// using System.Threading.Tasks;
/// using DemaConsulting.YamlLint.Configuration;
/// using DemaConsulting.YamlLint.Rules;
///
/// // The nearest .yamllint, .yamllint.yaml or .yamllint.yml of the directory or its parents, else the defaults
/// SettingsResolveResult resolved = await SettingsResolver.ResolveAsync(
///     Directory.GetCurrentDirectory(),
///     cancellationToken: CancellationToken.None);
/// if (!resolved.Succeeded)
/// {
///     // Every error of the configuration, as file(line,column): error: message
///     foreach (SettingsDiagnostic diagnostic in resolved.Diagnostics)
///     {
///         Console.Error.WriteLine(diagnostic);
///     }
///
///     return 1;
/// }
///
/// // Settings are immutable: this is a copy with line-length reporting warnings at 120 characters
/// YamlLintSettings settings = resolved.Settings!.WithRule(
///     "line-length",
///     RuleSettings.Enable(RuleLevel.Warning, ("max", OptionValue.Integer(120))));
///
/// Console.WriteLine($"root: {resolved.SettingsRoot}; file: {resolved.ConfigFile ?? "(none)"}; line-length enabled: {settings.GetRule("line-length").Enabled}");
/// return 0;
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
