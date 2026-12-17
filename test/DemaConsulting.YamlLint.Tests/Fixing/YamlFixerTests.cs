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

using System.Text;
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Unit tests for <see cref="YamlFixer.FixText"/> and for the settings contract of the fixer: which rules
///     fix, at which level, for which paths, and with which options.
/// </summary>
public class YamlFixerTests
{
    /// <summary>
    ///     A line of a hundred characters that consists of twenty words and has a trailing space, so that fixing
    ///     it takes two passes: the spaces first and the wrapping second.
    /// </summary>
    private static readonly string LongCommentWithTrailingSpace = "# " + string.Join(" ", Enumerable.Repeat("word", 20)) + " \n";

    /// <summary>
    ///     Determines whether every line feed of a text follows a carriage return and no carriage return stands alone.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when all line endings are CRLF.</returns>
    private static bool HasOnlyCrlf(string text) =>
        text.Replace("\r\n", string.Empty, StringComparison.Ordinal).IndexOfAny(['\r', '\n']) < 0;

    /// <summary>
    ///     Validates that every rule that can fix its problems does so through the public entry point with its default options.
    /// </summary>
    /// <param name="ruleId">The rule.</param>
    /// <param name="text">The text with a problem of the rule.</param>
    /// <param name="expected">The fixed text.</param>
    [Theory]
    [InlineData("trailing-spaces", "a: 1  \nb: 2 # c\t\n", "a: 1\nb: 2 # c\n")]
    [InlineData("new-line-at-end-of-file", "a: 1", "a: 1\n")]
    [InlineData("new-lines", "a: 1\r\nb: 2\r\n", "a: 1\nb: 2\n")]
    [InlineData("empty-lines", "a: 1\n\n\n\n\nb: 2\n", "a: 1\n\n\nb: 2\n")]
    [InlineData("empty-lines", "\n\na: 1\n\n\n", "a: 1\n")]
    [InlineData("document-start", "a: 1\n", "---\na: 1\n")]
    [InlineData("document-end", "a: 1\n", "a: 1\n...\n")]
    [InlineData("colons", "a  :   1\n", "a: 1\n")]
    [InlineData("commas", "[1 ,2,   3]\n", "[1, 2, 3]\n")]
    [InlineData("hyphens", "-    a\n-   b\n", "- a\n- b\n")]
    [InlineData("braces", "{ a: 1 }\n", "{a: 1}\n")]
    [InlineData("brackets", "[ 1, 2 ]\n", "[1, 2]\n")]
    [InlineData("comments", "#bad\nb: 2 # c\n", "# bad\nb: 2  # c\n")]
    [InlineData("comments-indentation", "a: 1\n # c\nb: 2\n", "a: 1\n# c\nb: 2\n")]
    public void YamlFixer_FixText_FixableRuleWithDefaultOptions_FixesItsProblem(string ruleId, string text, string expected)
    {
        // Arrange: a text with a problem of one rule, and settings that enable only that rule
        Assert.NotEqual(RuleFixability.None, RuleCatalog.GetFixability(ruleId));

        // Act: fix it, with the shared checks (data unchanged, a second run changes nothing)
        var fixedFile = FixSupport.FixOnly(text, ruleId);

        // Assert: the problem is fixed by fixes of that rule, and nothing is left
        Assert.Multiple(
            () => Assert.Equal(expected, fixedFile.FixedText),
            () => Assert.True(fixedFile.IsChanged),
            () => Assert.NotEmpty(fixedFile.AppliedFixes),
            () => Assert.All(fixedFile.AppliedFixes, applied => Assert.Equal(ruleId, applied.RuleId)),
            () => Assert.Empty(fixedFile.RefusedFixes),
            () => Assert.Empty(fixedFile.RemainingProblems),
            () => Assert.False(fixedFile.WasWritten));
    }

