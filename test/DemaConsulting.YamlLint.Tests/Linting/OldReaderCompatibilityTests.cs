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
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Tests.Linting;

/// <summary>
///     Tests that pin the behavior of the library on text where the reader before SharpYaml (YamlDotNet) and SharpYaml
///     differ, through the public interface: what is accepted, what is a syntax problem, what a fix may change, and
///     where a configuration error is reported.
/// </summary>
/// <remarks>
///     Every expectation was taken from the build before the migration and is kept as it was. The cases are the ones that
///     a formal review of the migration found, and the layouts around them.
/// </remarks>
public class OldReaderCompatibilityTests
{
    /// <summary>
    ///     Lints a text with the default configuration.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The problems.</returns>
    private static IReadOnlyList<LintProblem> Lint(string text) =>
        YamlLinter.LintText(text, "f.yaml", YamlLintSettings.Default).Problems;

    /// <summary>
    ///     Tells whether a text has a syntax problem.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when the linter reports a syntax problem.</returns>
    private static bool HasSyntaxProblem(string text) => Lint(text).Any(p => p.RuleId == "syntax");

    /// <summary>
    ///     Validates that the line separator characters of YAML 1.1 are line breaks, as they were, so text that holds one in
    ///     a plain scalar, a key, a double-quoted scalar, a comment, or a block scalar is a syntax problem.
    /// </summary>
    [Theory]
    [InlineData("a: b\u0085c\n")]
    [InlineData("a: b\u2028c\n")]
    [InlineData("a: b\u2029c\n")]
    [InlineData("a\u0085b: c\n")]
    [InlineData("a: \"b\u0085c\"\n")]
    [InlineData("a: b # x\u0085y\n")]
    [InlineData("a: |\n  x\u0085y\n")]
    [InlineData("a: [b\u2028c]\n")]
    public void YamlLinter_LintText_LineSeparatorCharacterInsideAScalar_IsASyntaxProblem(string text) =>
        Assert.True(HasSyntaxProblem(text));

    /// <summary>
    ///     Validates the places where a line separator character does not make a problem: a single-quoted scalar and the
    ///     end of a line.
    /// </summary>
    [Theory]
    [InlineData("a: 'b\u2028 c'\n")]
    [InlineData("a: b\u2028\nc: d\n")]
    public void YamlLinter_LintText_LineSeparatorCharacterAsLineBreak_IsAccepted(string text) =>
        Assert.False(HasSyntaxProblem(text));

    /// <summary>
    ///     Validates that the lines of a configuration are counted with the line separator characters, as they were.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_LineSeparatorCharacter_CountsAsALine()
    {
        // Arrange and act: a configuration with an unknown key after a line that ends in a line separator
        var result = SettingsLoader.Parse("a: b\u2028\nc: d\n", "test.yaml");

        // Assert: the second key is on line 3
        Assert.Equal([1, 3], result.Diagnostics.Select(d => d.Line));
    }

    /// <summary>
    ///     Validates where a configuration that nests deeper than 100 levels is reported: at the end of the scalar, or at the
    ///     start of the collection, that is the first one too deep, as it was.
    /// </summary>
    /// <param name="shape">The shape of the nesting.</param>
    /// <param name="line">The expected line.</param>
    /// <param name="column">The expected column.</param>
    [Theory]
    [InlineData("flow-mapping", 1, 399)]
    [InlineData("flow-sequence-scalar", 1, 102)]
    [InlineData("flow-sequence-collection", 1, 101)]
    [InlineData("block-mapping", 100, 200)]
    [InlineData("block-sequence-scalar", 100, 202)]
    public void SettingsLoader_Parse_NestingBeyondTheLimit_IsReportedWhereTheReaderBeforePutIt(string shape, int line, int column)
    {
        // Arrange: the text of the shape, 101 levels deep
        var text = shape switch
        {
            "flow-mapping" => string.Concat(Enumerable.Repeat("{a: ", 101)) + "1" + new string('}', 101) + "\n",
            "flow-sequence-scalar" => new string('[', 100) + "1" + new string(']', 100) + "\n",
            "flow-sequence-collection" => new string('[', 101) + new string(']', 101) + "\n",
            "block-mapping" => string.Concat(Enumerable.Range(0, 101).Select(i => new string(' ', 2 * i) + "a:\n")) + new string(' ', 202) + "b: 1\n",
            _ => string.Concat(Enumerable.Range(0, 99).Select(i => new string(' ', 2 * i) + "-\n")) + new string(' ', 198) + "- 1\n",
        };

        // Act
        var diagnostic = Assert.Single(SettingsLoader.Parse(text, "test.yaml").Diagnostics);

        // Assert: the depth error is at the place of the reader before SharpYaml
        Assert.Contains("maximum depth", diagnostic.Message);
        Assert.Equal((line, column), (diagnostic.Line, diagnostic.Column));
    }

