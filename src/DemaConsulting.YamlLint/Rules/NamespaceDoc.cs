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
///     The rules that yamllint defines and the values of their options: <c>RuleCatalog</c>, which names every rule
///     and says which ones this version checks, <c>OptionValue</c> with <c>OptionKind</c>, the typed value of a
///     rule option, and <c>RuleFixability</c> and <c>FixSafety</c>, which say how much of a rule the fixer fixes and
///     whether a plain fix run applies those fixes. You use this namespace to enable a rule in code with an option, or
///     to find out which rules
///     exist. The rules themselves are internal: you configure them through <c>RuleSettings</c> (in
///     <c>DemaConsulting.YamlLint.Configuration</c>) and never create one. Start at <c>RuleCatalog</c>.
/// </summary>
/// <remarks>
///     <para>
///         <b>The catalog.</b> <c>RuleCatalog.RuleIds</c> holds the 23 rule names that yamllint defines, in ordinal
///         order (<c>anchors</c>, <c>braces</c>, <c>brackets</c>, <c>colons</c>, <c>commas</c>, <c>comments</c>,
///         <c>comments-indentation</c>, <c>document-end</c>, <c>document-start</c>, <c>empty-lines</c>,
///         <c>empty-values</c>, and so on); these are the names a configuration may use.
///         <c>RuleCatalog.ImplementedRuleIds</c> holds the ones that this version checks. <c>IsKnown</c> and
///         <c>IsImplemented</c> test a name (case-sensitively; both return <see langword="false"/> for
///         <see langword="null"/>).
///     </para>
///     <para>
///         <b>Implemented now:</b> the problems of all 23 rules are reported. The line-based rules read the lines of a file; the rules
///         <c>braces</c>, <c>brackets</c>, <c>colons</c>, <c>commas</c>, <c>comments</c>, <c>comments-indentation</c>,
///         <c>hyphens</c>, <c>indentation</c>, <c>document-start</c>, <c>document-end</c>, <c>truthy</c>,
///         <c>octal-values</c>, <c>float-values</c>, <c>empty-values</c>, <c>anchors</c>, <c>key-duplicates</c>,
///         <c>key-ordering</c>, and <c>quoted-strings</c> read the tokens and comments of the YAML
///         text, and on a file with a syntax error they check the text before the error. This table matches this version; the authority is
///         <c>RuleCatalog.ImplementedRuleIds</c>. Which of these rules the presets <c>default</c> and <c>relaxed</c>
///         (<c>extends: default</c> and <c>extends: relaxed</c>) enable, and at which level, is the table in
///         <c>DemaConsulting.YamlLint.Configuration</c>.
///     </para>
///     <list type="table">
///         <listheader><term>Rule id</term><description>Options (default) and what is reported</description></listheader>
///         <item><term><c>anchors</c></term><description>Options <c>forbid-undeclared-aliases</c> (boolean, default true), <c>forbid-duplicated-anchors</c> (boolean, default false), and <c>forbid-unused-anchors</c> (boolean, default false). An alias whose anchor is not declared before it in its document, an anchor whose name an earlier anchor of the document has, and an anchor that no alias uses.</description></item>
///         <item><term><c>key-duplicates</c></term><description>Option <c>forbid-duplicated-merge-keys</c> (boolean, default false). A key, compared by its decoded value, that a block or flow mapping has more than once; with the option, also a merge key <c>&lt;&lt;</c> that it has more than once. The rule is report-only and has no fix.</description></item>
///         <item><term><c>key-ordering</c></term><description>Option <c>ignored-keys</c> (list of text, each a regular expression, default empty; a key that a pattern matches anywhere is left out). A key of a mapping that sorts, by Unicode code point, before the last key that was in order.</description></item>
///         <item><term><c>quoted-strings</c></term><description>Options <c>quote-type</c> (text, one of <c>any</c>, <c>single</c>, <c>double</c>, or <c>consistent</c>; default <c>any</c>), <c>required</c> (boolean or the text <c>only-when-needed</c>; default true), <c>extra-required</c> and <c>extra-allowed</c> (lists of text, each a regular expression, default empty; <c>extra-required</c> is not allowed with <c>required: true</c>, and <c>extra-allowed</c> only with <c>only-when-needed</c>), <c>allow-quoted-quotes</c> (boolean, default false), and <c>check-keys</c> (boolean, default false). A string that is not quoted, that is quoted with other quotes than the option allows, or, with <c>only-when-needed</c>, whose quotes are not needed to keep its value.</description></item>
///         <item><term><c>braces</c></term><description>Options <c>forbid</c> (<c>true</c>, <c>false</c>, or <c>non-empty</c>, default false), <c>min-spaces-inside</c> and <c>max-spaces-inside</c> (whole numbers from -1 to 2147483647, default 0), and <c>min-spaces-inside-empty</c> and <c>max-spaces-inside-empty</c> (whole numbers from -1 to 2147483647, default -1, which means that the option for a mapping that is not empty applies); -1 switches a check off. A flow mapping <c>{...}</c> that is forbidden, or has too few or too many spaces inside its braces.</description></item>
///         <item><term><c>brackets</c></term><description>The same options as <c>braces</c>. A flow sequence <c>[...]</c> that is forbidden, or has too few or too many spaces inside its brackets.</description></item>
///         <item><term><c>colons</c></term><description>Options <c>max-spaces-before</c> (whole number from -1 to 2147483647, default 0) and <c>max-spaces-after</c> (whole number from -1 to 2147483647, default 1); -1 switches that check off. Too many spaces before or after the colon of a mapping, or after the question mark of an explicit key.</description></item>
///         <item><term><c>commas</c></term><description>Options <c>max-spaces-before</c> (whole number from -1 to 2147483647, default 0), <c>min-spaces-after</c> (whole number from -1 to 2147483647, default 1), and <c>max-spaces-after</c> (whole number from -1 to 2147483647, default 1); -1 switches that check off. Too many spaces before, or too few or too many after, a comma of a flow collection.</description></item>
///         <item><term><c>comments</c></term><description>Options <c>require-starting-space</c> (boolean, default true), <c>ignore-shebangs</c> (boolean, default true), and <c>min-spaces-from-content</c> (whole number from -1 to 2147483647, default 2; -1 switches that check off). A comment whose number signs are not followed by a space, except a shebang on the first line, and a comment that has too few spaces between it and the content before it on its line.</description></item>
///         <item><term><c>comments-indentation</c></term><description>No options. A comment on a line of its own that is indented neither like the content before it nor like the content after it.</description></item>
///         <item><term><c>document-end</c></term><description>Option <c>present</c> (boolean, default true). With <c>present</c> on, a document that is followed by another document or by the end of the file without the marker <c>...</c>; with it off, every marker <c>...</c>.</description></item>
///         <item><term><c>document-start</c></term><description>Option <c>present</c> (boolean, default true). With <c>present</c> on, a document that does not start with the marker <c>---</c>; with it off, every marker <c>---</c>.</description></item>
///         <item><term><c>hyphens</c></term><description>Option <c>max-spaces-after</c> (whole number from -1 to 2147483647, default 1); -1 switches the check off. Too many spaces after the hyphen of a block sequence entry.</description></item>
///         <item><term><c>indentation</c></term><description>Options <c>spaces</c> (a whole number from 1 to 2147483647, or the word <c>consistent</c>, default <c>consistent</c>, which takes the number from the first nested level of the file), <c>indent-sequences</c> (<c>true</c>, <c>false</c>, <c>whatever</c>, or <c>consistent</c>, default <c>true</c>), and <c>check-multi-line-strings</c> (boolean, default false). A line of a block or flow collection that is not indented like its level, reported as <c>wrong indentation: expected N but found M</c>, or <c>expected at least N</c> when the number of spaces is not known yet; with <c>indent-sequences</c> <c>true</c> a sequence under a key has to be indented, with <c>false</c> it must not be, with <c>whatever</c> either is accepted, and with <c>consistent</c> the first sequence of the file decides; with <c>check-multi-line-strings</c> the continuation lines of scalars that span lines are checked too.</description></item>
///         <item><term><c>line-length</c></term><description>Options <c>max</c> (whole number from 0 to 2147483647, default 80), <c>allow-non-breakable-words</c> (boolean, default true), and <c>allow-non-breakable-inline-mappings</c> (boolean, default false). A line longer than <c>max</c> characters.</description></item>
///         <item><term><c>trailing-spaces</c></term><description>No options. Spaces at the end of a line.</description></item>
///         <item><term><c>new-line-at-end-of-file</c></term><description>No options. A non-empty file that does not end with a line break.</description></item>
///         <item><term><c>new-lines</c></term><description>Option <c>type</c> (text, exactly one of <c>unix</c>, <c>dos</c>, or <c>platform</c>, lower case; default <c>unix</c>). A line break that is not the required kind.</description></item>
///         <item><term><c>empty-lines</c></term><description>Options <c>max</c> (whole number from 0 to 2147483647, default 2), <c>max-start</c> (whole number from 0 to 2147483647, default 0), and <c>max-end</c> (whole number from 0 to 2147483647, default 0). Too many blank lines in a row, at the start, or at the end.</description></item>
///         <item><term><c>truthy</c></term><description>Options <c>allowed-values</c> (list of text, each item one of <c>YES</c>, <c>Yes</c>, <c>yes</c>, <c>NO</c>, <c>No</c>, <c>no</c>, <c>TRUE</c>, <c>True</c>, <c>true</c>, <c>FALSE</c>, <c>False</c>, <c>false</c>, <c>ON</c>, <c>On</c>, <c>on</c>, <c>OFF</c>, <c>Off</c>, <c>off</c>; default <c>true</c> and <c>false</c>) and <c>check-keys</c> (boolean, default true). A plain word that YAML loaders read as a boolean and that is not allowed; only <c>true</c> and <c>false</c> spellings in a document that declares YAML 1.2.</description></item>
///         <item><term><c>octal-values</c></term><description>Options <c>forbid-implicit-octal</c> (boolean, default true) and <c>forbid-explicit-octal</c> (boolean, default true). A plain number that is a zero followed by octal digits, or <c>0o</c> followed by octal digits.</description></item>
///         <item><term><c>float-values</c></term><description>Options <c>require-numeral-before-decimal</c>, <c>forbid-scientific-notation</c>, <c>forbid-nan</c>, and <c>forbid-inf</c> (booleans, all default false). A decimal that starts with the point, a number with an exponent, a value that is not a number, or an infinite value, when its option is on.</description></item>
///         <item><term><c>empty-values</c></term><description>Options <c>forbid-in-block-mappings</c>, <c>forbid-in-flow-mappings</c>, and <c>forbid-in-block-sequences</c> (booleans, all default true). A mapping value or sequence entry that has no content.</description></item>
///     </list>
///     <para>
///         <b>Fixability and safety.</b> <c>RuleCatalog.GetFixability</c> tells how much of what a rule reports the fixer
///         (see <c>DemaConsulting.YamlLint.Fixing</c>) can fix, as a <c>RuleFixability</c>: <c>Full</c> for
///         <c>new-lines</c>, <c>colons</c>, <c>commas</c>, <c>hyphens</c>, <c>comments</c>,
///         <c>comments-indentation</c>, and <c>truthy</c> (7 rules); <c>Partial</c> for 15 rules:
///         <c>trailing-spaces</c> (not the spaces of a text line of a block scalar, which are data),
///         <c>empty-lines</c> (not the blank lines that are part of a block scalar or of a multi-line scalar),
///         <c>new-line-at-end-of-file</c> (not the final line break of a block scalar that ends the file and keeps or
///         clips its line break), <c>document-start</c> and <c>document-end</c> (not a
///         marker that separates documents), <c>braces</c> and <c>brackets</c> (not a forbidden collection),
///         <c>indentation</c> (not the lines of a block scalar that differ in indentation), <c>line-length</c> (not an
///         alias, an anchor, a tag, or a directive), <c>octal-values</c>, <c>float-values</c>, <c>empty-values</c>,
///         <c>key-ordering</c>, <c>quoted-strings</c>, and <c>anchors</c> (not the cases in which
///         loaders disagree or the value would change); and <c>None</c> for <c>key-duplicates</c>, which is
///         report-only: no fix of a repeated key keeps the data, so it is never fixed, not even on request. Only YAML
///         that does not parse is never fixed either. <c>RuleCatalog.GetFixSafety</c> tells, as a <c>FixSafety</c>,
///         whether the fixes of a rule are applied by default: the fixes of 18 rules are <c>Safe</c>, because they
///         change formatting only and keep the loaded data identical under YAML 1.1 and YAML 1.2, and the fixes of
///         <c>truthy</c>, <c>octal-values</c>, <c>float-values</c>, and <c>key-ordering</c> are <c>Unsafe</c>, because
///         they change how a value is written or the order of keys; they are applied only when the caller sets
///         <c>FixOptions.UnsafeFixes</c>. Until then <c>LintProblem.UnsafeFixable</c> is set for their problems.
///         The help card of each rule says the same as <c>Fixable: yes</c>, <c>partial</c>, <c>unsafe</c>, or <c>no</c>.
///     </para>
///     <para>
///         <b>Valid option values.</b> Every option of an implemented rule is checked when settings are loaded or when
///         the rule is created: a whole number must be an <c>OptionValue.Integer</c> (in a configuration file an
///         unquoted number; a quoted number is text) inside the range above, so a negative number (below -1 for the spacing options of <c>braces</c>, <c>brackets</c>, <c>colons</c>, <c>commas</c>, <c>comments</c>, and <c>hyphens</c>, where -1 switches a check off), a fraction, or text
///         is an error such as <c>option "max" must be a whole number at least 0</c>; a boolean must be an
///         <c>OptionValue.Boolean</c> (an unquoted <c>true</c> or <c>false</c> in a file; the option <c>forbid</c> of
///         <c>braces</c> and <c>brackets</c> also accepts the text <c>non-empty</c>, and the option <c>required</c> of
///         <c>quoted-strings</c> the text <c>only-when-needed</c>); a list must be an <c>OptionValue.List</c> of text,
///         whose items are among the accepted words (<c>truthy: allowed-values</c>) or, for <c>ignored-keys</c>,
///         <c>extra-required</c>, and <c>extra-allowed</c>, are regular expressions (.NET syntax, searched anywhere in
///         the text; an entry that is not a valid expression is an error); a choice must be one of the
///         listed words, compared case-sensitively (<c>option "type" must be one of: unix, dos, platform</c>); and the
///         name of an option is case-sensitive, an unknown name is an error that lists the allowed names, and a rule
///         without options rejects every option. The option <c>spaces</c> of <c>indentation</c> is a whole number from 1 or the word <c>consistent</c>, and <c>indent-sequences</c> is a boolean or one of the words <c>whatever</c> and <c>consistent</c> (<c>option "spaces" must be a whole number of at least 1 or consistent</c>). Two options that cannot be used together are an error too (<c>quoted-strings</c>
///         with <c>extra-required</c> and <c>required: true</c>).
///     </para>
///     <para>
///         Besides these, the pseudo-rule <c>syntax</c> reports YAML that does not parse, with the reason that the YAML
///         parser gives (<c>syntax error: while parsing a block mapping, did not find expected key</c>). It is not in
///         the catalog, is always on, and is not configurable.
///     </para>
///     <para>
///         <b>Option values.</b> An option is a name and an <c>OptionValue</c>, which has a <c>Kind</c> (<c>OptionKind.Boolean</c>,
///         <c>Integer</c>, <c>Text</c>, or <c>List</c> of text). Create one with <c>OptionValue.Boolean</c>,
///         <c>Integer</c>, <c>Text</c>, or <c>List</c>, and read one with <c>TryGetBoolean</c>, <c>TryGetInteger</c>,
///         <c>TryGetText</c>, or <c>TryGetList</c>, which return <see langword="false"/> when the kind differs. Values
///         loaded from a file also carry the 1-based <c>Line</c> and <c>Column</c> where they were written;
///         <c>WithPosition</c> sets them. Equality compares kind and content, not position. You pass options to
///         <c>RuleSettings.Enable(level, ("name", value), ...)</c>. Only explicitly set options are stored; the rule
///         applies its own default to every other option.
///     </para>
///     <para>
///         <b>When options are wrong.</b> A configuration file with an unknown option, a value of the wrong kind, or a
///         value out of range for an implemented rule is reported by <c>SettingsLoader</c> as a diagnostic with the
///         position of the value. Settings built in code are not checked when you build them: the invalid option is
///         reported when you lint, as one <c>ArgumentException</c> from <c>YamlLinter.LintText</c> or
///         <c>YamlLinter.LintFilesAsync</c> that lists every problem. The options of a rule that is not implemented are
///         accepted without any check.
///     </para>
///     <para>
///         <b>Key rules.</b> All members are static or immutable and safe to use from many threads at once; nothing
///         here performs I/O.
///     </para>
/// </remarks>
/// <example>
///     Check which rules are available and enable one with options, in code. Pass the settings to
///     <c>YamlLinter</c> (see <c>DemaConsulting.YamlLint.Linting</c>).
///     <code language="csharp">
/// using System;
/// using DemaConsulting.YamlLint.Configuration;
/// using DemaConsulting.YamlLint.Linting;
/// using DemaConsulting.YamlLint.Rules;
///
/// Console.WriteLine("Checked now: " + string.Join(", ", RuleCatalog.ImplementedRuleIds));
///
/// // Start from the defaults and make line-length a warning at 100 characters, and allow two blank lines at the end
/// YamlLintSettings settings = YamlLintSettings.Default
///     .WithRule("line-length", RuleSettings.Enable(RuleLevel.Warning, ("max", OptionValue.Integer(100))))
///     .WithRule("empty-lines", RuleSettings.Enable(RuleLevel.Error, ("max-end", OptionValue.Integer(2))));
///
/// // An option of the wrong kind is reported when linting
/// try
/// {
///     YamlLinter.LintText(
///         "a: b\n",
///         "a.yaml",
///         settings.WithRule("line-length", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Text("long")))));
/// }
/// catch (ArgumentException exception)
/// {
///     Console.WriteLine(exception.Message);
/// }
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
