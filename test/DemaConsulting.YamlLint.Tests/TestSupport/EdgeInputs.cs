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

namespace DemaConsulting.YamlLint.Tests.TestSupport;

/// <summary>
///     Texts that are hard for a YAML reader: the tricky and the malformed, built the same way every run, for the
///     tests that check that nothing ever throws.
/// </summary>
/// <remarks>
///     The texts are of three kinds: a list of edge cases written out (the ones that crashed or confused a reader
///     before, the constructs of the YAML test suite that readers disagree on, and unusual characters and line
///     breaks), every prefix of a document that uses many features, and that document with one extra character
///     inserted at every position. Nothing is random, so a failure is reproducible from the text alone.
/// </remarks>
internal static class EdgeInputs
{
    /// <summary>
    ///     A document that uses many features of YAML, whose prefixes and mutations are the generated inputs.
    /// </summary>
    private static readonly string Sample =
        "%YAML 1.1\n--- &anchor !!map\nkey: [a, 'b', \"c\\n\"]  # comment\nother: {x: 1, y: *anchor}\n" +
        "list:\n  - |+\n    literal\n\n  - >-\n    folded\n  - ? complex\n    : value\n...\n---\n!<tag:x,2000:t> text\n";

    /// <summary>
    ///     The characters that are inserted at every position of the sample.
    /// </summary>
    private const string Inserted = "[]{}:,!&*|>'\"%@`#\t -?\r\n\0\u00e9\ud83d\ude00";

    /// <summary>
    ///     Gets the edge cases that are written out.
    /// </summary>
    public static IReadOnlyList<string> Written { get; } = BuildWritten();

    /// <summary>
    ///     Gets the written edge cases, every prefix of the sample, and the sample with one character inserted at
    ///     every position.
    /// </summary>
    public static IReadOnlyList<string> All { get; } = BuildAll();

    /// <summary>
    ///     Gets the settings under which the texts are linted and fixed: every implemented rule enabled with its
    ///     default options, so that every rule meets every text.
    /// </summary>
    public static YamlLintSettings AllRules { get; } = RuleCatalog.ImplementedRuleIds.Aggregate(
        new YamlLintSettings(),
        (settings, id) => settings.WithRule(id, RuleSettings.Enable()));