    /// <summary>
    ///     Validates that a block scalar that ends the text in white space without a line break is not given the line break
    ///     that the new-line-at-end-of-file fix would add, because the fix would change the value.
    /// </summary>
    [Theory]
    [InlineData("foo: |\n  x\n   ")]
    [InlineData("a: >\n  text\n   ")]
    [InlineData("a: |+\n  text\n   ")]
    [InlineData("a: |2\n  x\n   ")]
    [InlineData("k:\n  a: |\n    x\n     ")]
    public void YamlLinter_LintText_BlockScalarEndingInWhiteSpace_EndOfFileFixIsNotOffered(string text)
    {
        // Arrange and act: lint it, and fix it
        var finding = Assert.Single(Lint(text), p => p.RuleId == "new-line-at-end-of-file");
        var fixedFile = YamlFixer.FixText(text, "f.yaml", YamlLintSettings.Default, new FixOptions { UnsafeFixes = true });

        // Assert: the finding has no fix, and none is applied
        Assert.False(finding.Fixable);
        Assert.DoesNotContain(fixedFile.AppliedFixes, a => a.RuleId == "new-line-at-end-of-file");
    }

    /// <summary>
    ///     Validates that the fix is offered where a last line of spaces does not go beyond the indentation of the block
    ///     scalar, or the scalar has no line with text: the readers before SharpYaml did not take such a line as part of the
    ///     scalar.
    /// </summary>
    [Theory]
    [InlineData("- |+\n   ")]
    [InlineData("a: |\n ")]
    [InlineData("a: |+\n  text\n  ")]
    [InlineData("%YAML 1.1\n---\nlist:\n  - |+\n    ")]
    [InlineData("%YAML 1.1\n---\nlist:\n  - |+\n    literal\n\n  ")]
    [InlineData("%YAML 1.1\n---\nlist:\n  - |+\n    literal\n\n    ")]
    public void YamlLinter_LintText_BlockScalarWithoutDeepSpacesAtTheEnd_EndOfFileFixIsOffered(string text) =>
        Assert.True(Assert.Single(Lint(text), p => p.RuleId == "new-line-at-end-of-file").Fixable);

    /// <summary>
    ///     Validates that the fix is still offered where the value does not change: a plain value.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_PlainValueWithoutLineBreakAtTheEnd_EndOfFileFixIsOffered() =>
        Assert.True(Assert.Single(Lint("a: b"), p => p.RuleId == "new-line-at-end-of-file").Fixable);

    /// <summary>
    ///     Validates where the error for a second document that is empty is reported: at the end of the next token, as it
    ///     was, which is one column on for the end of the text and three columns on for a document marker.
    /// </summary>
    [Theory]
    [InlineData("rules: {}\n---\n", 3, 2)]
    [InlineData("rules: {}\n---\n---\n", 3, 4)]
    [InlineData("rules: {}\n---\n# c\n", 4, 2)]
    [InlineData("rules: {}\n--- # c\n---\n", 3, 4)]
    [InlineData("rules: {}\n---   \n", 3, 2)]
    [InlineData("rules: {}\n---", 3, 2)]
    [InlineData("rules: {}\n---\n...\n", 3, 4)]
    [InlineData("---\n---\n", 3, 2)]
    [InlineData("rules: {}\n---\nrules: {}\n", 3, 1)]
    public void SettingsLoader_Parse_SecondDocument_IsReportedWhereTheReaderBeforePutIt(string text, int line, int column)
    {
        // Arrange and act: load a configuration with two documents
        var diagnostic = Assert.Single(SettingsLoader.Parse(text, "test.yaml").Diagnostics, d => d.Message.Contains("single YAML document", StringComparison.Ordinal));

        // Assert: the position
        Assert.Equal((line, column), (diagnostic.Line, diagnostic.Column));
    }

