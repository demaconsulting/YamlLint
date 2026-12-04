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
///     Subsystem tests of the fixing capability through the public API: <see cref="YamlFixer"/> together with
///     the rules, the engine, the guard that keeps the loaded data, and the files.
/// </summary>
public class FixingSubsystemTests
{
    /// <summary>
    ///     A document that breaks many rules of the default settings: trailing spaces, spacing around colons,
    ///     commas, braces, brackets, and hyphens, comments, blank lines, a mixed line ending, long lines, a
    ///     missing document start, and a missing final line feed.
    /// </summary>
    private static readonly string MessyDocument = string.Concat(
        "# top comment" + Yaml.Spaces(3) + "\n",
        "a:" + Yaml.Spaces(3) + "1" + Yaml.Spaces(3) + "\n",
        "b :" + Yaml.Spaces(2) + "[ 1 ,2,3 ]\n",
        "c: { x: 1,y: 2 }\r\n",
        "list:\n",
        "  -" + Yaml.Spaces(4) + "one\n",
        "  -" + Yaml.Spaces(3) + "two\n",
        "\n\n\n\n",
        Yaml.Spaces(3) + "# misindented comment\n",
        "d: \"text\"" + Yaml.Spaces(2) + "#bad comment\n",
        "e: this is a very long plain scalar that goes on and on and on and on and on and on and on and on and on\n",
        "# a very long comment that goes on and on and on and on and on and on and on and on and on and on and on\n",
        "f: last");

    /// <summary>
    ///     A document that needs two passes: its trailing space comes first and the wrapping of its long line second.
    /// </summary>
    private static readonly string TwoPassDocument = "# " + string.Join(" ", Enumerable.Repeat("word", 20)) + " \n";

    /// <summary>
    ///     Settings that enable the trailing-spaces and line-length rules only.
    /// </summary>
    private static readonly YamlLintSettings SpacesAndLength = FixSupport.Only("trailing-spaces").WithRule("line-length", RuleSettings.Enable());

    /// <summary>
    ///     Validates that a document that breaks many rules is fixed into a document that lints clean with the
    ///     same settings and loads to the same data.
    /// </summary>
    [Fact]
    public void FixingSubsystem_MessyDocument_IsFixedToCleanDocumentWithSameData()
    {
        // Arrange: the messy document and the default settings, which it breaks in many ways
        var before = YamlLinter.LintText(MessyDocument, "a.yaml", YamlLintSettings.Default).Problems;
        Assert.True(before.Select(problem => problem.RuleId).Distinct().Count() >= 8, "The document should break many rules.");

        // Act: fix, with the shared check that the data is unchanged
        var fixedFile = FixSupport.FixChecked(MessyDocument, YamlLintSettings.Default);

        // Assert: the fixed text lints clean with the same settings, and the result says so
        Assert.Multiple(
            () => Assert.Empty(YamlLinter.LintText(fixedFile.FixedText, "a.yaml", YamlLintSettings.Default).Problems),
            () => Assert.Empty(fixedFile.RemainingProblems),
            () => Assert.Empty(fixedFile.RefusedFixes),
            () => Assert.False(fixedFile.ReachedPassLimit),
            () => Assert.True(fixedFile.IsChanged),
            () => Assert.Contains("\n---\na: 1\n", fixedFile.FixedText, StringComparison.Ordinal),
            () => Assert.EndsWith("f: last\n", fixedFile.FixedText, StringComparison.Ordinal),
            () => Assert.DoesNotContain('\r', fixedFile.FixedText));
    }

    /// <summary>
    ///     Validates that every fix names the rule of a problem that the document had.
    /// </summary>
    [Fact]
    public void FixingSubsystem_MessyDocument_EveryAppliedFixIsOfAReportedRule()
    {
        // Arrange: the rules that report problems of the messy document
        var reported = YamlLinter.LintText(MessyDocument, "a.yaml", YamlLintSettings.Default).Problems
            .Select(problem => problem.RuleId)
            .ToHashSet(StringComparer.Ordinal);

        // Act: fix
        var fixedFile = YamlFixer.FixText(MessyDocument, "a.yaml", YamlLintSettings.Default);

        // Assert: the applied fixes are of those rules, in passes that count up from one
        Assert.Multiple(
            () => Assert.All(fixedFile.AppliedFixes, applied => Assert.Contains(applied.RuleId, reported)),
            () => Assert.True(fixedFile.AppliedFixes.Count >= reported.Count),
            () => Assert.Equal(1, fixedFile.AppliedFixes.Min(applied => applied.Pass)),
            () => Assert.Equal(fixedFile.PassCount, fixedFile.AppliedFixes.Max(applied => applied.Pass)));
    }

