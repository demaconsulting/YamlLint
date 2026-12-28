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

using System.Text.RegularExpressions;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     The suppressions that <c># yamllint</c> directive comments of a document request: which rules are
///     disabled on which lines, and whether the whole file is disabled.
/// </summary>
/// <remarks>
///     <para>
///         A directive is a comment of the form <c># yamllint disable</c>, <c># yamllint enable</c>,
///         <c># yamllint disable-line</c>, or <c># yamllint disable-file</c>, optionally followed by
///         <c>rule:id</c> items. The spelling is exactly that of yamllint: one space after the number sign
///         and one space between the words and the items. The only exception is <c>disable-file</c>, which
///         yamllint accepts with any amount of white space after the number sign and before the end of the
///         line. Without a rule list the directive applies to all rules; ids that are not
///         rule names are ignored. Directives are recognized only in real comments: the scanner of the YAML
///         library finds the comments, so a <c>#</c> inside a quoted or block scalar is never a directive. When the
///         scanner fails (the text is not well-formed YAML), the comments that were read before the failure
///         still count.
///     </para>
///     <para>
///         Lines end with a line feed or with a carriage return followed by a line feed, as in
///         <see cref="SourceDocument"/>, and the last line needs no terminator. A lone carriage return is not
///         a line ending, so a comment behind one is not on a line of its own and is not a directive.
///     </para>
///     <para>
///         Timing follows yamllint. <c>disable</c> and <c>enable</c> take effect on the line of the comment
///         itself and keep their effect on the following lines; <c>disable</c> adds the rules to the set of
///         disabled rules, and <c>enable</c> removes them (all of them without a rule list). A
///         <c>disable-line</c> in a trailing comment applies to its own line; in a comment on a line of its
///         own it applies to the next line. <c>disable-file</c> counts only when the comment is the whole
///         first line of the file.
///     </para>
///     <para>
///         Instances are immutable after creation and safe for concurrent use. Creation is synchronous and
///         cannot be canceled.
///     </para>
/// </remarks>
internal sealed partial class DirectiveMap
{
    /// <summary>
    ///     The kinds of directive.
    /// </summary>
    private enum DirectiveKind
    {
        /// <summary>The <c>disable</c> directive.</summary>
        Disable,

        /// <summary>The <c>enable</c> directive.</summary>
        Enable,

        /// <summary>The <c>disable-line</c> directive.</summary>
        DisableLine
    }

    /// <summary>
    ///     The rule names that a directive without a rule list applies to.
    /// </summary>
    private static readonly string[] AllRules = [.. RuleCatalog.RuleIds];

    /// <summary>
    ///     The first line of each change of the disabled set, in line order.
    /// </summary>
    private readonly List<int> _changeLines = [];

    /// <summary>
    ///     The set of disabled rules that is in effect from the line at the same index in
    ///     <c>_changeLines</c> on.
    /// </summary>
    private readonly List<HashSet<string>> _changeSets = [];

    /// <summary>
    ///     The rules that are disabled for single lines, by line number.
    /// </summary>
    private readonly Dictionary<int, HashSet<string>> _lineRules = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="DirectiveMap"/> class.
    /// </summary>
    private DirectiveMap()
    {
    }

    /// <summary>
    ///     Gets a value indicating whether a <c># yamllint disable-file</c> comment is the first line of the file.
    /// </summary>
    public bool FileDisabled { get; private set; }

    /// <summary>
    ///     Finds the directives of a document.
    /// </summary>
    /// <param name="document">The document to read the comments of. Must not be <see langword="null"/>.</param>
    /// <returns>The map of suppressions; it has none when the document has no directive.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public static DirectiveMap Create(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var map = new DirectiveMap();

        // The disable-file directive is the whole first line, which is a comment whatever follows
        if (document.Lines.Count > 0 && DisableFilePattern().IsMatch(document.Lines[0].Text))
        {
            map.FileDisabled = true;
            return map;
        }

        var current = new HashSet<string>(StringComparer.Ordinal);
        foreach (var comment in ReadComments(document.Text))
        {
            var directive = ParseComment(document, comment);
            if (directive is not null)
            {
                map.Apply(directive, comment.Line, current);
            }
        }