    /// <summary>
    ///     Builds the written edge cases.
    /// </summary>
    /// <returns>The texts.</returns>
    private static List<string> BuildWritten()
    {
        var texts = new List<string>
        {
            // Nothing and almost nothing
            string.Empty, "\n", "\r\n", "\r", "\n\n\n", " ", "\t", " \n", "\t\n", "\0", "\ufeff", "#", "# comment", "#\n",

            // Tags: the verbatim tag that is not a URI crashed the library once
            "- !<!> foo\n- !<$:?> bar\n", "!<!> foo", "!<> x", "!<a b> x", "!<tag:a,2000:b> x", "!! x", "! x", "!x!y z",
            "!e!tag x", "--- !<!> x\n", "%TAG ! !\n--- !<!> x\n", "%TAG !e! tag:\n--- !e!a x\n", "- !!str, xxx\n",

            // Directives and document markers
            "%YAML 1.1\n---\n", "%YAML 1.1#...\n---\n", "%YAML\n---\n", "%YAML 1.1\n%YAML 1.1\n---\n", "%FOO bar\n---\na\n",
            "---", "--- ", "...", "... ", "---\n---\n---\n", "...\n...\n", "a\n...\n%YAML 1.1\n---\nb\n", "%YAML 1.1\na\n",
            "--- a\n--- b\n... c\n", "--- |\n a\n--- >\n b\n",

            // Indicators on their own, and misplaced
            "-", "- ", "-\n-", "?", "? ", ":", ": ", ": a\n: b\n", "- - - -\n", "? ? ? a\n", "- ? - : -\n", "a: b: c\n", "a:b: c\n",
            "- - a\n - b\n", "a:\n- b\n", "a:\n  - b\n c: d\n", "&", "*", "&a", "*a", "&a *a", "- &a\n- *a\n", "&a &b c\n", "*a : b\n",

            // Flow collections
            "[", "]", "{", "}", "[]", "{}", "[a", "{a", "[a,", "{a:", "[a,,b]", "{a: b,, c}", "[a: b]", "[?x]", "[-]", "[- a]",
            "{ ?foo: bar,\n bar: 42\n}\n", "[a, b\n", "{a: [b, {c: d}]}", "[[[[[[[[[[a]]]]]]]]]]", "{{{{a}}}}", "[a]# c\n", "[a, b, c,#c\n]\n",
            "a: [1,\n  2,\n3]\n", "a: [\n  1,\n  2\n  ]\n", "a: {\n}\n", "a: [,]\n", "- [a, b]\n- {c: d}\n", "[\"a\":b]", "{\"a\":b}", "{'a':b}",

            // Scalars
            "\"", "'", "\"a", "'a", "\"a\\", "\"\\q\"", "\"\\x4\"", "\"\\u12\"", "\"\\U0011FFFF\"", "\"\\ud800\"", "'a''b'", "\"a\nb\nc\"",
            "a: \"a\n  b\n c\"\n", "a: 'a\n b'\n", "|", ">", "|-", ">+", "|2", "|-2+", "| x", "a: |\n", "a: |\n \n", "a: |\n    \n  b\n",
            "a: |\n  \n    b\n", "a: |+\n   \n", "- |+\n   \n", "a: >\n\n  b\n\n\n", "a: |\n  b\n c\n", "a: | # comment\n  b\n",
            "a: |1\n  b\n", "a: |9\n  b\n", "a: !!str |\n  b\n", "a: &x |\n  b\n", "a: b #c\n", "a: b#c\n", "a: \"b\"#c\n",
            "a b\n c\nd e\n", "a\n b\n  c\n", "plain\n  multi\n    line\n", "a: very long plain value " + new string('x', 5000) + "\n",
            "a: " + new string('"', 3) + "\n", "a: 010\nb: 0o10\nc: 1_0\nd: 1e3\ne: .inf\nf: .nan\ng: -.INF\nh: 0x1F\ni: 1:30\n",
            "a: yes\nb: No\nc: ON\nd: off\ne: ~\nf: null\ng: Null\nh: true\n", "a: 2001-01-01\nb: 2001-01-01 10:00:00 Z\n",

            // Tabs and unusual white space
            "a:\tb\n", "a\t: b\n", "-\t-\n", "-\t-1\n", "- \t-\n", "?\t-\n", "?\tkey:\n", "? key:\n:\tkey:\n", "- [\n\tfoo,\n foo\n ]\n",
            "- [\n\t\n foo\n ]\n", "a:\n\tb: c\n", "a:\n  b:\n\tc: d\n", "\ta: b\n", "a: b\t\n", "a: b\t#c\n", "a:\t\n", "a: \u00a0b\n",
            "a: b\u2028c\n", "a: b\u2029c\n", "a\u0085b: c\n", "a:\v\n", "a:\f b\n",

            // Line breaks
            "a: b\r\nc: d\r\n", "a: b\rc: d\r", "a: b\r\nc: d\n", "a: b\nc: d\r\n", "a: b\r\n\r\n\r\n", "a: |\r\n  b\r\n  c\r\n", "a: b\r",
            "\r\n\r\n", "a:\r\n  b:\r\n    c\r\n", "# c\r\n# d\r\n",

            // Comments
            "#c\n#c\n", "a: b # c\n# d\n  # e\n", "a:\n  # c\n  b: c\n", "a: # c\nb: c\n", "- # c\n  a\n", "[ # c\n a ]\n", "# yamllint disable-line\na: b\n",
            "# yamllint disable rule:line-length\na: b\n# yamllint enable\n", "# yamllint disable-file\n[\n", "# yamllint disable rule:\na: b\n",

            // Anchors, aliases, merge keys, duplicate keys, explicit keys
            "a: &x 1\nb: *x\nc: *y\n", "a: &x 1\na: &x 2\n", "<<: *x\n", "a: &x {b: 1}\nc:\n  <<: *x\n  <<: *x\n", "? a\n? b\n", "? - a\n  - b\n: - c\n",
            "? |\n  a\n: b\n", "? a\n: b\n? a\n: c\n", "a: 1\na: 2\n", "? [a, b]\n: c\n", "{a: 1, a: 2}\n", "? a\n  b\n: c\n",

            // Unicode
            "a: \ud83d\ude00\n", "\ud83d\ude00: a\n", "&\ud83d\ude00 a\n", "a: \ud83d\n", "a: \ude00\n", "\u00e9: \u00e9\n", "a: \u200b\n", "\ufeff" + "a: b\n",
            "a: \"\\ud83d\\ude00\"\n", "a: 'e\u0301'\n",

            // Deep nesting
            string.Concat(Enumerable.Repeat("[", 300)) + string.Concat(Enumerable.Repeat("]", 300)),
            string.Concat(Enumerable.Repeat("[", 300)),
            string.Concat(Enumerable.Repeat("{a: ", 200)) + "b" + string.Concat(Enumerable.Repeat("}", 200)),
            string.Concat(Enumerable.Range(0, 100).Select(i => new string(' ', i * 2) + "a:\n")) + new string(' ', 200) + "b\n",
            string.Concat(Enumerable.Range(0, 100).Select(i => new string(' ', i * 2) + "- \n")),
            string.Concat(Enumerable.Repeat("- ", 200)) + "a\n",

            // Many documents and many lines
            string.Concat(Enumerable.Repeat("---\na: 1\n", 300)),
            string.Concat(Enumerable.Range(0, 2000).Select(i => $"key{i}: value{i}\n")),
            string.Concat(Enumerable.Repeat("\n", 2000)),
        };

        return texts;
    }

    /// <summary>
    ///     Builds every input: the written ones, the prefixes of the sample, and the insertions into the sample.
    /// </summary>
    /// <returns>The distinct texts, in a fixed order.</returns>
    private static List<string> BuildAll()
    {
        var texts = new List<string>(Written);
        for (var length = 0; length <= Sample.Length; length++)
        {
            texts.Add(Sample[..length]);
        }

        for (var position = 0; position <= Sample.Length; position++)
        {
            foreach (var inserted in Inserted)
            {
                texts.Add(Sample.Insert(position, inserted.ToString()));
            }
        }

        return texts.Distinct(StringComparer.Ordinal).ToList();
    }
}