    /// <summary>
    ///     Validates that a line that is too long is wrapped through the public entry point with the default maximum of 80.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_LongComment_IsWrappedWithinTheDefaultLimit()
    {
        // Arrange: a comment of a hundred characters
        var text = "# " + string.Join(" ", Enumerable.Repeat("word", 20)) + "\na: 1\n";

        // Act: fix with the line-length rule only
        var fixedFile = FixSupport.FixOnly(text, "line-length");

        // Assert: the comment is wrapped at spaces, every line fits, and the words are kept
        var lines = fixedFile.FixedText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Multiple(
            () => Assert.All(lines, line => Assert.True(line.Length <= 80, line)),
            () => Assert.Equal("a: 1", lines[^1]),
            () => Assert.All(lines[..^1], line => Assert.StartsWith("# ", line, StringComparison.Ordinal)),
            () => Assert.Equal(20, lines[..^1].SelectMany(line => line[2..].Split(' ')).Count(word => word == "word")),
            () => Assert.All(fixedFile.AppliedFixes, applied => Assert.Equal("line-length", applied.RuleId)),
            () => Assert.Empty(fixedFile.RemainingProblems));
    }

    /// <summary>
    ///     Validates that a text without a problem comes back unchanged with no passes and no fixes.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_CleanText_IsUnchanged()
    {
        // Arrange: a document that the default settings accept
        const string text = "---\na: 1\nb: [x, y]\n";

        // Act: fix
        var fixedFile = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);