    /// <summary>
    ///     Validates that running the fixer a second time changes nothing.
    /// </summary>
    [Fact]
    public void FixingSubsystem_FixTwice_SecondRunIsNoOp()
    {
        // Arrange: the fixed messy document
        var first = YamlFixer.FixText(MessyDocument, "a.yaml", YamlLintSettings.Default);

        // Act: fix the fixed text
        var second = YamlFixer.FixText(first.FixedText, "a.yaml", YamlLintSettings.Default);

        // Assert: nothing happens
        Assert.Multiple(
            () => Assert.Equal(first.FixedText, second.FixedText),
            () => Assert.False(second.IsChanged),
            () => Assert.Equal(0, second.PassCount),
            () => Assert.Empty(second.AppliedFixes),
            () => Assert.Empty(second.RefusedFixes),
            () => Assert.Empty(second.RemainingProblems));
    }

    /// <summary>
    ///     Validates that a fix that would change the loaded data is refused and reported while the other fixes are applied.
    /// </summary>
    [Fact]
    public void FixingSubsystem_FixThatChangesData_IsRefusedAndOthersAreApplied()
    {
        // Arrange: two documents of a stream, of which the first has a trailing space, with settings that forbid the marker of the second
        var text = Yaml.Lines("a: 1" + Yaml.Spaces(1), "---", "b: 2");
        var settings = FixSupport.Only("trailing-spaces").WithRule("document-start", RuleSettings.Enable(RuleLevel.Error, ("present", OptionValue.Boolean(false))));

        // Act: fix
        var fixedFile = FixSupport.FixChecked(text, settings);

        // Assert: the space is fixed, the marker that separates the documents stays, and the refusal is reported with its problem
        var refused = Assert.Single(fixedFile.RefusedFixes);
        var remaining = Assert.Single(fixedFile.RemainingProblems);
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("a: 1", "---", "b: 2"), fixedFile.FixedText),
            () => Assert.Equal(["trailing-spaces"], fixedFile.AppliedFixes.Select(applied => applied.RuleId)),
            () => Assert.Equal("document-start", refused.RuleId),
            () => Assert.False(string.IsNullOrWhiteSpace(refused.Reason)),
            () => Assert.Equal(("document-start", refused.Line, refused.Column), (remaining.RuleId, remaining.Line, remaining.Column)));
    }

    /// <summary>
    ///     Validates that a text that does not parse is not modified and that its syntax problem is reported.
    /// </summary>
    [Fact]
    public void FixingSubsystem_SyntaxErrorText_IsNotModified()
    {
        // Arrange: a text with an unclosed flow sequence and many problems that would be fixed in a valid text
        const string text = "a:   [1 ,2\nb :  3   \n";

        // Act: fix
        var fixedFile = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);

        // Assert: unchanged, nothing applied, and the syntax problem is reported and cannot be fixed
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.Equal(0, fixedFile.PassCount),
            () => Assert.Empty(fixedFile.AppliedFixes),
            () => Assert.Contains(fixedFile.RemainingProblems, problem => problem.RuleId == "syntax" && !problem.Fixable),
            () => Assert.All(fixedFile.RemainingProblems, problem => Assert.False(problem.Fixable)));
    }

    /// <summary>
    ///     Validates that a text with a quoted scalar that is not indented behind its key (issue 16) is not modified
    ///     and that its syntax problem is reported.
    /// </summary>
    [Fact]
    public void FixingSubsystem_QuotedScalarNotIndentedBehindKey_IsNotModified()
    {
        // Arrange: the text of issue 16, with a trailing space that would be fixed in a valid text
        const string text = "key:\n  child: \"first line   \n  continued at the parent's indentation\"\n";

        // Act: fix
        var fixedFile = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);

        // Assert: unchanged, nothing applied, and the syntax problem is reported and cannot be fixed
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.Empty(fixedFile.AppliedFixes),
            () => Assert.Contains(fixedFile.RemainingProblems, problem => problem.RuleId == "syntax" && !problem.Fixable));
    }

    /// <summary>
    ///     Validates that no text, however malformed, makes the fixer throw, that a text that does not parse is not
    ///     modified, and that a text that parses still parses after the fix.
    /// </summary>
    [Fact]
    public void FixingSubsystem_EdgeInputs_NeverThrowAndNeverBreakTheText()
    {
        // Arrange: the edge cases, every prefix of a rich document, and that document with one character inserted
        // at every position, with every rule enabled
        var texts = EdgeInputs.All;

        // Act and Assert: fix each text; no exception, and the parse state is kept
        Assert.NotEmpty(texts);
        foreach (var text in texts)
        {
            var fixedFile = YamlFixer.FixText(text, "a.yaml", EdgeInputs.AllRules);
            var wasInvalid = YamlLinter.LintText(text, "a.yaml", EdgeInputs.AllRules).Problems.Any(p => p.RuleId == "syntax");
            var isInvalid = YamlLinter.LintText(fixedFile.FixedText, "a.yaml", EdgeInputs.AllRules).Problems.Any(p => p.RuleId == "syntax");
            if (wasInvalid)
            {
                Assert.True(text == fixedFile.FixedText, $"a text that does not parse was changed: {text}");
            }
            else
            {
                Assert.False(isInvalid, $"the fix broke the text: {text}");
            }
        }
    }

    /// <summary>
    ///     Validates that values spelled like signed, prefixed, huge, or incomplete integers (which the YAML 1.2 data
    ///     check reads under the core schema) make neither the linter nor the fixer throw.
    /// </summary>
    [Fact]
    public void FixingSubsystem_IntegerSpellingsAsValues_NeverThrow()
    {
        // Arrange: a document with the spellings as values, with trailing spaces for the fixer to remove
        const string text =
            "a: -0x1   \nb: +0o10\nc: 0x1F\nd: 0o17\ne: -17\nf: +17\n" +
            "g: 123456789012345678901234567890123456789012345678901234567890\n" +
            "h: 0x\ni: 0o\nj: 0b\nk: +\nl: -1_\nm: 1_000\nn: 1:30\no: -0b1\np: 0x_\nq: 0b_\n" +
            "r: 0xFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF\ns: yes\n";

        // Act: lint and fix with the default settings and with every rule
        var linted = Record.Exception(() => YamlLinter.LintText(text, "a.yaml", EdgeInputs.AllRules));
        var fixedDefault = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);
        var fixedAll = YamlFixer.FixText(text, "a.yaml", EdgeInputs.AllRules);

        // Assert: no exception, and the trailing spaces are gone
        Assert.Multiple(
            () => Assert.Null(linted),
            () => Assert.DoesNotContain("-0x1   ", fixedDefault.FixedText),
            () => Assert.DoesNotContain("-0x1   ", fixedAll.FixedText));
    }

    /// <summary>
    ///     Validates that a verbatim tag that is not a URI is left alone and reported as a syntax problem.
    /// </summary>
    [Fact]
    public void FixingSubsystem_TagThatIsNotAUri_IsNotModifiedAndReported()
    {
        // Arrange: verbatim tags from the YAML specification examples, one of which is not a valid URI
        const string text = "- !<!> foo\n- !<$:?> bar\n";

        // Act: fix
        var fixedFile = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);

        // Assert: unchanged, and the syntax problem is reported
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.Contains(fixedFile.RemainingProblems, problem => problem.RuleId == "syntax"));
    }
    /// <summary>
    ///     Validates that a file that does not parse is not modified.
    /// </summary>
    [Fact]
    public async Task FixingSubsystem_SyntaxErrorFile_IsNotModified()
    {
        // Arrange: a file that does not parse, in a folder with a file that can be fixed
        using var temp = new TempDirectory();
        var broken = temp.WriteFile("broken.yaml", "a:   [1 ,2\nb :  3   \n");
        temp.WriteFile("good.yaml", Yaml.Lines("a: 1" + Yaml.Spaces(1)));
        var request = new FixFilesRequest { Settings = YamlLintSettings.Default, WorkingDirectory = temp.Path };

        // Act: fix the folder
        var result = await YamlFixer.FixFilesAsync(request, TestContext.Current.CancellationToken);

        // Assert: the broken file is as it was, reports its syntax problem, and the other file is fixed
        var brokenFile = result.Files.Single(file => file.DisplayPath == "broken.yaml");
        Assert.Multiple(
            () => Assert.Equal("a:   [1 ,2\nb :  3   \n", File.ReadAllText(broken)),
            () => Assert.False(brokenFile.WasWritten),
            () => Assert.Contains(brokenFile.RemainingProblems, problem => problem.RuleId == "syntax"),
            () => Assert.True(result.Files.Single(file => file.DisplayPath == "good.yaml").WasWritten),
            () => Assert.Equal(1, result.FilesChanged));
    }

    /// <summary>
    ///     Validates that files are written only when they changed, with their encoding, byte order mark, and
    ///     line endings kept, and that no temporary file is left behind.
    /// </summary>
    [Fact]
    public async Task FixingSubsystem_Files_AreWrittenOnlyWhenChangedAndKeepEncodingAndLineEndings()
    {
        // Arrange: a UTF-16 file with CRLF line endings that needs a fix, a UTF-8 file with a mark that needs none, and a plain UTF-8 file that needs a fix
        using var temp = new TempDirectory();
        var utf16 = new UnicodeEncoding(false, true);
        var cleanBytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes("a: \u00E9\r\n")).ToArray();
        var stamp = new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        await File.WriteAllBytesAsync(temp.Combine("utf16.yaml"), [.. utf16.GetPreamble(), .. utf16.GetBytes("a: \u00E9  \r\nb: 2\r\n")], TestContext.Current.CancellationToken);
        await File.WriteAllBytesAsync(temp.Combine("clean.yaml"), cleanBytes, TestContext.Current.CancellationToken);
        File.SetLastWriteTimeUtc(temp.Combine("clean.yaml"), stamp);
        temp.WriteFile("plain.yaml", Yaml.Lines("a: 1" + Yaml.Spaces(1)));
        var request = new FixFilesRequest { Settings = FixSupport.Only("trailing-spaces"), WorkingDirectory = temp.Path };

        // Act: fix the folder
        var result = await YamlFixer.FixFilesAsync(request, TestContext.Current.CancellationToken);

        // Assert: the encoded files are byte for byte what they should be, the clean file is untouched, and nothing else is in the folder
        Assert.Multiple(
            () => Assert.Equal([.. utf16.GetPreamble(), .. utf16.GetBytes("a: \u00E9\r\nb: 2\r\n")], File.ReadAllBytes(temp.Combine("utf16.yaml"))),
            () => Assert.Equal(cleanBytes, File.ReadAllBytes(temp.Combine("clean.yaml"))),
            () => Assert.Equal(stamp, File.GetLastWriteTimeUtc(temp.Combine("clean.yaml"))),
            () => Assert.Equal(Yaml.Lines("a: 1"), File.ReadAllText(temp.Combine("plain.yaml"))),
            () => Assert.Equal(["clean.yaml", "plain.yaml", "utf16.yaml"], Directory.GetFiles(temp.Path).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)),
            () => Assert.Equal([false, true, true], result.Files.OrderBy(file => file.DisplayPath, StringComparer.Ordinal).Select(file => file.WasWritten)),
            () => Assert.Equal(2, result.FilesChanged),
            () => Assert.Equal(3, result.FilesChecked));
    }

    /// <summary>
    ///     Validates that a dry run writes nothing, not even a time stamp, and reports what would be written.
    /// </summary>
    [Fact]
    public async Task FixingSubsystem_DryRun_WritesNothingAndReportsFixedTextAndDiff()
    {
        // Arrange: a file with a problem and an old time stamp, and a dry run request
        using var temp = new TempDirectory();
        var content = Yaml.Lines("a: 1" + Yaml.Spaces(2), "b: 2");
        var path = temp.WriteFile("a.yaml", content);
        var stamp = new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(path, stamp);
        var request = new FixFilesRequest { Settings = FixSupport.Only("trailing-spaces"), WorkingDirectory = temp.Path, WriteChanges = false };

        // Act: fix
        var result = await YamlFixer.FixFilesAsync(request, TestContext.Current.CancellationToken);

        // Assert: the file is as it was and the result has the fixed text and its diff
        var file = Assert.Single(result.Files);
        Assert.Multiple(
            () => Assert.Equal(content, File.ReadAllText(path)),
            () => Assert.Equal(stamp, File.GetLastWriteTimeUtc(path)),
            () => Assert.Equal(["a.yaml"], Directory.GetFiles(temp.Path).Select(p => Path.GetFileName(p))),
            () => Assert.Equal(Yaml.Lines("a: 1", "b: 2"), file.FixedText),
            () => Assert.False(file.WasWritten),
            () => Assert.Equal(1, result.FilesChanged),
            () => Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,2 +1,2 @@\n-a: 1  \n+a: 1\n b: 2\n", file.ToUnifiedDiff()));
    }

    /// <summary>
    ///     Validates that the directives of a document disable the fix of the rule they disable.
    /// </summary>
    [Fact]
    public void FixingSubsystem_Directives_DisableTheFixOfTheDisabledRule()
    {
        // Arrange: problems of two rules, each disabled once by a directive and once not
        var text = Yaml.Lines(
            "a:   1" + Yaml.Spaces(1) + "# yamllint disable-line rule:colons",
            "b:   2" + Yaml.Spaces(1),
            "# yamllint disable rule:trailing-spaces",
            "c: 3" + Yaml.Spaces(1),
            "# yamllint enable rule:trailing-spaces",
            "d: 4" + Yaml.Spaces(1));
        var settings = FixSupport.Only("colons").WithRule("trailing-spaces", RuleSettings.Enable());

        // Act: fix
        var fixedFile = FixSupport.FixChecked(text, settings);

        // Assert: only the problems that no directive disables were fixed
        Assert.Equal(
            Yaml.Lines(
                "a:   1" + Yaml.Spaces(1) + "# yamllint disable-line rule:colons",
                "b: 2",
                "# yamllint disable rule:trailing-spaces",
                "c: 3" + Yaml.Spaces(1),
                "# yamllint enable rule:trailing-spaces",
                "d: 4"),
            fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that a disable-file directive leaves the whole file alone, even a file that does not parse.
    /// </summary>
    [Fact]
    public void FixingSubsystem_DisableFileDirective_LeavesFileAlone()
    {
        // Arrange: a disabled file that has a syntax error and many problems
        var text = Yaml.Lines("# yamllint disable-file", "a:   [1 ,2" + Yaml.Spaces(2));

        // Act: fix with the default settings
        var fixedFile = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);

        // Assert: nothing happened and nothing is reported
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.Empty(fixedFile.RemainingProblems),
            () => Assert.Empty(fixedFile.AppliedFixes));
    }

    /// <summary>
    ///     Validates that the pass limit of the options is honored and reported, and that a run with enough passes finishes.
    /// </summary>
    /// <param name="maxPasses">The most passes allowed.</param>
    /// <param name="expectedPasses">The number of passes made.</param>
    /// <param name="expectedLimit">Whether the limit is reported.</param>
    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(2, 2, false)]
    [InlineData(10, 2, false)]
    public void FixingSubsystem_PassLimit_IsHonored(int maxPasses, int expectedPasses, bool expectedLimit)
    {
        // Arrange: a document that needs two passes
        var options = new FixOptions { MaxPasses = maxPasses };

        // Act: fix with the limit
        var fixedFile = YamlFixer.FixText(TwoPassDocument, "a.yaml", SpacesAndLength, options);

        // Assert: the passes made, the flag, and the problem that is left when the limit stopped the run
        Assert.Multiple(
            () => Assert.Equal(expectedPasses, fixedFile.PassCount),
            () => Assert.Equal(expectedLimit, fixedFile.ReachedPassLimit),
            () => Assert.Equal(expectedLimit ? ["line-length"] : [], fixedFile.RemainingProblems.Select(problem => problem.RuleId)));
    }

    /// <summary>
    ///     Validates that a lint run marks a problem as fixable exactly when a fix run fixes it, and never for a syntax problem: every
    ///     problem that is fixable has its rule among the applied or refused fixes, and every other problem is still there afterward.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="strict">Whether the settings also forbid flow collections, which has no fix.</param>
    [Theory]
    [InlineData("a: 1   \nb: 2\t\n", false)]
    [InlineData("a:   1\nb   : 2\n", false)]
    [InlineData("a: [1 ,2,3]\nb: { x: 1 }\n", false)]
    [InlineData("a: [1 ,2,3]\nb: { x: 1 }\n", true)]
    [InlineData("a: |\n  keep   \n  me\nb: 1   \n", false)]
    [InlineData("a: 1\n\n\n\n\nb: 2\n", false)]
    [InlineData("# one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen\na: 1\n", false)]
    [InlineData("---\na: 1\n---\nb: 2\n", false)]
    [InlineData("a: 1\nb: 2", false)]
    [InlineData("a: 1\r\nb: 2\r\n", false)]
    [InlineData("a: 1\n# comment\n  # indented\nb: 2\n", false)]
    [InlineData("- a\n-   b\n", false)]
    [InlineData("a: 1\n", false)]
    [InlineData("---\na: 1\n", false)]
    [InlineData("a: [1, 2\nb: 3   \n", false)]
    [InlineData("a: 1\n  b: 2   \n", false)]
    [InlineData("a: 'unterminated\n", true)]
    public void FixingSubsystem_FixableFlag_IsTrueExactlyForProblemsThatAreFixed(string text, bool strict)
    {
        // Arrange: settings, and the problems that a lint run reports
        var settings = strict
            ? YamlLintSettings.Default
                .WithRule("braces", RuleSettings.Enable(RuleLevel.Error, ("forbid", OptionValue.Boolean(true))))
                .WithRule("brackets", RuleSettings.Enable(RuleLevel.Warning, ("forbid", OptionValue.Boolean(true))))
            : YamlLintSettings.Default;
        var linted = YamlLinter.LintText(text, "a.yaml", settings).Problems;

        // Act: fix
        var fixedFile = FixSupport.FixChecked(text, settings);

        // Assert: fixable problems were fixed or refused, the others are still reported, and a problem is never fixable in a syntax error document
        var handled = fixedFile.AppliedFixes.Select(applied => applied.RuleId).Concat(fixedFile.RefusedFixes.Select(refused => refused.RuleId)).ToHashSet(StringComparer.Ordinal);
        Assert.Multiple(
            () => Assert.All(linted.Where(problem => problem.Fixable), problem => Assert.Contains(problem.RuleId, handled)),
            () => Assert.Equal(
                linted.Where(problem => !problem.Fixable).Select(problem => problem.RuleId).Order(StringComparer.Ordinal),
                fixedFile.RemainingProblems.Where(problem => !problem.Fixable).Select(problem => problem.RuleId).Order(StringComparer.Ordinal)),
            () => Assert.All(fixedFile.RemainingProblems.Where(problem => problem.Fixable), problem => Assert.Contains(fixedFile.RefusedFixes, refused => refused.RuleId == problem.RuleId)),
            () => Assert.All(
                linted.Where(problem => linted.Any(other => other.RuleId == "syntax")),
                problem => Assert.False(problem.Fixable)),
            () => Assert.Equal(!linted.Any(problem => problem.RuleId == "syntax") && linted.Any(problem => problem.Fixable), fixedFile.IsChanged || fixedFile.RefusedFixes.Count > 0));
    }

    /// <summary>
    ///     Validates that a lint run marks the problems of a document as fixable by the rule that has a fix for them, and
    ///     not those that no fix exists for.
    /// </summary>
    [Fact]
    public void FixingSubsystem_FixableFlag_DistinguishesFixableFromUnfixableProblems()
    {
        // Arrange: a forbidden flow mapping, a trailing space, and trailing spaces inside a block scalar
        var settings = FixSupport.Only("trailing-spaces")
            .WithRule("braces", RuleSettings.Enable(RuleLevel.Error, ("forbid", OptionValue.Boolean(true))));
        var text = Yaml.Lines("a: {b: 1}" + Yaml.Spaces(1), "c: |", "  keep" + Yaml.Spaces(1));

        // Act: lint
        var problems = YamlLinter.LintText(text, "a.yaml", settings).Problems;

        // Assert: only the forbidden flow mapping and the trailing spaces of the block scalar (data) are not fixable
        Assert.Equal(
            [("braces", 1, false), ("trailing-spaces", 1, true), ("trailing-spaces", 3, false)],
            problems.Select(problem => (problem.RuleId, problem.Line, problem.Fixable)));
    }

    /// <summary>
    ///     Validates that the fixer reports through the same problem type as a lint run, so that a fixed file that still has
    ///     problems shows the same problems that a lint run of the file would.
    /// </summary>
    [Fact]
    public async Task FixingSubsystem_RemainingProblems_AreWhatALintOfTheWrittenFileReports()
    {
        // Arrange: a file with a fixable problem and a problem that cannot be fixed
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", Yaml.Lines("a: {b: 1}" + Yaml.Spaces(1)));
        var settings = FixSupport.Only("trailing-spaces")
            .WithRule("braces", RuleSettings.Enable(RuleLevel.Warning, ("forbid", OptionValue.Boolean(true))));

        // Act: fix, then lint the file that was written
        var fixResult = await YamlFixer.FixFilesAsync(new FixFilesRequest { Settings = settings, WorkingDirectory = temp.Path }, TestContext.Current.CancellationToken);
        var lintResult = await YamlLinter.LintFilesAsync(new LintFilesRequest { Settings = settings, WorkingDirectory = temp.Path }, TestContext.Current.CancellationToken);

        // Assert: the problems are the same, with the same level and flag
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("a: {b: 1}"), File.ReadAllText(path)),
            () => Assert.Equal(lintResult.Problems, fixResult.RemainingProblems),
            () => Assert.Equal(1, fixResult.WarningCount),
            () => Assert.Equal(0, fixResult.ErrorCount));
    }

    /// <summary>
    ///     Validates that only the rules that the settings enable fix, with their options, and not for the paths that the ignore
    ///     patterns of a rule match.
    /// </summary>
    [Fact]
    public void FixingSubsystem_RuleSettingsAndIgnorePatterns_SelectWhatIsFixed()
    {
        // Arrange: a text with a trailing space and a wide gap after a colon, and settings that enable colons with a wider limit
        var text = Yaml.Lines("a:" + Yaml.Spaces(3) + "1" + Yaml.Spaces(1));
        var wide = FixSupport.Only("colons", ("max-spaces-after", OptionValue.Integer(3)));
        var narrow = FixSupport.Only("colons", ("max-spaces-after", OptionValue.Integer(1)));
        var ignoring = FixSupport.Only("trailing-spaces")
            .WithRule("colons", RuleSettings.Enable(RuleLevel.Error, ("max-spaces-after", OptionValue.Integer(1))) with { Ignore = IgnorePatternSet.Parse("generated/") });

        // Act: fix with each set of settings, and with the ignored path
        var withWideLimit = YamlFixer.FixText(text, "a.yaml", wide);
        var withNarrowLimit = YamlFixer.FixText(text, "a.yaml", narrow);
        var ignored = YamlFixer.FixText(text, "generated/a.yaml", ignoring);
        var notIgnored = YamlFixer.FixText(text, "src/a.yaml", ignoring);

        // Assert: trailing spaces are never fixed without their rule, the limit decides the gap, and the pattern skips one rule only
        Assert.Multiple(
            () => Assert.Equal(text, withWideLimit.FixedText),
            () => Assert.Equal(Yaml.Lines("a: 1" + Yaml.Spaces(1)), withNarrowLimit.FixedText),
            () => Assert.Equal(Yaml.Lines("a:" + Yaml.Spaces(3) + "1"), ignored.FixedText),
            () => Assert.Equal(Yaml.Lines("a: 1"), notIgnored.FixedText));
    }

    /// <summary>
    ///     Validates that a path that does not exist is a failure of the result while the other files are fixed.
    /// </summary>
    [Fact]
    public async Task FixingSubsystem_MissingPath_IsFailureAndOtherFilesAreFixed()
    {
        // Arrange: a missing path and a file with a problem
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", Yaml.Lines("a: 1" + Yaml.Spaces(1)));
        var request = new FixFilesRequest { Settings = FixSupport.Only("trailing-spaces"), WorkingDirectory = temp.Path, Paths = ["missing.yaml", "a.yaml"] };

        // Act: fix
        var result = await YamlFixer.FixFilesAsync(request, TestContext.Current.CancellationToken);

        // Assert: the failure is reported and the file is fixed
        var failure = Assert.Single(result.Failures);
        Assert.Multiple(
            () => Assert.Equal("missing.yaml", failure.Path),
            () => Assert.Equal(["a.yaml"], result.Files.Select(file => file.DisplayPath)),
            () => Assert.Equal(Yaml.Lines("a: 1"), File.ReadAllText(path)));
    }

    /// <summary>
    ///     Validates that a canceled token stops the run before a file is changed.
    /// </summary>
    [Fact]
    public async Task FixingSubsystem_CanceledToken_ThrowsOperationCanceledException()
    {
        // Arrange: a file with a problem and a token that is already canceled
        using var temp = new TempDirectory();
        var content = Yaml.Lines("a: 1" + Yaml.Spaces(1));
        var path = temp.WriteFile("a.yaml", content);
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        var request = new FixFilesRequest { Settings = FixSupport.Only("trailing-spaces"), WorkingDirectory = temp.Path };

        // Act and assert: the run is canceled and the file is as it was
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => YamlFixer.FixFilesAsync(request, source.Token));
        Assert.Equal(content, await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Validates that invalid rule options are reported together before a text or file is changed.
    /// </summary>
    [Fact]
    public void FixingSubsystem_InvalidRuleOptions_AreReportedBeforeAnyFileIsChanged()
    {
        // Arrange: settings with two invalid options
        var settings = FixSupport.Only("empty-lines", ("max", OptionValue.Integer(-5)))
            .WithRule("colons", RuleSettings.Enable(RuleLevel.Error, ("max-spaces-after", OptionValue.Text("many"))));

        // Act: fix a text and a request for files
        var textException = Assert.Throws<ArgumentException>(() => YamlFixer.FixText("a: 1\n", "a.yaml", settings));
        var filesException = Assert.Throws<ArgumentException>(
            () =>
            {
                _ = YamlFixer.FixFilesAsync(new FixFilesRequest { Settings = settings }, TestContext.Current.CancellationToken);
            });

        // Assert: both messages name every rule and option that is wrong
        Assert.Multiple(
            () => Assert.Contains("empty-lines", textException.Message, StringComparison.Ordinal),
            () => Assert.Contains("max-spaces-after", textException.Message, StringComparison.Ordinal),
            () => Assert.Equal(textException.Message, filesException.Message));
    }

    /// <summary>
    ///     Validates that the lists of a result cannot be changed by the caller of the run or by a consumer.
    /// </summary>
    [Fact]
    public async Task FixingSubsystem_Result_ListsCannotBeChanged()
    {
        // Arrange: the result of a run that has an applied fix and a remaining problem, and the paths of its request
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", Yaml.Lines("a: {b: 1}" + Yaml.Spaces(1)));
        var settings = FixSupport.Only("trailing-spaces")
            .WithRule("braces", RuleSettings.Enable(RuleLevel.Error, ("forbid", OptionValue.Boolean(true))));
        var paths = new List<string> { "a.yaml" };
        var request = new FixFilesRequest { Settings = settings, WorkingDirectory = temp.Path, Paths = paths };
        paths.Add("other.yaml");

        // Act: fix, and cast the lists of the result to mutable collections
        var result = await YamlFixer.FixFilesAsync(request, TestContext.Current.CancellationToken);
        var file = Assert.Single(result.Files);

        // Assert: the request kept its paths and no list of the result accepts a change
        Assert.Multiple(
            () => Assert.Equal(["a.yaml"], request.Paths),
            () => Assert.Throws<NotSupportedException>(() => ((IList<FixedFile>)result.Files).Clear()),
            () => Assert.Throws<NotSupportedException>(() => ((IList<LintProblem>)result.RemainingProblems).Clear()),
            () => Assert.Throws<NotSupportedException>(() => ((IList<AppliedFix>)file.AppliedFixes).Clear()),
            () => Assert.Throws<NotSupportedException>(() => ((IList<RefusedFix>)file.RefusedFixes).Clear()),
            () => Assert.Throws<NotSupportedException>(() => ((IList<LintProblem>)file.RemainingProblems).Clear()));
    }

    /// <summary>
    ///     Validates that an unsafe rule that declares a relaxation may put the keys in order or rewrite a value
    ///     while keeping the YAML 1.1 value, that a rule that does not is refused, that no rule may remove an
    ///     entry, and that a change of a value is refused whatever the rule declares.
    /// </summary>
    [Fact]
    public void FixingSubsystem_RuleRelaxations_AllowOnlyWhatTheRuleDeclares()
    {
        // Arrange: rules that rewrite a whole text, with and without the relaxation that the rewrite needs
        static FixOutcome Fix(string text, string replacement, DataRelaxation relaxation) =>
            DocumentFixer.Fix(
                "a.yaml",
                text,
                null,
                [FakeFixableRule.Configure(new FakeFixableRule(
                    "rewrite",
                    FixPhase.Layout,
                    relaxation,
                    (document, _) => document.Text == text
                        ? [RuleFix.Of(new RuleFinding(1, 1, "rewrite"), TextEdit.Replace(0, text.Length, replacement))]
                        : [],
                    relaxation == DataRelaxation.None ? FixSafety.Safe : FixSafety.Unsafe))],
                new FixOptions { UnsafeFixes = true },
                CancellationToken.None);

        // Act: reorder keys, rewrite a value, remove duplicate keys, and change a value
        var reordered = Fix("b: 2\na: 1\n", "a: 1\nb: 2\n", DataRelaxation.KeyOrder);
        var notDeclared = Fix("b: 2\na: 1\n", "a: 1\nb: 2\n", DataRelaxation.None);
        var rewritten = Fix("a: yes\n", "a: true\n", DataRelaxation.Yaml12Values);
        var firstRemoved = Fix("a: 1\na: 2\n", "a: 2\n", DataRelaxation.Yaml12Values | DataRelaxation.KeyOrder);
        var lastRemoved = Fix("a: 1\na: 2\n", "a: 1\n", DataRelaxation.Yaml12Values | DataRelaxation.KeyOrder);
        var changed = Fix("a: 1\n", "a: 2\n", DataRelaxation.Yaml12Values | DataRelaxation.KeyOrder);

        // Assert: only the declared differences are accepted
        Assert.Multiple(
            () => Assert.Equal("a: 1\nb: 2\n", reordered.Text),
            () => Assert.Equal("b: 2\na: 1\n", notDeclared.Text),
            () => Assert.Single(notDeclared.Refused),
            () => Assert.Equal("a: true\n", rewritten.Text),
            () => Assert.Equal("a: 1\na: 2\n", firstRemoved.Text),
            () => Assert.Equal("a: 1\na: 2\n", lastRemoved.Text),
            () => Assert.Equal("a: 1\n", changed.Text),
            () => Assert.Single(changed.Refused));
    }

    /// <summary>
    ///     Validates that the fix of a long line that would add a problem of another enabled rule is refused, with the
    ///     rule named in the reason, and the line stays as it was.
    /// </summary>
    [Fact]
    public void FixingSubsystem_LongLineFixThatWouldAddAProblem_IsRefusedWithTheRule()
    {
        // Arrange: a flow sequence whose break after a comma would be indented less than the indentation rule expects
        var text = Yaml.Lines(
            "---",
            "item:",
            "  children: [ReviewMark-PathHelpers-SafeCombine, ReviewMark-PathHelpers-NullRejection, "
                + "ReviewMark-PathHelpers-TraversalRejection]");
        var settings = YamlLintSettings.Default
            .WithRule("line-length", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(120))))
            .WithRule("indentation", RuleSettings.Enable(
                RuleLevel.Error, ("spaces", OptionValue.Integer(2)), ("indent-sequences", OptionValue.Boolean(true))));

        // Act: fix
        var fixedFile = FixSupport.FixChecked(text, settings);

        // Assert: the line is unchanged, and the refusal names the indentation rule
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.Equal(("line-length", 3), (refused.RuleId, refused.Line)),
            () => Assert.Equal("the fix would add a problem (indentation)", refused.Reason),
            () => Assert.Equal(["line-length"], fixedFile.RemainingProblems.Select(problem => problem.RuleId)));
    }
}