    /// <summary>
    ///     Validates that an alias of an anchor that is not defined is reported at the start of the text, and a document
    ///     that is only an alias with its own words, as they were.
    /// </summary>
    [Theory]
    [InlineData("a: *x\n", 1, 1, "The anchor 'x' does not exists")]
    [InlineData("rules:\n  braces: *x\n", 1, 1, "The anchor 'x' does not exists")]
    [InlineData("a: 1\n---\nb: *x\n", 1, 1, "The anchor 'x' does not exists")]
    [InlineData("*x\n", 1, 1, "A document cannot contain only an alias")]
    public void SettingsLoader_Parse_AliasErrors_AreReportedAtTheStartOfTheText(string text, int line, int column, string message)
    {
        // Arrange and act: load it
        var diagnostic = Assert.Single(SettingsLoader.Parse(text, "test.yaml").Diagnostics, d => d.Message.StartsWith("invalid YAML", StringComparison.Ordinal));

        // Assert: the position and the words
        Assert.Equal((line, column), (diagnostic.Line, diagnostic.Column));
        Assert.EndsWith(message, diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates the words of the error for a double-quoted scalar whose continuation line is not indented, in a
    ///     configuration, as they were.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_DoubleQuotedContinuationNotIndented_UsesTheOldWords()
    {
        // Arrange and act: load it
        var diagnostic = Assert.Single(SettingsLoader.Parse("a: \"x\ny\"\n", "test.yaml").Diagnostics);

        // Assert: the words and the position of the scalar
        Assert.Equal((1, 4), (diagnostic.Line, diagnostic.Column));
        Assert.Contains("While scanning a multi-line double-quoted scalar, found wrong indentation.", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates the layouts that were and are syntax problems: an unindented double-quoted continuation and a comment
    ///     glued to a bracket or a double quote.
    /// </summary>
    [Theory]
    [InlineData("a: \"x\ny\"\n")]
    [InlineData("a: [b]# c\nd: 1\n")]
    [InlineData("a: \"b\"# c\n")]
    [InlineData("a: !a, x\n")]
    public void YamlLinter_LintText_LayoutsThatWereSyntaxProblems_StayThat(string text) =>
        Assert.True(HasSyntaxProblem(text));

    /// <summary>
    ///     Validates which shorthand tags that are followed directly by a comma, a bracket, or a brace were syntax
    ///     problems in a flow collection.
    /// </summary>
    [Theory]
    [InlineData("[!a, x]\n", true)]
    [InlineData("[!!str, x]\n", true)]
    [InlineData("[!a,\t x]\n", true)]
    [InlineData("[!a, ]\n", true)]
    [InlineData("{a: !a}\n", true)]
    [InlineData("{a: !a, b: 1}\n", true)]
    [InlineData("[!a:b, x]\n", true)]
    [InlineData("[!a, !b, x]\n", true)]
    [InlineData("[!a, #c\n x]\n", true)]
    [InlineData("[!a]\n", true)]
    [InlineData("[[!a], x]\n", true)]
    [InlineData("[!a,x]\n", false)]
    [InlineData("[!a,\n x]\n", false)]
    [InlineData("[!a,]\n", false)]
    [InlineData("[!a ]\n", false)]
    [InlineData("[!a , x]\n", false)]
    [InlineData("{a: !a,\n b: 1}\n", false)]
    [InlineData("{a: !a,b: 1}\n", false)]
    [InlineData("[!<tag:x>, 1]\n", false)]
    [InlineData("[!a: 1]\n", false)]
    [InlineData("{!a: 1}\n", false)]
    [InlineData("[&a, x]\n", false)]
    [InlineData("{a: &a}\n", false)]
    public void YamlLinter_LintText_TagFollowedByPunctuationInFlow_IsASyntaxProblemAsBefore(string text, bool problem) =>
        Assert.Equal(problem, HasSyntaxProblem(text));

    /// <summary>
    ///     Validates that a tag with an exclamation mark, a bracket, or a comma in it, a comma at its end, and a tag that
    ///     is only two exclamation marks are syntax problems, because YAML 1.2 does not allow these characters in a
    ///     shorthand tag (the production ns-tag-char excludes the flow indicators and the exclamation mark), where the
    ///     readers of YAML 1.1 accepted some of them.
    /// </summary>
    [Theory]
    [InlineData("a: !!m,ap x\n")]
    [InlineData("a: !a[ x\n")]
    [InlineData("a: !a] x\n")]
    [InlineData("a: !!m!ap x\n")]
    [InlineData("a: !!map! x\n")]
    [InlineData("a: !!!map x\n")]
    [InlineData("a: !!,map x\n")]
    [InlineData("a: !! x\n")]
    [InlineData("--- &anchor !!m,ap\nkey: value\n")]
    [InlineData("- !a,b x\n")]
    [InlineData("a: !a, x\n")]
    [InlineData("a: !!map, x\n")]
    public void YamlLinter_LintText_TagCharactersOfYaml11_AreSyntaxProblems(string text) =>
        Assert.True(HasSyntaxProblem(text));
    /// <summary>
    ///     Validates that a fix that would put a tag against a comma, a bracket, or a brace is refused, because the
    ///     result would not read the same.
    /// </summary>
    [Theory]
    [InlineData("[!a ]\n", "brackets")]
    [InlineData("[!a , x]\n", "commas")]
    [InlineData("{a: !!str }\n", "braces")]
    public void YamlFixer_FixText_FixThatMakesATagTouchPunctuation_IsRefused(string text, string rule)
    {
        // Arrange and act: fix it
        var fixedFile = YamlFixer.FixText(text, "f.yaml", YamlLintSettings.Default, new FixOptions { UnsafeFixes = true });

        // Assert: the fix of the rule is refused and not applied
        Assert.Contains(fixedFile.RefusedFixes, r => r.RuleId == rule);
        Assert.DoesNotContain(fixedFile.AppliedFixes, a => a.RuleId == rule);
    }

    /// <summary>
    ///     Validates that a plain scalar of a flow collection that continues on a line that is not indented more than the
    ///     block collection is a syntax problem, as a plain scalar that starts on that line is.
    /// </summary>
    [Theory]
    [InlineData("k: [foo\nbar, 2]\n", true)]
    [InlineData("k: [foo\n bar, 2]\n", false)]
    [InlineData("k: [a, foo\nbar\nbaz, 2]\n", true)]
    [InlineData("k: {a: foo\nbar, b: 2}\n", true)]
    [InlineData("a:\n  k: [foo\n  bar]\n", true)]
    [InlineData("a:\n  k: [foo\n   bar]\n", false)]
    [InlineData("- k: [foo\n  bar]\n", true)]
    [InlineData("- k: [foo\n   bar]\n", false)]
    [InlineData("k: [foo\n\n bar]\n", false)]
    [InlineData("k: [\n  [foo\nbar]]\n", true)]
    public void YamlLinter_LintText_PlainContinuationInFlowNotIndented_IsASyntaxProblem(string text, bool problem) =>
        Assert.Equal(problem, HasSyntaxProblem(text));

    /// <summary>
    ///     Validates the layouts of real files that YAML 1.2 allows: they report no syntax problem.
    /// </summary>
    [Theory]
    [InlineData("name: ci\non:\n  push:\n    branches: [main]\njobs:\n  b:\n    steps:\n      - run: |\n          if [[ -f x ]]; then echo [a, b]; fi\n          x='y'\n      - name: \"q\"\n        with: {a: [1, 2], b: 'c'}\n")]
    [InlineData("a: [1, 2] # c [x\nb: 'q' # it's\nc: {d: 1} # }\n")]
    [InlineData("k:\n- [a,\n b]\n- [c,\n  d]\n")]
    [InlineData("? [a,\n b]\n: v\n")]
    [InlineData("spec:\n  args: [\n    \"x\",\n    ]\n  other: {\n    a: 1,\n    }\n")]
    public void YamlLinter_LintText_LayoutsOfRealFiles_AreAccepted(string text) =>
        Assert.False(HasSyntaxProblem(text));

    /// <summary>
    ///     Validates the layouts that the readers of YAML 1.1 accept and that are syntax problems, because YAML 1.2 does not
    ///     allow them: a flow collection with its content or its closing indicator at or left of the indentation of the
    ///     block that holds it (the production s-flow-line-prefix requires the lines of a flow collection to be indented
    ///     more than the parent block), a quoted scalar with a continuation line that is not indented (the same
    ///     production), a comment that is not separated from the token before it (the production s-separate-in-line is
    ///     required before a comment), an alias key written <c>*a:</c> (the colon belongs to the name of the alias), and a
    ///     control character (the production c-printable excludes it).
    /// </summary>
    [Theory]
    [InlineData("spec:\n  args: [\n    \"x\",\n  ]\n")]
    [InlineData("a: [\n  1,\n]\n")]
    [InlineData("a: |\n  x [\n  y\nb: [\n  1\n]\n")]
    [InlineData("a: 'it''s\n  fine'\nb: \"say \\\"hi\\\"\n  there\"\nc: [\n  'x',\n  \"y\"\n]\n")]
    [InlineData("a: 'x\ny'\n")]
    [InlineData("a: \"x\n\ty\"\n")]
    [InlineData("a: {b: 1}# c\n")]
    [InlineData("a: 'b'# c\n")]
    [InlineData("a: &x 1\nb: {*x : 2}\nc: [*x ,\n*x]\n")]
    [InlineData("a: b\u0000c\n")]
    [InlineData("a: b\u000bc\n")]
    public void YamlLinter_LintText_LayoutsOfYaml11_AreSyntaxProblems(string text) =>
        Assert.True(HasSyntaxProblem(text));
}