        // Assert: nothing happened
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.OriginalText),
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.False(fixedFile.IsChanged),
            () => Assert.Equal(0, fixedFile.PassCount),
            () => Assert.False(fixedFile.ReachedPassLimit),
            () => Assert.Empty(fixedFile.AppliedFixes),
            () => Assert.Empty(fixedFile.RefusedFixes),
            () => Assert.Empty(fixedFile.RemainingProblems),
            () => Assert.False(fixedFile.WasWritten));
    }

    /// <summary>
    ///     Validates that an empty text is accepted and unchanged.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_EmptyText_IsUnchanged()
    {
        // Arrange: an empty text
        // Act: fix with the default settings
        var fixedFile = YamlFixer.FixText(string.Empty, "a.yaml", YamlLintSettings.Default);

        // Assert: nothing happened and nothing is reported
        Assert.Multiple(
            () => Assert.Equal(string.Empty, fixedFile.FixedText),
            () => Assert.False(fixedFile.IsChanged),
            () => Assert.Empty(fixedFile.AppliedFixes),
            () => Assert.Empty(fixedFile.RemainingProblems));
    }

    /// <summary>
    ///     Validates that a byte order mark character at the start is ignored: it is in neither text.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_LeadingByteOrderMark_IsIgnored()
    {
        // Arrange: a text with a mark and a trailing space
        var text = "\uFEFF" + Yaml.Lines("a: 1  ");

        // Act: fix
        var fixedFile = YamlFixer.FixText(text, "a.yaml", FixSupport.Only("trailing-spaces"));

        // Assert: neither the original text nor the fixed text contains the mark
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("a: 1  "), fixedFile.OriginalText),
            () => Assert.Equal(Yaml.Lines("a: 1"), fixedFile.FixedText),
            () => Assert.DoesNotContain('\uFEFF', fixedFile.FixedText));
    }

    /// <summary>
    ///     Validates that a text that is only a byte order mark is an empty text.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_OnlyByteOrderMark_IsEmptyText()
    {
        // Arrange: a mark and nothing else
        // Act: fix
        var fixedFile = YamlFixer.FixText("\uFEFF", "a.yaml", YamlLintSettings.Default);

        // Assert: the texts are empty
        Assert.Multiple(
            () => Assert.Equal(string.Empty, fixedFile.OriginalText),
            () => Assert.Equal(string.Empty, fixedFile.FixedText));
    }

    /// <summary>
    ///     Validates that the display path is kept as given.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_DisplayPath_IsKeptAsGivenAndShownInProblems()
    {
        // Arrange: a path in the style of the caller and a problem that cannot be fixed
        const string path = "dir\\sub/a.yaml";
        var settings = FixSupport.Only("braces", ("forbid", OptionValue.Boolean(true)));

        // Act: fix
        var fixedFile = YamlFixer.FixText("a: {b: 1}\n", path, settings);

        // Assert: the file and the remaining problem carry the path
        Assert.Multiple(
            () => Assert.Equal(path, fixedFile.DisplayPath),
            () => Assert.Equal([path], fixedFile.RemainingProblems.Select(problem => problem.FilePath)));
    }

    /// <summary>
    ///     Validates that only the rules that the settings enable fix their problems.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_OnlyEnabledRulesFix()
    {
        // Arrange: a text with a problem of the colons rule and one of the trailing-spaces rule
        var text = Yaml.Lines("a:   1  ");

        // Act: fix with each rule enabled alone
        var colonsOnly = FixSupport.FixOnly(text, "colons");
        var spacesOnly = FixSupport.FixOnly(text, "trailing-spaces");

        // Assert: each fixes its own problem only, and the problem of the disabled rule is not even reported
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("a: 1  "), colonsOnly.FixedText),
            () => Assert.Empty(colonsOnly.RemainingProblems),
            () => Assert.Equal(Yaml.Lines("a:   1"), spacesOnly.FixedText),
            () => Assert.Empty(spacesOnly.RemainingProblems));
    }

    /// <summary>
    ///     Validates that settings without an enabled rule change nothing.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_NoEnabledRule_ChangesNothing()
    {
        // Arrange: settings that disable every rule and a text with problems
        var settings = YamlLintSettings.Default.WithRules((_, _) => RuleSettings.Disable());
        var text = Yaml.Lines("a:   1  ");

        // Act: fix
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings);

        // Assert: the text is unchanged and nothing is reported
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.Empty(fixedFile.RemainingProblems));
    }

    /// <summary>
    ///     Validates that rules at warning level fix their problems too.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_RuleAtWarningLevel_FixesToo()
    {
        // Arrange: settings that enable the trailing-spaces rule at warning level
        var settings = YamlLintSettings.Default
            .WithRules((_, _) => RuleSettings.Disable())
            .WithRule("trailing-spaces", RuleSettings.Enable(RuleLevel.Warning));

        // Act: fix
        var fixedFile = FixSupport.FixChecked(Yaml.Lines("a: 1  "), settings);

        // Assert: the problem is fixed
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("a: 1"), fixedFile.FixedText),
            () => Assert.Empty(fixedFile.RemainingProblems));
    }

    /// <summary>
    ///     Validates that a problem that is left keeps the level of its rule.
    /// </summary>
    /// <param name="level">The level of the rule.</param>
    [Theory]
    [InlineData(RuleLevel.Error)]
    [InlineData(RuleLevel.Warning)]
    public void YamlFixer_FixText_UnfixableProblem_KeepsLevelOfRule(RuleLevel level)
    {
        // Arrange: a rule that forbids flow mappings, which has no fix
        var settings = YamlLintSettings.Default
            .WithRules((_, _) => RuleSettings.Disable())
            .WithRule("braces", RuleSettings.Enable(level, ("forbid", OptionValue.Boolean(true))));

        // Act: fix
        var fixedFile = FixSupport.FixChecked("a: {b: 1}\n", settings);

        // Assert: the text is unchanged and the problem remains at the level of its rule, marked as not fixable
        var problem = Assert.Single(fixedFile.RemainingProblems);
        Assert.Multiple(
            () => Assert.False(fixedFile.IsChanged),
            () => Assert.Equal(level, problem.Level),
            () => Assert.Equal("braces", problem.RuleId),
            () => Assert.False(problem.Fixable));
    }

    /// <summary>
    ///     Validates that the ignore patterns of a rule skip the rule for the display paths that match.
    /// </summary>
    /// <param name="displayPath">The display path.</param>
    /// <param name="expectedFixed">Whether the rule fixes the text.</param>
    [Theory]
    [InlineData("generated/a.yaml", false)]
    [InlineData("generated/deep/a.yaml", false)]
    [InlineData("./generated/a.yaml", false)]
    [InlineData("generated\\a.yaml", false)]
    [InlineData("src/a.yaml", true)]
    [InlineData("a.yaml", true)]
    [InlineData("../generated/a.yaml", true)]
    [InlineData("/generated/a.yaml", true)]
    public void YamlFixer_FixText_RuleIgnorePattern_SkipsMatchingDisplayPaths(string displayPath, bool expectedFixed)
    {
        // Arrange: the trailing-spaces rule with an ignore pattern for the folder generated
        var settings = FixSupport.Only("trailing-spaces")
            .WithRule("trailing-spaces", RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("generated/") });
        var text = Yaml.Lines("a: 1  ");

        // Act: fix with the display path
        var fixedFile = YamlFixer.FixText(text, displayPath, settings);

        // Assert: fixed unless the path is ignored; a path outside the root is never ignored
        Assert.Multiple(
            () => Assert.Equal(expectedFixed ? Yaml.Lines("a: 1") : text, fixedFile.FixedText),
            () => Assert.Empty(fixedFile.RemainingProblems));
    }

    /// <summary>
    ///     Validates that the ignore patterns of a rule leave the other rules alone.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_RuleIgnorePattern_OtherRulesStillFix()
    {
        // Arrange: two rules of which one ignores the path
        var settings = FixSupport.Only("colons")
            .WithRule("trailing-spaces", RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("*.yaml") });

        // Act: fix a text with a problem of each rule
        var fixedFile = YamlFixer.FixText(Yaml.Lines("a:   1  "), "a.yaml", settings);

        // Assert: only the colons rule fixes
        Assert.Equal(Yaml.Lines("a: 1  "), fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that the directives of a document disable the fix of the rule they disable.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_Directives_DisableTheFixOfTheDisabledRule()
    {
        // Arrange: a line-level, a block-level, and an unaffected problem of the colons rule
        var text = Yaml.Lines(
            "a:   1   # yamllint disable-line rule:colons",
            "# yamllint disable rule:colons",
            "b:   2",
            "# yamllint enable rule:colons",
            "c:   3");

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "colons");

        // Assert: only the last line changed, and no problem is reported for the disabled lines
        Assert.Multiple(
            () => Assert.Equal(
                Yaml.Lines(
                    "a:   1   # yamllint disable-line rule:colons",
                    "# yamllint disable rule:colons",
                    "b:   2",
                    "# yamllint enable rule:colons",
                    "c: 3"),
                fixedFile.FixedText),
            () => Assert.Empty(fixedFile.RemainingProblems));
    }

    /// <summary>
    ///     Validates that a disable-file directive on the first line leaves the file alone.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_DisableFileDirective_LeavesFileAlone()
    {
        // Arrange: a disabled file with problems
        var text = Yaml.Lines("# yamllint disable-file", "a:   1  ");

        // Act: fix with the default settings
        var fixedFile = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);

        // Assert: nothing changed and nothing is reported
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.Empty(fixedFile.RemainingProblems));
    }

    /// <summary>
    ///     Validates that a file with CRLF line endings keeps them when a fix inserts lines.
    /// </summary>
    /// <param name="ruleId">The rule that inserts.</param>
    /// <param name="text">The text with CRLF line endings.</param>
    /// <param name="expected">The expected fixed text.</param>
    [Theory]
    [InlineData("document-start", "a: 1\r\nb: 2\r\n", "---\r\na: 1\r\nb: 2\r\n")]
    [InlineData("document-end", "a: 1\r\n", "a: 1\r\n...\r\n")]
    [InlineData("new-line-at-end-of-file", "a: 1\r\nb: 2", "a: 1\r\nb: 2\r\n")]
    public void YamlFixer_FixText_CrlfFile_KeepsCrlfWhenInsertingLines(string ruleId, string text, string expected)
    {
        // Arrange: a text with CRLF line endings whose problem is fixed by adding a line or a line ending

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, ruleId);

        // Assert: the inserted text uses CRLF, and no bare line feed exists
        Assert.Multiple(
            () => Assert.Equal(expected, fixedFile.FixedText),
            () => Assert.True(HasOnlyCrlf(fixedFile.FixedText)));
    }

    /// <summary>
    ///     Validates that a comment that is wrapped in a file with CRLF line endings gets CRLF line endings.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_CrlfFile_WrappedCommentUsesCrlf()
    {
        // Arrange: a long comment in a file with CRLF line endings
        const string text = "# one two three four five six seven eight nine\r\na: 1\r\n";

        // Act: fix with a limit of 20
        var fixedFile = FixSupport.FixOnly(text, "line-length", ("max", OptionValue.Integer(20)));

        // Assert: the comment is wrapped, within the limit, and every line ending is CRLF
        Assert.Multiple(
            () => Assert.True(HasOnlyCrlf(fixedFile.FixedText)),
            () => Assert.True(fixedFile.FixedText.Split("\r\n").Length > 3),
            () => Assert.All(fixedFile.FixedText.Split("\r\n"), line => Assert.True(line.Length <= 20, line)),
            () => Assert.Empty(fixedFile.RemainingProblems));
    }

    /// <summary>
    ///     Validates that a file with LF line endings becomes CRLF when the new-lines rule asks for dos line endings.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_NewLinesDos_ConvertsLfToCrlf()
    {
        // Arrange: a text with LF line endings
        const string text = "a: 1\nb: 2\n";

        // Act: fix with the new-lines rule set to dos
        var fixedFile = FixSupport.FixOnly(text, "new-lines", ("type", OptionValue.Text("dos")));

        // Assert: all line endings are CRLF
        Assert.Multiple(
            () => Assert.Equal("a: 1\r\nb: 2\r\n", fixedFile.FixedText),
            () => Assert.Empty(fixedFile.RemainingProblems));
    }

    /// <summary>
    ///     Validates that the platform option makes the line endings those of the operating system.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_NewLinesPlatform_UsesLineEndingOfThePlatform()
    {
        // Arrange: a text with a mix of line endings
        const string text = "a: 1\r\nb: 2\nc: 3\r\n";

        // Act: fix with the new-lines rule set to platform
        var fixedFile = FixSupport.FixOnly(text, "new-lines", ("type", OptionValue.Text("platform")));

        // Assert: every line ending is the one of the platform
        var expected = "a: 1" + Environment.NewLine + "b: 2" + Environment.NewLine + "c: 3" + Environment.NewLine;
        Assert.Multiple(
            () => Assert.Equal(expected, fixedFile.FixedText),
            () => Assert.Empty(fixedFile.RemainingProblems));
    }

    /// <summary>
    ///     Validates that invalid options of several rules are all listed in one exception.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_InvalidRuleOptions_ThrowsArgumentExceptionListingEveryProblem()
    {
        // Arrange: two rules with invalid options
        var settings = YamlLintSettings.Default
            .WithRule("line-length", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Text("long"))))
            .WithRule("empty-lines", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(-1))));

        // Act: fix
        var exception = Assert.Throws<ArgumentException>(() => YamlFixer.FixText("a: 1\n", "a.yaml", settings));

        // Assert: both rules are named
        Assert.Multiple(
            () => Assert.Contains("line-length", exception.Message, StringComparison.Ordinal),
            () => Assert.Contains("empty-lines", exception.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that null arguments are rejected and that missing options mean the default options.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: no preparation is needed
        // Act and assert: each required argument is checked
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => YamlFixer.FixText(null!, "a.yaml", YamlLintSettings.Default)),
            () => Assert.Throws<ArgumentNullException>(() => YamlFixer.FixText("a: 1\n", null!, YamlLintSettings.Default)),
            () => Assert.Throws<ArgumentNullException>(() => YamlFixer.FixText("a: 1\n", "a.yaml", null!)));
    }

    /// <summary>
    ///     Validates that the options are optional and default to ten passes.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_NullOptions_MeansDefaultOptions()
    {
        // Arrange: a text that needs two passes
        var settings = FixSupport.Only("trailing-spaces").WithRule("line-length", RuleSettings.Enable());

        // Act: fix without options and with the default options
        var implicitDefault = YamlFixer.FixText(LongCommentWithTrailingSpace, "a.yaml", settings);
        var explicitDefault = YamlFixer.FixText(LongCommentWithTrailingSpace, "a.yaml", settings, FixOptions.Default);

        // Assert: the results are the same
        Assert.Multiple(
            () => Assert.Equal(2, implicitDefault.PassCount),
            () => Assert.Equal(explicitDefault.FixedText, implicitDefault.FixedText),
            () => Assert.Equal(explicitDefault.AppliedFixes, implicitDefault.AppliedFixes));
    }

    /// <summary>
    ///     Validates that the number of passes is limited by the options and that the result says so.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_MaxPassesOne_StopsAfterOnePassAndReportsLimit()
    {
        // Arrange: a text whose spaces are fixed in the first pass and whose wrapping needs the second
        var settings = FixSupport.Only("trailing-spaces").WithRule("line-length", RuleSettings.Enable());

        // Act: fix with one pass
        var fixedFile = YamlFixer.FixText(LongCommentWithTrailingSpace, "a.yaml", settings, new FixOptions { MaxPasses = 1 });

        // Assert: the spaces are fixed, the long line is not, and the result reports the limit and the problem
        Assert.Multiple(
            () => Assert.Equal(1, fixedFile.PassCount),
            () => Assert.True(fixedFile.ReachedPassLimit),
            () => Assert.Equal(LongCommentWithTrailingSpace.Replace(" \n", "\n", StringComparison.Ordinal), fixedFile.FixedText),
            () => Assert.Equal(["trailing-spaces"], fixedFile.AppliedFixes.Select(applied => applied.RuleId)),
            () => Assert.Equal(["line-length"], fixedFile.RemainingProblems.Select(problem => problem.RuleId)),
            () => Assert.True(fixedFile.RemainingProblems[0].Fixable));
    }

    /// <summary>
    ///     Validates that two passes are enough for a text that needs two, and that the applied fixes carry rule, position, message, and pass.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_MaxPassesTwo_FinishesAndAppliedFixesCarryTheirPass()
    {
        // Arrange: the text that needs two passes
        var settings = FixSupport.Only("trailing-spaces").WithRule("line-length", RuleSettings.Enable());

        // Act: fix with two passes
        var fixedFile = YamlFixer.FixText(LongCommentWithTrailingSpace, "a.yaml", settings, new FixOptions { MaxPasses = 2 });

        // Assert: the run finished, and each applied fix names its rule, its position in the text of its pass, and its pass
        Assert.Multiple(
            () => Assert.Equal(2, fixedFile.PassCount),
            () => Assert.False(fixedFile.ReachedPassLimit),
            () => Assert.Empty(fixedFile.RemainingProblems),
            () => Assert.Equal(("trailing-spaces", 1, 102, "trailing spaces", 1), Tuple(fixedFile.AppliedFixes[0])),
            () => Assert.Equal(("line-length", 1, 81, 2), (fixedFile.AppliedFixes[1].RuleId, fixedFile.AppliedFixes[1].Line, fixedFile.AppliedFixes[1].Column, fixedFile.AppliedFixes[1].Pass)),
            () => Assert.StartsWith("line too long", fixedFile.AppliedFixes[1].Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that a run at the largest number of passes is accepted.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_MaxPassesLargest_IsAccepted()
    {
        // Arrange: a text with one problem
        // Act: fix with 1000 passes
        var fixedFile = YamlFixer.FixText(Yaml.Lines("a: 1  "), "a.yaml", FixSupport.Only("trailing-spaces"), new FixOptions { MaxPasses = FixOptions.LargestMaxPasses });

        // Assert: the problem is fixed in one pass
        Assert.Equal(1, fixedFile.PassCount);
    }

    /// <summary>
    ///     Validates that a fix that would change the loaded data is refused and reported with its reason, and that the problem remains.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_FixThatChangesData_IsRefusedWithReason()
    {
        // Arrange: a stream of two documents where the forbidden marker of the second cannot go without merging the documents
        const string text = "a: 1\n---\nb: 2\n";
        var settings = FixSupport.Only("document-start", ("present", OptionValue.Boolean(false)));

        // Act: fix
        var fixedFile = FixSupport.FixChecked(text, settings);

        // Assert: the text is unchanged, the fix is listed as refused with a reason, and the problem remains and is marked fixable
        var refused = Assert.Single(fixedFile.RefusedFixes);
        var problem = Assert.Single(fixedFile.RemainingProblems);
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.False(fixedFile.IsChanged),
            () => Assert.Empty(fixedFile.AppliedFixes),
            () => Assert.Equal("document-start", refused.RuleId),
            () => Assert.Equal((2, 1), (refused.Line, refused.Column)),
            () => Assert.Equal(problem.Message, refused.Message),
            () => Assert.False(string.IsNullOrWhiteSpace(refused.Reason)),
            () => Assert.True(problem.Fixable));
    }

    /// <summary>
    ///     Validates that blank lines inside a block scalar, which are data, are not removed: the block scalar keeps its
    ///     style and text, and the refused fix is reported with the reason.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_BlankLinesInsideBlockScalar_AreRefusedAndKeepTheBlock()
    {
        // Arrange: a literal block scalar with three blank lines inside, and a limit of one
        var text = Yaml.Lines("a: |", "  x", string.Empty, string.Empty, string.Empty, "  y", "b: 1");

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "empty-lines", ("max", OptionValue.Integer(1)));

        // Assert: the text is as it was, with the literal block, and the empty-lines refusal names its reason
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.StartsWith("a: |\n", fixedFile.FixedText, StringComparison.Ordinal),
            () => Assert.Equal([("empty-lines", ScalarTextFixer.ReasonBlockBlankLines)], fixedFile.RefusedFixes.Select(r => (r.RuleId, r.Reason))),
            () => Assert.Single(fixedFile.RemainingProblems));
    }

    /// <summary>
    ///     Validates that a refused fix does not keep the other fixes from being applied.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_RefusedFixAmongOtherFixes_OtherFixesAreApplied()
    {
        // Arrange: the multi-document stream of the forbidden marker, with a trailing space
        var text = Yaml.Lines("a: 1  ", "---", "b: 2");
        var settings = FixSupport.Only("document-start", ("present", OptionValue.Boolean(false)))
            .WithRule("trailing-spaces", RuleSettings.Enable());

        // Act: fix
        var fixedFile = FixSupport.FixChecked(text, settings);

        // Assert: the trailing space is fixed and the marker is refused
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("a: 1", "---", "b: 2"), fixedFile.FixedText),
            () => Assert.Equal(["trailing-spaces"], fixedFile.AppliedFixes.Select(applied => applied.RuleId)),
            () => Assert.Equal(["document-start"], fixedFile.RefusedFixes.Select(refused => refused.RuleId)));
    }

    /// <summary>
    ///     Validates that the remaining problems are exactly what a lint of the fixed text reports, with the same fixable flags.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_RemainingProblems_AreWhatLintTextReportsForFixedText()
    {
        // Arrange: a messy document, and settings of which one rule has no fix
        var text = "a:   1   \nb: [ 1,2 ]\r\n\r\n\r\n\r\n#bad comment\nc: {x: 1}\nlong: " + new string('x', 90) + "\n";
        var settings = YamlLintSettings.Default.WithRule("braces", RuleSettings.Enable(RuleLevel.Warning, ("forbid", OptionValue.Boolean(true))));

        // Act: fix, and lint the fixed text
        var fixedFile = FixSupport.FixChecked(text, settings);
        var linted = YamlLinter.LintText(fixedFile.FixedText, "a.yaml", settings).Problems;

        // Assert: the same problems with the same flags, and the problem that has no fix is among them
        Assert.Multiple(
            () => Assert.Equal(linted, fixedFile.RemainingProblems),
            () => Assert.Contains(fixedFile.RemainingProblems, problem => problem.RuleId == "braces" && !problem.Fixable && problem.Level == RuleLevel.Warning),
            () => Assert.DoesNotContain(fixedFile.RemainingProblems, problem => problem.Fixable));
    }

    /// <summary>
    ///     Validates that a text with a syntax error is returned unchanged with its syntax problem.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_SyntaxError_IsReturnedUnchangedWithSyntaxProblem()
    {
        // Arrange: a text with an unclosed flow sequence and a problem that would otherwise be fixed
        const string text = "a: [1, 2\nb:   3   \n";

        // Act: fix with the default settings
        var fixedFile = FixSupport.FixChecked(text, YamlLintSettings.Default);

        // Assert: unchanged, nothing applied, and the syntax problem is reported as not fixable
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.False(fixedFile.IsChanged),
            () => Assert.Empty(fixedFile.AppliedFixes),
            () => Assert.Empty(fixedFile.RefusedFixes),
            () => Assert.Contains(fixedFile.RemainingProblems, problem => problem.RuleId == "syntax" && problem.Level == RuleLevel.Error && !problem.Fixable),
            () => Assert.All(fixedFile.RemainingProblems, problem => Assert.False(problem.Fixable)));
    }

    /// <summary>
    ///     Validates that fixing the same text twice gives the same result.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_SameInputTwice_GivesSameResult()
    {
        // Arrange: a messy document
        var text = "a:   1   \nb: [ 1,2 ]\n\n\n\n\n#bad\n";

        // Act: fix twice
        var first = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);
        var second = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);

        // Assert: every part of the results is equal
        Assert.Multiple(
            () => Assert.Equal(first.FixedText, second.FixedText),
            () => Assert.Equal(first.PassCount, second.PassCount),
            () => Assert.Equal(first.AppliedFixes, second.AppliedFixes),
            () => Assert.Equal(first.RefusedFixes, second.RefusedFixes),
            () => Assert.Equal(first.RemainingProblems, second.RemainingProblems));
    }

    /// <summary>
    ///     Validates that the same settings can be used by several threads at once.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_ParallelCallsWithSameSettings_GiveEqualResults()
    {
        // Arrange: a messy document and the result of a single run
        var text = "a:   1   \nb: [ 1,2 ]\n\n\n\n\n#bad\n";
        var expected = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);
        var results = new StringBuilder[16];

        // Act: fix on several threads
        Parallel.For(0, results.Length, index =>
        {
            var result = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);
            results[index] = new StringBuilder(result.FixedText).Append('|').Append(result.AppliedFixes.Count).Append('|').Append(result.RemainingProblems.Count);
        });

        // Assert: every run gave the result of the single run
        var expectedSummary = expected.FixedText + "|" + expected.AppliedFixes.Count + "|" + expected.RemainingProblems.Count;
        Assert.All(results, result => Assert.Equal(expectedSummary, result.ToString()));
    }

    /// <summary>
    ///     Creates a tuple of the parts of an applied fix, to compare them in one assertion.
    /// </summary>
    /// <param name="applied">The applied fix.</param>
    /// <returns>The rule, line, column, message, and pass.</returns>
    private static (string RuleId, int Line, int Column, string Message, int Pass) Tuple(AppliedFix applied) =>
        (applied.RuleId, applied.Line, applied.Column, applied.Message, applied.Pass);

    /// <summary>
    ///     Validates that a long line that its rule cannot shorten is listed with the refused fixes, with the reason of
    ///     the rule, and stays among the remaining problems.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_ProblemThatItsRuleExplains_IsListedWithTheReason()
    {
        // Arrange: a literal block scalar with a line that is too long for 20
        var text = Yaml.Lines("a: |", "  aaa bbb ccc ddd eee fff ggg hhh iii");
        var settings = FixSupport.Only("line-length", ("max", OptionValue.Integer(20)));

        // Act: fix
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings);

        // Assert: unchanged, and the line is listed with its reason at the position of its problem
        var refused = Assert.Single(fixedFile.RefusedFixes);
        var remaining = Assert.Single(fixedFile.RemainingProblems);
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.Equal(("line-length", 2, 21), (refused.RuleId, refused.Line, refused.Column)),
            () => Assert.StartsWith("cannot shorten without changing how the value is written", refused.Reason, StringComparison.Ordinal),
            () => Assert.Equal((refused.Line, refused.Column), (remaining.Line, remaining.Column)));
    }

    /// <summary>
    ///     Validates that a long line is fixed next to a repeated key, with the unsafe fixes, and that both entries of
    ///     the repeated key stay and the repeat is still reported and not fixable.
    /// </summary>
    [Fact]
    public void YamlFixer_FixText_RepeatedKeyWithLongLineAndUnsafeFixes_FixesTheLineAndKeepsBothKeys()
    {
        // Arrange: a repeated key whose first value is too long for 20
        var text = Yaml.Lines("---", "dup: aaa bbb ccc ddd eee fff ggg", "dup: 2");
        var settings = FixSupport.Only("line-length", ("max", OptionValue.Integer(20)))
            .WithRule("key-duplicates", RuleSettings.Enable(RuleLevel.Error));

        // Act: fix with the unsafe fixes
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings, new FixOptions { UnsafeFixes = true });

        // Assert: the line is broken, both keys stay, and only the repeat remains, not fixable
        var remaining = Assert.Single(fixedFile.RemainingProblems);
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("---", "dup: aaa bbb ccc ddd", "  eee fff ggg", "dup: 2"), fixedFile.FixedText),
            () => Assert.Equal("key-duplicates", remaining.RuleId),
            () => Assert.False(remaining.Fixable),
            () => Assert.False(remaining.UnsafeFixable),
            () => Assert.Empty(fixedFile.RefusedFixes));
    }
}