        return map;
    }

    /// <summary>
    ///     Determines whether a rule is disabled on a line.
    /// </summary>
    /// <param name="ruleId">The rule name.</param>
    /// <param name="line">The 1-based line number.</param>
    /// <returns><see langword="true"/> when a directive suppresses the problems of the rule on the line.</returns>
    public bool IsDisabled(string ruleId, int line)
    {
        if (_lineRules.TryGetValue(line, out var lineRules) && lineRules.Contains(ruleId))
        {
            return true;
        }

        // The set in effect is the one of the last change at or before the line
        var index = _changeLines.BinarySearch(line);
        if (index < 0)
        {
            index = ~index - 1;
        }

        return index >= 0 && _changeSets[index].Contains(ruleId);
    }

    /// <summary>
    ///     The pattern of a directive comment, read from the <c>#</c> to the end of the line.
    /// </summary>
    /// <returns>The pattern; the <c>kind</c> group names the directive and the <c>rules</c> group holds the rule items.</returns>
    [GeneratedRegex(@"^# yamllint (?<kind>disable-line|disable|enable)(?<rules>( rule:\S+)*)\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex DirectivePattern();

    /// <summary>
    ///     The pattern of the first line of a file that disables the whole file, as yamllint matches it.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^#\s*yamllint disable-file\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex DisableFilePattern();

    /// <summary>
    ///     Reads the comments of a text with the YAML scanner, keeping those read before a failure.
    /// </summary>
    /// <remarks>
    ///     The position of a comment counts a line break as the scanner does: a line feed, a carriage return, a
    ///     carriage return followed by a line feed (one break), and the next line, line separator, and paragraph
    ///     separator characters. A lone carriage return therefore starts a line here, which the lines of
    ///     <see cref="SourceDocument"/> do not, and a comment behind one is not found on a line of the document.
    /// </remarks>
    /// <param name="text">The text to scan.</param>
    /// <returns>The comments with their 1-based line and column, in order.</returns>
    private static List<(int Line, int Column)> ReadComments(string text)
    {
        // The text is not well-formed YAML when the scan failed; the syntax checker reports that, and the comments
        // that were read before the failure are still valid directive candidates
        var scan = TokenStream.Scan(text);
        var comments = new List<(int Line, int Column)>();
        var line = 1;
        var column = 1;
        var index = 0;
        foreach (var comment in scan.Comments)
        {
            // Advance the position to the start of the comment
            while (index < comment.Start)
            {
                if (text[index] == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }

                if (text[index] is '\r' or '\n' or '\u0085' or '\u2028' or '\u2029')
                {
                    line++;
                    column = 1;
                }
                else
                {
                    column++;
                }

                index++;
            }

            comments.Add((line, column));
        }

        return comments;
    }

    /// <summary>
    ///     Reads the directive of a comment, if it is one, together with where it stands.
    /// </summary>
    /// <param name="document">The document that holds the comment.</param>
    /// <param name="comment">The position of the comment.</param>
    /// <returns>The directive and whether it is a trailing comment; <see langword="null"/> when the comment is not a directive.</returns>
    private static ParsedDirective? ParseComment(SourceDocument document, (int Line, int Column) comment)
    {
        if (comment.Line < 1 || comment.Line > document.Lines.Count)
        {
            return null;
        }

        // Find the number sign: the scanner column points at it, with a forward search as a fallback for
        // positions that count differently from the characters of the line
        var text = document.Lines[comment.Line - 1].Text;
        var start = Math.Max(0, comment.Column - 1);
        while (start < text.Length && text[start] != '#')
        {
            start++;
        }

        if (start >= text.Length)
        {
            return null;
        }

        var parsed = Parse(text[start..]);
        if (parsed is null)
        {
            return null;
        }

        var inline = text[..start].Any(character => !char.IsWhiteSpace(character));
        return parsed with { Inline = inline };
    }

    /// <summary>
    ///     Reads a directive from the text of a comment.
    /// </summary>
    /// <param name="comment">The text from the number sign to the end of the line.</param>
    /// <returns>The directive; <see langword="null"/> when the text is not a directive.</returns>
    private static ParsedDirective? Parse(string comment)
    {
        var match = DirectivePattern().Match(comment);
        if (!match.Success)
        {
            return null;
        }

        var kind = match.Groups["kind"].Value switch
        {
            "disable-line" => DirectiveKind.DisableLine,
            "disable" => DirectiveKind.Disable,
            _ => DirectiveKind.Enable
        };

        var rules = match.Groups["rules"].Value
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(item => item["rule:".Length..])
            .ToArray();
        return new ParsedDirective(kind, rules, false);
    }

    /// <summary>
    ///     Records the effect of a directive.
    /// </summary>
    /// <param name="directive">The directive.</param>
    /// <param name="line">The line of the comment.</param>
    /// <param name="current">The disabled set in effect; updated by <c>disable</c> and <c>enable</c>.</param>
    private void Apply(ParsedDirective directive, int line, HashSet<string> current)
    {
        var rules = directive.Rules.Count == 0 ? AllRules : directive.Rules;
        switch (directive.Kind)
        {
            case DirectiveKind.Disable:
                current.UnionWith(rules);
                RecordChange(line, current);
                break;

            case DirectiveKind.Enable:
                // Without a rule list the whole set is cleared, which includes names that are not rules
                if (directive.Rules.Count == 0)
                {
                    current.Clear();
                }
                else
                {
                    current.ExceptWith(rules);
                }

                RecordChange(line, current);
                break;

            default:
                // A trailing comment applies to its own line; a comment on a line of its own, to the next
                var target = directive.Inline ? line : line + 1;
                if (!_lineRules.TryGetValue(target, out var set))
                {
                    set = new HashSet<string>(StringComparer.Ordinal);
                    _lineRules[target] = set;
                }

                set.UnionWith(rules);
                break;
        }
    }

    /// <summary>
    ///     Records the disabled set that is in effect from a line on.
    /// </summary>
    /// <param name="line">The first line of the new set.</param>
    /// <param name="current">The set; it is copied.</param>
    private void RecordChange(int line, HashSet<string> current)
    {
        var copy = new HashSet<string>(current, StringComparer.Ordinal);

        // Comments arrive in line order and a line has one comment, so lines are strictly increasing
        _changeLines.Add(line);
        _changeSets.Add(copy);
    }

    /// <summary>
    ///     A directive read from a comment.
    /// </summary>
    /// <param name="Kind">The kind of directive.</param>
    /// <param name="Rules">The rule names that it lists; empty for all rules.</param>
    /// <param name="Inline">Whether the comment trails other content on its line.</param>
    private sealed record ParsedDirective(DirectiveKind Kind, IReadOnlyList<string> Rules, bool Inline);
}
