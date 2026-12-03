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
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="KeyDuplicatesRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. Directive comments are applied by
///     the linting engine, not by the rule; the engine tests cover them.
/// </remarks>
public class KeyDuplicatesRuleTests
{
    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        KeyDuplicatesRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Creates the rule with or without the option <c>forbid-duplicated-merge-keys</c>.
    /// </summary>
    /// <param name="forbidMergeKeys">The value of the option, or <see langword="null"/> for the default.</param>
    /// <returns>The rule.</returns>
    private static ILintRule CreateRule(bool? forbidMergeKeys = null) =>
        (forbidMergeKeys is null
            ? Create()
            : Create(("forbid-duplicated-merge-keys", OptionValue.Boolean(forbidMergeKeys.Value)))).Rule!;

    /// <summary>
    ///     Checks a text with the rule.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="forbidMergeKeys">The value of the option, or <see langword="null"/> for the default.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, bool? forbidMergeKeys = null) =>
        [.. CreateRule(forbidMergeKeys).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Builds the finding of the rule for a repeated key.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="column">The column.</param>
    /// <param name="key">The key.</param>
    /// <returns>The finding.</returns>
    private static RuleFinding Repeated(int line, int column, string key) =>
        new(line, column, $"duplication of key \"{key}\" in mapping");

    /// <summary>
    ///     Validates that a key that a mapping repeats is reported at the repeated key.
    /// </summary>
    [Theory]
    [InlineData("a: 1\na: 2\n", 2, 1, "a")]
    [InlineData("{a: 1, a: 2}\n", 1, 8, "a")]
    [InlineData("a:\n  b: 1\n  b: 2\n", 3, 3, "b")]
    [InlineData("- a: 1\n  a: 2\n", 2, 3, "a")]
    [InlineData("a: 1\n\"a\": 2\n", 2, 1, "a")]
    [InlineData("a: 1\n'a': 2\n", 2, 1, "a")]
    [InlineData("a: 1\n? a\n: 2\n", 2, 3, "a")]
    [InlineData("? >-\n  a\n: 1\na: 2\n", 4, 1, "a")]
    [InlineData("1: x\n01: y\n'1': z\n", 3, 1, "1")]
    [InlineData("\U0001F600 a: 1\n\U0001F600 a: 2\n", 2, 1, "\U0001F600 a")]
    [InlineData("a: \"x # y\"\na: 1\n", 2, 1, "a")]
    [InlineData("a: 1\n\n# c\na: 2 # d\n", 4, 1, "a")]
    [InlineData("%YAML 1.1\n---\na: 1\na: 2\n", 4, 1, "a")]
    public void KeyDuplicatesRule_Check_RepeatedKey_ReportsAtTheRepeatedKey(string text, int line, int column, string key)
    {
        // Arrange: a text in which a mapping repeats a key

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at the second occurrence of the key
        Assert.Equal([Repeated(line, column, key)], findings);
    }

    /// <summary>
    ///     Validates that every repeat of a key is reported, not only the first.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Check_KeyThreeTimes_ReportsEachRepeat()
    {
        // Arrange: a key that occurs three times, with another key in between
        var text = Yaml.Lines("a: 1", "b: 2", "a: 3", "a: 4");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the second and the third occurrence are reported
        Assert.Equal([Repeated(3, 1, "a"), Repeated(4, 1, "a")], findings);
    }

    /// <summary>
    ///     Validates that keys that are not the same are not reported.
    /// </summary>
    [Theory]
    [InlineData("a: 1\nb: 2\n")]
    [InlineData("a: 1\nA: 2\n")]
    [InlineData("- a: 1\n- a: 2\n")]
    [InlineData("[a: 1, a: 2]\n")]
    [InlineData("a: 1\n---\na: 2\n")]
    [InlineData("&x a: 1\n&y a: 2\n")]
    [InlineData("!!str a: 1\na: 2\n")]
    [InlineData("a: 1\n!!str a: 2\n")]
    [InlineData("? [a]\n: 1\n? [a]\n: 2\n")]
    [InlineData("a: [1]\nb: [1]\n")]
    [InlineData(": a\n")]
    [InlineData("")]
    [InlineData("# only a comment\n")]
    [InlineData("- a\n- a\n")]
    [InlineData("a\n")]
    public void KeyDuplicatesRule_Check_DifferentKeys_ReportsNothing(string text)
    {
        // Arrange: a text whose keys differ, or are not compared, or are in different mappings, or a text without a mapping

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }


    /// <summary>
    ///     Validates that a repeated merge key is allowed by default.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n<<: *x\n<<: *y\n")]
    [InlineData("{<<: *x, <<: *y}\n")]
    [InlineData("x: &m {a: 1}\ny: &n {b: 2}\nz:\n  <<: *m\n  <<: *n\n")]
    public void KeyDuplicatesRule_Check_RepeatedMergeKeyByDefault_ReportsNothing(string text)
    {
        // Arrange: a mapping with two merge keys, and the rule created without options
        var rule = CreateRule();

        // Act: check with the defaults
        var findings = rule.Check(SourceDocument.Create(text)).ToList();

        // Assert: the merge key is allowed to repeat
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the option <c>forbid-duplicated-merge-keys</c> reports a repeated merge key.
    /// </summary>
    [Theory]
    [InlineData("<<: *x\n<<: *y\n", 2, 1)]
    [InlineData("{<<: *x, <<: *y}\n", 1, 10)]
    [InlineData("\"<<\": 1\n<<: 2\n", 2, 1)]
    public void KeyDuplicatesRule_Check_RepeatedMergeKeyForbidden_ReportsTheRepeat(string text, int line, int column)
    {
        // Arrange: a mapping with two merge keys

        // Act: check with the option on
        var findings = Check(text, forbidMergeKeys: true);

        // Assert: the second merge key is reported
        Assert.Equal([Repeated(line, column, "<<")], findings);
    }

    /// <summary>
    ///     Validates that the option does not report a merge key that appears once per mapping or once in a list.
    /// </summary>
    [Theory]
    [InlineData("a:\n  <<: *x\nb:\n  <<: *y\n")]
    [InlineData("x: &m {a: 1}\nz:\n  <<: [*m, *m]\n")]
    public void KeyDuplicatesRule_Check_MergeKeyOncePerMapping_ReportsNothingWhenForbidden(string text)
    {
        // Arrange: mappings with one merge key each

        // Act: check with the option on
        var findings = Check(text, forbidMergeKeys: true);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the option set to <see langword="false"/> behaves like the default.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Check_RepeatedMergeKeyOptionFalse_ReportsNothing()
    {
        // Arrange: a mapping with two merge keys and the option set to false
        var text = Yaml.Lines("<<: *x", "<<: *y");

        // Act: check
        var findings = Check(text, forbidMergeKeys: false);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that other repeated keys are still reported when merge keys are allowed.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Check_MergeKeysAllowed_StillReportsOtherKeys()
    {
        // Arrange: a mapping that repeats a merge key and an ordinary key
        var text = Yaml.Lines("<<: *x", "a: 1", "<<: *y", "a: 2");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the ordinary key is reported
        Assert.Equal([Repeated(4, 1, "a")], findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same document with both line endings
        var lf = Yaml.Lines("a: 1", "a: 2");
        var crlf = Yaml.LinesCrlf("a: 1", "a: 2");

        // Act: check both
        var lfFindings = Check(lf);
        var crlfFindings = Check(crlf);

        // Assert: the findings are equal
        Assert.Equal([Repeated(2, 1, "a")], lfFindings);
        Assert.Equal(lfFindings, crlfFindings);
    }

    /// <summary>
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a document that ends without a line break
        var text = Yaml.LinesWithoutFinalNewline("a: 1", "a: 2");

        // Act: check
        var findings = Check(text);

        // Assert: the repeat is reported
        Assert.Equal([Repeated(2, 1, "a")], findings);
    }

    /// <summary>
    ///     Validates that the column counts code points, so that an astral character does not shift a finding.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Check_AstralCharacterBeforeKey_ReportsCodePointColumn()
    {
        // Arrange: a flow mapping whose first key is an astral character
        const string text = "{\U0001F600: 1, \U0001F600: 2}\n";

        // Act: check
        var findings = Check(text);

        // Assert: the column of the second key counts the first key as one character
        Assert.Equal([Repeated(1, 8, "\U0001F600")], findings);
    }

    /// <summary>
    ///     Validates that every document of a stream is checked, and that keys of different documents are not
    ///     the same mapping.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Check_SeveralDocuments_ChecksEachOne()
    {
        // Arrange: two documents, each with a repeated key, and a key that repeats across them
        var text = Yaml.Lines("---", "a: 1", "a: 2", "---", "b: 1", "---", "a: 1", "a: 2");

        // Act: check
        var findings = Check(text);

        // Assert: only the repeats inside each document are reported
        Assert.Equal([Repeated(3, 1, "a"), Repeated(8, 1, "a")], findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the text before it.
    /// </summary>
    [Theory]
    [InlineData("a: 1\na: 2\nb: [\n", 2)]
    [InlineData("a: 1\nb: 2\na: 3\nc: 'x\n", 3)]
    [InlineData("a: 1\na: [", 2)]
    public void KeyDuplicatesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError(string text, int line)
    {
        // Arrange: a text whose scanner fails after the repeated key

        // Act: check
        var findings = Check(text);

        // Assert: the repeated key before the error is reported
        Assert.Equal([Repeated(line, 1, "a")], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Check_FailureBeforeContent_ReportsNothing()
    {
        // Arrange: a text that the scanner rejects at the first character
        const string text = "'";

        // Act: check
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the rule has its identifier and is created from no options.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and the descriptor name, and no problem
        Assert.Multiple(
            () => Assert.Empty(creation.Problems),
            () => Assert.Equal("key-duplicates", creation.Rule!.Id),
            () => Assert.Equal("key-duplicates", KeyDuplicatesRule.Descriptor.Id));
    }

    /// <summary>
    ///     Validates that a value of the wrong kind is reported with the option name and no rule is created.
    /// </summary>
    [Theory]
    [InlineData("text")]
    [InlineData("integer")]
    [InlineData("list")]
    public void KeyDuplicatesRule_Create_OptionOfWrongKind_ReportsOptionProblem(string kind)
    {
        // Arrange: a value that is not a boolean
        var value = kind switch
        {
            "text" => OptionValue.Text("true"),
            "integer" => OptionValue.Integer(1),
            _ => OptionValue.List(["true"])
        };

        // Act: create the rule
        var creation = Create(("forbid-duplicated-merge-keys", value));

        // Assert: no rule, and one problem that names the option
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal("forbid-duplicated-merge-keys", problem.OptionName);
        Assert.Contains("must be true or false", problem.Message);
    }

    /// <summary>
    ///     Validates that an unknown option is reported together with an invalid one.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid known one
        // Act: create the rule
        var creation = Create(("other", OptionValue.Boolean(true)), ("forbid-duplicated-merge-keys", OptionValue.Integer(1)));

        // Assert: both are reported by name
        Assert.Null(creation.Rule);
        Assert.Equal(
            ["forbid-duplicated-merge-keys", "other"],
            creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: the rule
        var rule = CreateRule();

        // Act and assert: the call throws before the result is enumerated
        Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
    }

    /// <summary>
    ///     Validates that a fixing run leaves every text with repeated keys as it is, and that the problem stays
    ///     reported and is not marked fixable, with and without the unsafe fixes: no fix deletes data that the
    ///     author may have meant to keep (issue 19).
    /// </summary>
    [Theory]
    [InlineData("a: 1\na: 2\n", false)]
    [InlineData("a: 1\na: 2\n", true)]
    [InlineData("a: 1\nb: 2\na: 3\nb: 4\n", false)]
    [InlineData("a:\n  x: 1\n  y: 2\nb: 0\na: 3\n", true)]
    [InlineData("a: 1\r\na: 2\r\n", false)]
    [InlineData("{a: 1, b: 2, a: 3}\n", true)]
    [InlineData("- a: 1\n  # c\n  a: 2\n", false)]
    [InlineData("a: &x 1\na: 2\nb: *x\n", true)]
    [InlineData("1: x\n\"1\": y\n", false)]
    public void KeyDuplicatesRule_Fix_RepeatedKeys_LeavesTheTextAndTheProblem(string text, bool unsafeFixes)
    {
        // Arrange: mappings with repeated keys, block and flow, nested and in sequences; only this rule is enabled
        var settings = FixSupport.Only("key-duplicates");

        // Act: fix, with or without the unsafe fixes
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings, new FixOptions { UnsafeFixes = unsafeFixes });

        // Assert: the text is unchanged, nothing was applied or refused, and the problems remain, not fixable
        var before = FixSupport.Lint(text, settings);
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.Empty(fixedFile.AppliedFixes),
            () => Assert.Empty(fixedFile.RefusedFixes),
            () => Assert.NotEmpty(fixedFile.RemainingProblems),
            () => Assert.Equal(before, fixedFile.RemainingProblems),
            () => Assert.All(fixedFile.RemainingProblems, problem => Assert.False(problem.Fixable)),
            () => Assert.All(fixedFile.RemainingProblems, problem => Assert.False(problem.UnsafeFixable)));
    }

    /// <summary>
    ///     Validates the repeated merge keys, which the option forbids, are reported and left alone as well.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Fix_RepeatedMergeKeysForbidden_LeavesTheTextAndTheProblem()
    {
        // Arrange: a repeated merge key with the check of merge keys on
        const string text = "y: &a {p: 1}\nz: &b {q: 2}\nm:\n  <<: *a\n  <<: *b\n";
        var settings = FixSupport.Only("key-duplicates", RuleFixing.Bool("forbid-duplicated-merge-keys", true));

        // Act: fix with the unsafe fixes
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings, new FixOptions { UnsafeFixes = true });

        // Assert: the text is unchanged and the problem is not fixable
        Assert.Equal(text, fixedFile.FixedText);
        var problem = Assert.Single(fixedFile.RemainingProblems);
        Assert.False(problem.Fixable);
    }

    /// <summary>
    ///     Validates the exact repeated key of issue 19: another rule's fix is applied, the file keeps both entries
    ///     of the key, and the problem is still reported.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Fix_Issue19Repro_KeepsBothEntriesAndReportsTheProblem()
    {
        // Arrange: the text of the issue, with the rule document-start also enabled
        var text = Yaml.Lines("tools:", "  - name: one", "other: 1", "tools:", "  - name: two");
        var settings = YamlLintSettings.Default
            .WithRules((_, _) => RuleSettings.Disable())
            .WithRule("key-duplicates", RuleSettings.Enable(RuleLevel.Error))
            .WithRule("document-start", RuleSettings.Enable(RuleLevel.Error));

        // Act: fix
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings);

        // Assert: only the document start was added, and the repeated key remains as a problem that is not fixable
        var problem = Assert.Single(fixedFile.RemainingProblems);
        Assert.Multiple(
            () => Assert.Equal("---\n" + text, fixedFile.FixedText),
            () => Assert.Equal(["document-start"], fixedFile.AppliedFixes.Select(f => f.RuleId)),
            () => Assert.Equal("key-duplicates", problem.RuleId),
            () => Assert.False(problem.Fixable),
            () => Assert.False(problem.UnsafeFixable));
    }

    /// <summary>
    ///     Validates that the rule is report-only: it has no fixer, the catalog states no fixability, and the fix
    ///     safety has no meaning for it.
    /// </summary>
    [Fact]
    public void KeyDuplicatesRule_Create_Contract_IsReportOnly()
    {
        // Arrange: the rule created with the defaults
        var rule = CreateRule();

        // Act and assert: the rule is not a fixable rule and the catalog agrees
        Assert.Multiple(
            () => Assert.IsNotAssignableFrom<IFixableRule>(rule),
            () => Assert.Equal(RuleFixability.None, RuleCatalog.GetFixability("key-duplicates")),
            () => Assert.Equal(RuleFixability.None, KeyDuplicatesRule.Descriptor.Fixability));
    }
}
