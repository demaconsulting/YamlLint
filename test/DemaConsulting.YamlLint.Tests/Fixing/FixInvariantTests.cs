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
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;
using SharpYaml;
using SharpYaml.Events;

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Tests that hold for every fix of every rule, run over a collection of documents and a collection of
///     settings: the data does not change, a second run changes nothing, and the fixed text is as clean as the
///     fixes of the rules can make it.
/// </summary>
public class FixInvariantTests
{
    /// <summary>
    ///     Gets the documents; each is a name and the text.
    /// </summary>
    private static Dictionary<string, string> Documents { get; } = new()
    {
        { "empty", string.Empty },
        { "comment-only", "# just a comment" },
        { "blank-lines", "\n\n\n" },
        { "simple-mapping", "a: 1\nb:   2   \nc : 3\n" },
        { "no-final-newline", "a: 1\nb: 2" },
        { "crlf", "a:   1\r\nb: [ x ,y ]\r\n\r\n\r\n\r\nc: 3   \r\n" },
        { "mixed-line-endings", "a: 1\r\nb: 2\nc: 3\r\n" },
        { "sequence-nested", "list:\n  -    a\n  -    b: 1\n       c: 2\n  -   - x\n      - y\n" },
        { "flow-collections", "a: [ 1,2 ,3 ]\nb: { x: 1,y: 2 }\nc: [ ]\nd: { }\ne: [\n  a\n  , b\n]\n" },
        { "comments", "#top\na: 1 #inline\n  # misindented\nb: 2\n   #deep\nc: 3\n# end" },
        { "shebang", "#!/usr/bin/env foo\na: 1\n" },
        { "multi-document", "---\na: 1\n---\nb: 2\n...\n---\nc: 3\n" },
        { "document-start-missing", "# header\na: 1\n" },
        { "directive", "%YAML 1.1\n---\na: 1\n" },
        { "disable-file", "# yamllint disable-file\na:   1   \n" },
        { "disable-line", "a:   1   # yamllint disable-line rule:colons rule:trailing-spaces\nb:   2\n" },
        { "disable-block", "# yamllint disable rule:colons\na:   1\n# yamllint enable rule:colons\nb:   2\n" },
        { "literal-trailing-spaces", "a: |\n  keep   \n  me\nb: 1   \n" },
        { "literal-blank-lines", "a: |\n  x\n\n\n\n  y\nb: 1\n" },
        { "folded-long", "a: >\n  one two three four five six seven eight nine ten eleven twelve thirteen fourteen\nb: 1\n" },
        { "literal-long", "a: |\n  one two three four five six seven eight nine ten eleven twelve thirteen fourteen\nb: 1\n" },
        { "plain-multiline", "a: one two three\n  four five six\n  seven eight nine ten eleven twelve thirteen fourteen fifteen\nb: 1\n" },
        { "double-quoted-multiline", "a: \"one two three\n  four five six \\\n  seven eight nine\"\nb: 1\n" },
        { "single-quoted-long", "a: 'it''s one two three four five six seven eight nine ten eleven twelve thirteen'\n" },
        { "escaped-space-long", "a: \"one\\ two three four five six seven eight nine ten eleven twelve thirteen\"\n" },
        { "long-key", "a very long key that goes on and on and on and on and on and on: value\n" },
        { "long-word", "key: abcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuvwxyz\n" },
        { "long-number-like", "key: 12345678901234567890123456789012345678901234567890123456789012345678901234567890\n" },
        { "long-comment", "# one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen\na: 1\n" },
        { "long-comment-list", "# - one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen\na: 1\n" },
        { "long-comment-paragraph", "# one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen\n# sixteen seventeen\n#\n# a second paragraph\na: 1\n" },
        { "long-inline-comment", "a: 1 # one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen\n" },
        { "long-sequence-item", "- one two three four five six seven eight nine ten eleven twelve thirteen fourteen\n- b\n" },
        { "long-flow", "a: [alpha, beta, gamma, delta, epsilon, zeta, eta, theta, iota, kappa, lambda, mu]\n" },
        { "uses-sha", "steps:\n  - uses: actions/checkout@0123456789abcdef0123456789abcdef01234567  # v4.1.1 pinned by its commit\n" },
        { "folded-run", "a: >\n  one two three four five six seven eight nine ten eleven twelve thirteen fourteen\n  fifteen\n\n    more indented line\n  end\n" },
        { "quoted-with-lf", "a: \"one two three four five six seven eight nine ten eleven twelve\\nthirteen fourteen\\n\"\n" },
        { "long-flow-nested", "a: {x: [alpha, beta, gamma, delta], y: {p: epsilon, q: zeta, r: eta, s: theta, t: iota}}\n" },
        { "long-anchor", "a: &anchor one two three four five six seven eight nine ten eleven twelve thirteen fourteen\nb: *anchor\n" },
        { "long-tag", "a: !!str one two three four five six seven eight nine ten eleven twelve thirteen fourteen\n" },
        { "explicit-key", "?   a\n:   b\n?   - x\n    - y\n:   c\n" },
        { "aliases", "base: &b {x:  1}\nuse:   *b\nother : *b\n" },
        { "tabs", "a:\t1\nb: 2\t\n" },
        { "unicode", "a: \"héllo wörld one two three four five six seven eight nine ten eleven twelve\"\nb: 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀 😀\n" },
        { "syntax-error", "a: [1, 2\nb:   3   \n" },
        { "syntax-error-mapping", "a: 1\n  b: 2   \n" },
        { "empty-values", "a:\nb:   \nc: ~\n" },
        { "block-scalar-end", "a: |\n  text\n" },
        { "block-scalar-no-newline", "a: |\n  text" },
        { "indentation-indicator", "a: |2\n    two more\n  base\n" },
        { "key-quoted-spaces", "\"a  b\":   1\n'c':    2\n" },
        { "document-markers-in-text", "a: |\n  ---\n  ...\nb: 1\n" },
        { "trailing-whitespace-formfeed", "a: 1\u000c\nb: 2 \u000c\n" },
        { "very-nested", "a:\n  b:\n    c:\n      d:\n        e:    one two three four five six seven eight nine ten eleven twelve\n" },
        { "comment-between-items", "- a\n# c1\n  # c2\n- b\n" },
        { "comment-after-literal", "a: |\n  x\n   # not a comment\n# real\nb: 1\n" },
        { "seq-in-map-compact", "a:\n- x\n- y\nb:    [  ]\n" },
        { "flow-multiline-comment", "a: [\n  x, # one\n  y   # two\n]\n" },
        { "key-with-colon-in-flow", "a: {b:c, d: e}\n" },
        { "yaml-merge", "base: &b\n  x:   1\nuse:\n  <<:   *b\n  y: 2\n" },
        { "null-bytes-free-binary", "a: !!binary |\n  R0lGODlhDAAMAIQAAP//9/X17unp5WZmZgAAAOfn515eXvPz7Y6OjuDg4J+fn5OTk6enp56enmleECcgggoBADs=\n" },
        { "top-level-scalar-long", "one two three four five six seven eight nine ten eleven twelve thirteen fourteen\n" },
        { "top-level-flow", "[ a, b ]\n" },
        { "literal-keep-trailing-blanks", "a: |+\n  x\n\n\n\nb: 1\n" },
        { "folded-blank-lines", "a: >\n  x\n\n\n\n  y\nb: 1\n" },
        { "literal-leading-blanks", "a: |\n\n\n\n  x\n" },
        { "literal-at-eof-no-newline", "a: |\n  x" },
        { "folded-at-eof", "a: >\n  x\n  y" },
        { "keep-at-eof-no-newline", "a: |+\n  x" },
        { "literal-header-spaces", "a: |  \n  x\n" },
        { "literal-whitespace-only-lines", "a: |\n  x\n  \n   \n  y\n" },
        { "folded-trailing-spaces", "a: >\n  one  \n  two\nb: 1\n" },
        { "plain-multiline-blank-lines", "a: x\n\n\n\n  y\n" },
        { "quoted-multiline-escaped-tab", "a: \"x\\\t\n  y\"\n" }
    };

