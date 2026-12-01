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
///     settings of one rule, and <c>SettingsLoader</c> and <c>SettingsLocator</c>, which read yamllint-format
///     configuration files. Start at <c>YamlLintSettings.Default</c> to lint with yamllint's usual rules, or at
///     <c>SettingsLoader.LoadFileAsync</c> to use a project's <c>.yamllint.yaml</c>.
/// </summary>
/// <remarks>
///     <para>
///         There are three ways to get a <c>YamlLintSettings</c>, and all of them give an immutable, thread-safe value
///         that you hand to <c>YamlLinter</c> (in <c>DemaConsulting.YamlLint.Linting</c>):
///     </para>
///     <list type="number">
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
///             <c>SettingsLoadResult</c>.
///         </description></item>
///     </list>
///     <para>
///         <b>Errors are data, not exceptions.</b> A configuration problem (invalid YAML, an unknown key or rule name,
///         an invalid option, a missing file, an <c>extends</c> cycle) never throws. Check
///         <c>SettingsLoadResult.Succeeded</c>: when it is <see langword="false"/>, <c>Settings</c> is
///         <see langword="null"/> (a configuration with an error is never partly applied) and <c>Diagnostics</c>
///         lists <em>every</em> error, each a <c>SettingsDiagnostic</c> with the file, the 1-based line and column when
///         known, and the message. <c>SettingsDiagnostic.ToString()</c> prints <c>file(line,column): error: message</c>,
///         which editors and CI log parsers make clickable. Only null or empty arguments and cancellation throw.
///     </para>
///     <para>
///         <b>The configuration format</b> is yamllint's: a YAML mapping with the keys <c>extends</c> (<c>default</c>,
///         <c>relaxed</c>, or a path relative to the file), <c>rules</c> (each rule is <c>enable</c>, <c>disable</c>, or a
///         mapping with <c>level</c> of <c>error</c> or <c>warning</c>, <c>ignore</c> or <c>ignore-from-file</c>, and the
///         rule's options), <c>ignore</c> or <c>ignore-from-file</c> (gitignore-style patterns for the whole run),
///         <c>yaml-files</c> (the patterns that decide which files a directory search lints; by default
///         <c>*.yaml</c>, <c>*.yml</c>, and <c>.yamllint</c>), and <c>locale</c>. Any other key is an error. The rules
///         that this version does not check yet are still accepted, with their options, so existing yamllint
///         configurations load.
///     </para>
///     <para>
///         <b>Finding and applying a configuration file, as the <c>yamllint</c> tool does.</b> The library does not
///         decide for you which configuration applies; the tool uses this order, which you can copy: an explicit file
///         (<c>LoadFileAsync</c>), else explicit data (<c>ParseConfigData</c>), else
///         <c>SettingsLocator.Find(directory)</c>, which returns the full path of the nearest
///         <c>.yamllint</c>, <c>.yamllint.yaml</c>, or <c>.yamllint.yml</c> in the directory or one of its parents (or
///         <see langword="null"/>), else <c>YamlLintSettings.Default</c>. The patterns in <c>ignore</c> are relative to
///         the directory of the configuration file, so pass that directory as <c>LintFilesRequest.SettingsRoot</c>
///         (see <c>DemaConsulting.YamlLint.Linting</c>); for settings that did not come from a file, the working
///         directory is the root. <c>SettingsLoadResult</c> does not tell you the file's directory, so keep it from the
///         path you loaded. Unlike yamllint, the search does not stop at the home directory and ignores the
///         <c>YAMLLINT_CONFIG_FILE</c> environment variable and user-level configuration.
///     </para>
///     <para>
///         <b>Key rules.</b> Everything here is immutable: a <c>with</c> expression, <c>WithRule</c>, and
///         <c>WithRules</c> return copies, and collections assigned to the settings are copied. All members are safe to
///         call from many threads at once. <c>Parse</c> and <c>ParseConfigData</c> are synchronous and read files only
///         when the configuration names one (<c>extends</c> with a path, <c>ignore-from-file</c>);
///         <c>LoadFileAsync</c> and <c>SettingsLocator.Find</c> read the file system and write nothing, and only
///         <c>LoadFileAsync</c> accepts a <c>CancellationToken</c>. The settings are the input of
///         <c>YamlLinter.LintText</c> and <c>YamlLinter.LintFilesAsync</c>; the options that each implemented rule
///         accepts are listed in the remarks of <c>DemaConsulting.YamlLint.Rules</c>.
///     </para>
/// </remarks>
/// <example>
///     Load the nearest configuration file, report every error, and otherwise tighten one rule in code. A project
///     without a configuration file gets yamllint's default rules.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using System.Threading;
/// using System.Threading.Tasks;
/// using DemaConsulting.YamlLint.Configuration;
/// using DemaConsulting.YamlLint.Rules;
///
/// string directory = Directory.GetCurrentDirectory();
///
/// // The nearest .yamllint, .yamllint.yaml or .yamllint.yml of the directory or its parents, or null
/// string? path = SettingsLocator.Find(directory);
///
/// YamlLintSettings settings;
/// string root = directory; // the directory that the ignore patterns are relative to
/// if (path is null)
/// {
///     settings = YamlLintSettings.Default;
/// }
/// else
/// {
///     SettingsLoadResult load = await SettingsLoader.LoadFileAsync(path, CancellationToken.None);
///     if (!load.Succeeded)
///     {
///         // Every error of the configuration, as file(line,column): error: message
///         foreach (SettingsDiagnostic diagnostic in load.Diagnostics)
///         {
///             Console.Error.WriteLine(diagnostic);
///         }
///
///         return 1;
///     }
///
///     settings = load.Settings!;
///     root = Path.GetDirectoryName(Path.GetFullPath(path))!;
/// }
///
/// // Settings are immutable: this is a copy with line-length reporting warnings at 120 characters
/// settings = settings.WithRule(
///     "line-length",
///     RuleSettings.Enable(RuleLevel.Warning, ("max", OptionValue.Integer(120))));
///
/// Console.WriteLine($"root: {root}; line-length enabled: {settings.GetRule("line-length").Enabled}");
/// return 0;
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