    /// <summary>
    ///     Gets the settings; each is a name and the settings.
    /// </summary>
    private static Dictionary<string, YamlLintSettings> SettingsSets { get; } = new()
    {
        { "default", YamlLintSettings.Default },
        { "relaxed", YamlLintSettings.Relaxed },
        { "default-with-document-end", YamlLintSettings.Default.WithRule("document-end", RuleSettings.Enable()) },
        { "narrow-lines-no-words", Narrow(30, false) },
        { "narrow-lines-words", Narrow(30, true) },
        { "tight-spacing", Tight() },
        { "forbid-markers", YamlLintSettings.Default
            .WithRule("document-start", RuleSettings.Enable(RuleLevel.Error, ("present", OptionValue.Boolean(false))))
            .WithRule("document-end", RuleSettings.Enable(RuleLevel.Error, ("present", OptionValue.Boolean(false)))) },
        { "crlf", YamlLintSettings.Default.WithRule("new-lines", RuleSettings.Enable(RuleLevel.Error, ("type", OptionValue.Text("dos")))) }
    };

    /// <summary>
    ///     Creates settings with a narrow line limit.
    /// </summary>
    /// <param name="max">The limit.</param>
    /// <param name="words">Whether non-breakable words are accepted.</param>
    /// <returns>The settings.</returns>
    private static YamlLintSettings Narrow(int max, bool words) =>
        YamlLintSettings.Default.WithRule(
            "line-length",
            RuleSettings.Enable(
                RuleLevel.Error,
                ("max", OptionValue.Integer(max)),
                ("allow-non-breakable-words", OptionValue.Boolean(words))));

    /// <summary>
    ///     Creates settings with demanding spacing options.
    /// </summary>
    /// <returns>The settings.</returns>
    private static YamlLintSettings Tight() =>
        YamlLintSettings.Default
            .WithRule("braces", RuleSettings.Enable(RuleLevel.Error, ("min-spaces-inside", OptionValue.Integer(1)), ("max-spaces-inside", OptionValue.Integer(1))))
            .WithRule("brackets", RuleSettings.Enable(RuleLevel.Error, ("min-spaces-inside", OptionValue.Integer(1)), ("max-spaces-inside", OptionValue.Integer(1))))
            .WithRule("commas", RuleSettings.Enable(RuleLevel.Error, ("min-spaces-after", OptionValue.Integer(2)), ("max-spaces-after", OptionValue.Integer(2))))
            .WithRule("colons", RuleSettings.Enable(RuleLevel.Error, ("max-spaces-before", OptionValue.Integer(0)), ("max-spaces-after", OptionValue.Integer(1))))
            .WithRule("hyphens", RuleSettings.Enable(RuleLevel.Error, ("max-spaces-after", OptionValue.Integer(1))))
            .WithRule("comments", RuleSettings.Enable(RuleLevel.Error, ("min-spaces-from-content", OptionValue.Integer(3))))
            .WithRule("empty-lines", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(1)), ("max-start", OptionValue.Integer(0)), ("max-end", OptionValue.Integer(0))));

    /// <summary>
    ///     Reads the styles of the scalars of a text in document order.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The styles; <see langword="null"/> when the text does not parse.</returns>
    private static List<ScalarStyle>? Styles(string text)
    {
        try
        {
            using var reader = new StringReader(text);
            var parser = Parser.CreateParser(reader, TokenFailure.MaxNestingDepth);
            var styles = new List<ScalarStyle>();
            while (parser.MoveNext())
            {
                if (parser.Current is Scalar scalar)
                {
                    styles.Add(scalar.Style);
                }
            }

            return styles;
        }
        catch (Exception exception) when (TokenFailure.IsParserFailure(exception))
        {
            return null;
        }
    }

    /// <summary>
    ///     Validates that fixing never changes the loaded data, never throws, and is idempotent.
    /// </summary>
    /// <param name="name">The name of the document.</param>
    /// <param name="settingsName">The name of the settings.</param>
    [Theory]
    [MemberData(nameof(DocumentSettings))]
    public void FixInvariant_FixText_DocumentWithSettings_KeepsDataAndIsIdempotent(string name, string settingsName)
    {
        // Arrange: a document and settings, named so that a failure says which pair broke
        var text = Documents[name];
        var settings = SettingsSets[settingsName];

        // Act: fix with the shared checks (data unchanged, a second run changes nothing)
        var fixedFile = FixSupport.FixChecked(text, settings);

        // Assert: a document that does not parse is returned as it was
        if (name.StartsWith("syntax-error", StringComparison.Ordinal))
        {
            Assert.Equal(text, fixedFile.FixedText);
        }

        // Assert: the style of every scalar is as it was, so that no fix rewrites a block scalar as another kind
        var stylesBefore = Styles(text);
        if (stylesBefore is not null)
        {
            Assert.Equal(stylesBefore, Styles(fixedFile.FixedText));
        }

        // Assert: every problem that remains is either unfixable or a fix that was refused
        var unexplained = fixedFile.RemainingProblems.Count(problem =>
            problem.Fixable
            && !fixedFile.RefusedFixes.Any(refused => refused.RuleId == problem.RuleId && refused.Line == problem.Line));
        Assert.True(
            unexplained == 0 || fixedFile.ReachedPassLimit,
            $"{unexplained} fixable problems remain without a refusal in '{name}' with '{settingsName}':\n{string.Join("\n", fixedFile.RemainingProblems.Select(p => $"{p.Line}:{p.Column} {p.RuleId} {p.Message} fixable={p.Fixable}"))}\n--- text:\n{fixedFile.FixedText}");
    }

    /// <summary>
    ///     Gets every combination of a document and a set of settings, by name.
    /// </summary>
    public static TheoryData<string, string> DocumentSettings
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var document in Documents.Keys)
            {
                foreach (var settings in SettingsSets.Keys)
                {
                    data.Add(document, settings);
                }
            }

            return data;
        }
    }
}
