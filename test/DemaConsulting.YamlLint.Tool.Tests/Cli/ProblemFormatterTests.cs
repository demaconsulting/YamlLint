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

using System.Text.Json;
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Tool.Cli;
using DemaConsulting.YamlLint.Tool.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tool.Tests.Cli;

/// <summary>
///     Unit tests for the ProblemFormatter class.
/// </summary>
[Collection("Sequential")]
public class ProblemFormatterTests
{
    /// <summary>
    ///     Gets a result with two files, an error and a warning in the first and an error in the second.
    /// </summary>
    private static LintResult TwoFileResult() =>
        new(
            [
                new LintProblem("a.yaml", 3, 1, RuleLevel.Error, "trailing-spaces", "trailing spaces"),
                new LintProblem("a.yaml", 12, 81, RuleLevel.Warning, "line-length", "line too long (95 > 80 characters)"),
                new LintProblem("dir/b.yaml", 1, 1, RuleLevel.Error, "syntax", "syntax error: bad")
            ],
            [],
            3);

    /// <summary>
    ///     Writes a report in a format and returns the console output with line feeds as line endings.
    /// </summary>
    /// <param name="sandbox">The sandbox that collects the output.</param>
    /// <param name="result">The result to report.</param>
    /// <param name="exitCode">The exit code to state.</param>
    /// <param name="failures">The failures to list, or none.</param>
    /// <param name="args">The command-line arguments that select format and options.</param>
    /// <returns>The output.</returns>
    private static string Report(
        LintSandbox sandbox,
        LintResult result,
        int exitCode,
        IReadOnlyList<ReportedFailure>? failures,
        params string[] args)
    {
        using var context = Context.Create(args);
        ProblemFormatter.Write(context, result, failures ?? [], exitCode);
        return sandbox.Output.ReplaceLineEndings("\n");
    }

    /// <summary>
    ///     Writes the report of a fix run and returns the console output with line feeds as line endings.
    /// </summary>
    /// <param name="sandbox">The sandbox that collects the output.</param>
    /// <param name="fix">The result of the fix run; its remaining problems are reported.</param>
    /// <param name="exitCode">The exit code to state.</param>
    /// <param name="args">The command-line arguments that select format and options.</param>
    /// <returns>The output.</returns>
    private static string ReportFix(LintSandbox sandbox, FixResult fix, int exitCode, params string[] args)
    {
        using var context = Context.Create(args);
        ProblemFormatter.Write(context, new LintResult(fix.RemainingProblems, [], fix.FilesChecked), [], exitCode, fix);
        return sandbox.Output.ReplaceLineEndings("\n");
    }

    /// <summary>
    ///     Gets a file that two applied fixes changed.
    /// </summary>
    /// <param name="path">The display path.</param>
    /// <param name="wasWritten">Whether the file was written.</param>
    /// <param name="passCount">The number of passes.</param>
    /// <param name="reachedPassLimit">Whether the pass limit was reached.</param>
    /// <returns>The file.</returns>
    private static FixedFile ChangedFile(
        string path,
        bool wasWritten,
        int passCount = 1,
        bool reachedPassLimit = false) =>
        new(
            path,
            "---\nkey: value  \n#c\n",
            "---\nkey: value\n# c\n",
            passCount,
            reachedPassLimit,
            [
                new AppliedFix("trailing-spaces", 2, 11, "trailing spaces", 1),
                new AppliedFix("comments", 3, 2, "missing starting space in comment", 1)
            ],
            [],
            [],
            wasWritten);

    /// <summary>
    ///     Test that the standard format groups problems by file and ends with a summary and rule help hints.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_StandardFormat_GroupsByFileWithSummaryAndRuleHelp()
    {
        // Arrange: a result with two files
        using var sandbox = new LintSandbox();

        // Act: execute the operation being tested
        var output = Report(sandbox, TwoFileResult(), 1, null);

        // Assert: files, aligned columns, summary, and one help command per distinct rule
        const string expected =
            "a.yaml\n" +
            "  3:1    error    trailing spaces  (trailing-spaces)\n" +
            "  12:81  warning  line too long (95 > 80 characters)  (line-length)\n" +
            "\n" +
            "dir/b.yaml\n" +
            "  1:1  error    syntax error: bad  (syntax)\n" +
            "\n" +
            "3 problems: 2 errors, 1 warning in 2 files\n" +
            "Rule help: yamllint help line-length, yamllint help syntax, yamllint help trailing-spaces\n" +
            "All help topics: yamllint help\n";
        Assert.Equal(expected, output);
    }

    /// <summary>
    ///     Test that the standard format writes nothing for a clean run.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_StandardFormatWithoutProblems_WritesNothing()
    {
        // Arrange: a result without problems
        using var sandbox = new LintSandbox();

        // Act: execute the operation being tested
        var output = Report(sandbox, new LintResult([], [], 4), 0, null);

        // Assert: nothing is printed
        Assert.Equal(string.Empty, output);
    }

    /// <summary>
    ///     Test that the summary uses the singular for one problem, one error, and one file.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_StandardFormatSingleProblem_UsesSingularNouns()
    {
        // Arrange: a result with one problem
        using var sandbox = new LintSandbox();
        var result = new LintResult(
            [new LintProblem("a.yaml", 1, 1, RuleLevel.Error, "trailing-spaces", "trailing spaces")], [], 1);

        // Act: execute the operation being tested
        var output = Report(sandbox, result, 1, null);

        // Assert: the summary line is in the singular
        Assert.Contains("1 problem: 1 error, 0 warnings in 1 file\n", output);
        Assert.Contains("Rule help: yamllint help trailing-spaces\n", output);
    }

    /// <summary>
    ///     Test that a message with a line break stays on one line in the standard and parsable formats.
    /// </summary>
    /// <param name="format">The format name.</param>
    [Theory]
    [InlineData("standard")]
    [InlineData("parsable")]
    public void ProblemFormatter_Write_MessageWithLineBreaks_StaysOnOneLine(string format)
    {
        // Arrange: a message with a CRLF and a LF
        using var sandbox = new LintSandbox();
        var result = new LintResult(
            [new LintProblem("a.yaml", 1, 1, RuleLevel.Error, "syntax", "first\r\nsecond\nthird")], [], 1);

        // Act: execute the operation being tested
        var output = Report(sandbox, result, 1, null, "-f", format);

        // Assert: the line breaks became spaces
        Assert.Contains("first second third", output);
    }

    /// <summary>
    ///     Test that the parsable format writes one machine-readable line per problem and nothing else.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_ParsableFormat_WritesOneLinePerProblem()
    {
        // Arrange: a result with two files
        using var sandbox = new LintSandbox();

        // Act: execute the operation being tested
        var output = Report(sandbox, TwoFileResult(), 1, null, "--format", "parsable");

        // Assert: exactly the documented line shape, with no summary or hints
        const string expected =
            "a.yaml:3:1: [error] trailing spaces (trailing-spaces)\n" +
            "a.yaml:12:81: [warning] line too long (95 > 80 characters) (line-length)\n" +
            "dir/b.yaml:1:1: [error] syntax error: bad (syntax)\n";
        Assert.Equal(expected, output);
    }

    /// <summary>
    ///     Test that the GitHub format writes workflow commands with the rule as title.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_GitHubFormat_WritesAnnotationPerProblem()
    {
        // Arrange: a result with two files
        using var sandbox = new LintSandbox();

        // Act: execute the operation being tested
        var output = Report(sandbox, TwoFileResult(), 1, null, "-f", "github");

        // Assert: error and warning commands with file, line, column, and title
        const string expected =
            "::error file=a.yaml,line=3,col=1,title=trailing-spaces::trailing spaces (trailing-spaces)\n" +
            "::warning file=a.yaml,line=12,col=81,title=line-length::line too long (95 > 80 characters) (line-length)\n" +
            "::error file=dir/b.yaml,line=1,col=1,title=syntax::syntax error: bad (syntax)\n";
        Assert.Equal(expected, output);
    }

    /// <summary>
    ///     Test that the GitHub format escapes the file name and the message.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_GitHubFormatWithSpecialCharacters_EscapesPropertiesAndData()
    {
        // Arrange: a file name with separators of properties and a message with a percent sign and a line break
        using var sandbox = new LintSandbox();
        var result = new LintResult(
            [new LintProblem("dir/a,b:c.yaml", 2, 3, RuleLevel.Error, "syntax", "100% bad\r\n next, line: here")], [], 1);

        // Act: execute the operation being tested
        var output = Report(sandbox, result, 1, null, "-f", "github");

        // Assert: properties escape the colon and comma too; data escapes only percent and line breaks
        Assert.Equal(
            "::error file=dir/a%2Cb%3Ac.yaml,line=2,col=3,title=syntax::" +
            "100%25 bad%0D%0A next, line: here (syntax)\n",
            output);
    }

    /// <summary>
    ///     Test the escaping of workflow command data and properties.
    /// </summary>
    /// <param name="value">The text to escape.</param>
    /// <param name="expectedData">The expected data escape.</param>
    /// <param name="expectedProperty">The expected property escape.</param>
    [Theory]
    [InlineData("plain", "plain", "plain")]
    [InlineData("50%", "50%25", "50%25")]
    [InlineData("a\rb\nc", "a%0Db%0Ac", "a%0Db%0Ac")]
    [InlineData("a:b,c", "a:b,c", "a%3Ab%2Cc")]
    [InlineData("%3A", "%253A", "%253A")]
    public void ProblemFormatter_Escape_SpecialCharacters_ProducesPercentEncoding(
        string value,
        string expectedData,
        string expectedProperty)
    {
        // Act: execute the operations being tested
        var data = ProblemFormatter.EscapeData(value);
        var property = ProblemFormatter.EscapeProperty(value);

        // Assert: the percent sign is escaped first, so escapes are not escaped twice
        Assert.Equal(expectedData, data);
        Assert.Equal(expectedProperty, property);
    }

    /// <summary>
    ///     Test that the colon and the comma are escaped in the properties of a workflow command and not in its data,
    ///     while the characters that both escape are escaped in both.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Escape_PropertyAndDataCharacters_EscapeColonAndCommaOnlyInProperties()
    {
        // Arrange: a text with the characters that only properties escape and the one that both escape
        const string value = "a:b,c%";

        // Act: execute the operations being tested
        var property = ProblemFormatter.EscapeProperty(value);
        var data = ProblemFormatter.EscapeData(value);

        // Assert: the property escapes all three, the data only the percent sign
        Assert.Equal("a%3Ab%2Cc%25", property);
        Assert.Equal("a:b,c%25", data);
    }

    /// <summary>
    ///     Test that the JSON format is one object with the documented fields and a help command per problem.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_JsonFormat_WritesSummaryProblemsAndHelpCommands()
    {
        // Arrange: a result with two files, and strict mode
        using var sandbox = new LintSandbox();

        // Act: execute the operation being tested
        var output = Report(sandbox, TwoFileResult(), 2, null, "-f", "json", "--strict");

        // Assert: the output parses and has every documented field
        using var document = JsonDocument.Parse(output);
        var root = document.RootElement;
        Assert.Equal("yamllint", root.GetProperty("tool").GetString());
        Assert.Equal(Program.Version, root.GetProperty("version").GetString());

        var summary = root.GetProperty("summary");
        Assert.Equal(3, summary.GetProperty("filesChecked").GetInt32());
        Assert.Equal(2, summary.GetProperty("errors").GetInt32());
        Assert.Equal(1, summary.GetProperty("warnings").GetInt32());
        Assert.Equal(0, summary.GetProperty("failures").GetInt32());
        Assert.Equal(2, summary.GetProperty("exitCode").GetInt32());
        Assert.True(summary.GetProperty("strict").GetBoolean());

        var problems = root.GetProperty("problems");
        Assert.Equal(3, problems.GetArrayLength());
        var second = problems[1];
        Assert.Equal("a.yaml", second.GetProperty("file").GetString());
        Assert.Equal(12, second.GetProperty("line").GetInt32());
        Assert.Equal(81, second.GetProperty("column").GetInt32());
        Assert.Equal("warning", second.GetProperty("level").GetString());
        Assert.Equal("line-length", second.GetProperty("rule").GetString());
        Assert.Equal("line too long (95 > 80 characters)", second.GetProperty("message").GetString());
        Assert.Equal("yamllint help line-length", second.GetProperty("helpCommand").GetString());
        Assert.Equal("yamllint help syntax", problems[2].GetProperty("helpCommand").GetString());

        Assert.Equal(0, root.GetProperty("failures").GetArrayLength());
        Assert.Equal("yamllint help", root.GetProperty("help").GetProperty("index").GetString());
        Assert.Equal("yamllint help rules", root.GetProperty("help").GetProperty("rules").GetString());
    }

    /// <summary>
    ///     Test that the JSON format states for every problem whether a fix exists.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_JsonFormat_StatesFixablePerProblem()
    {
        // Arrange: one problem that has a fix and two that have not
        using var sandbox = new LintSandbox();
        var result = new LintResult(
            [
                new LintProblem("a.yaml", 1, 1, RuleLevel.Error, "trailing-spaces", "trailing spaces", true),
                new LintProblem("a.yaml", 2, 1, RuleLevel.Error, "braces", "forbidden flow mapping", false),
                new LintProblem("a.yaml", 3, 1, RuleLevel.Error, "syntax", "syntax error: bad")
            ],
            [],
            1);

        // Act: execute the operation being tested
        var output = Report(sandbox, result, 1, null, "-f", "json");

        // Assert: every problem has a boolean, true only where the problem has a fix, and the default is false
        using var document = JsonDocument.Parse(output);
        var problems = document.RootElement.GetProperty("problems").EnumerateArray().ToList();
        Assert.Equal(
            [JsonValueKind.True, JsonValueKind.False, JsonValueKind.False],
            problems.Select(problem => problem.GetProperty("fixable").ValueKind));
    }

    /// <summary>
    ///     Test that a lint report has no fix object.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_JsonFormatWithoutFixResult_HasNoFixObject()
    {
        // Arrange: a result of a lint run
        using var sandbox = new LintSandbox();

        // Act: execute the operation being tested
        var output = Report(sandbox, TwoFileResult(), 1, null, "-f", "json");

        // Assert: the object is only part of the report of a fix run
        using var document = JsonDocument.Parse(output);
        Assert.False(document.RootElement.TryGetProperty("fix", out _));
    }

    /// <summary>
    ///     Test that the fix object lists the files that changed or had a refused fix, and counts them.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_JsonFormatWithFixResult_WritesFixObjectWithChangedAndRefusedFiles()
    {
        // Arrange: a changed and written file, an unchanged file, and an unchanged file with a refused fix
        using var sandbox = new LintSandbox();
        var fix = new FixResult(
            [
                ChangedFile("a.yaml", wasWritten: true, passCount: 2, reachedPassLimit: true),
                new FixedFile("clean.yaml", "x: 1\n", "x: 1\n", 0, false, [], [], []),
                new FixedFile(
                    "refused.yaml",
                    "x: 1\n",
                    "x: 1\n",
                    0,
                    false,
                    [],
                    [new RefusedFix("document-start", 4, 2, "found forbidden document start", "it changes the data")],
                    [])
            ],
            []);

        // Act: execute the operation being tested
        var output = ReportFix(sandbox, fix, 0, "-f", "json", "--fix");

        // Assert: the totals count the change, and the unchanged clean file is left out
        using var document = JsonDocument.Parse(output);
        var root = document.RootElement.GetProperty("fix");
        Assert.False(root.GetProperty("dryRun").GetBoolean());
        Assert.Equal(1, root.GetProperty("filesChanged").GetInt32());
        Assert.Equal(2, root.GetProperty("applied").GetInt32());
        Assert.Equal(3, document.RootElement.GetProperty("summary").GetProperty("filesChecked").GetInt32());

        var files = root.GetProperty("files").EnumerateArray().ToList();
        Assert.Equal(["a.yaml", "refused.yaml"], files.Select(file => file.GetProperty("file").GetString()));

        var changed = files[0];
        Assert.True(changed.GetProperty("changed").GetBoolean());
        Assert.True(changed.GetProperty("written").GetBoolean());
        Assert.Equal(2, changed.GetProperty("applied").GetInt32());
        Assert.Equal(2, changed.GetProperty("passes").GetInt32());
        Assert.True(changed.GetProperty("reachedPassLimit").GetBoolean());
        Assert.Equal(0, changed.GetProperty("refused").GetArrayLength());
        Assert.False(changed.TryGetProperty("diff", out _));

        var refusedFile = files[1];
        Assert.False(refusedFile.GetProperty("changed").GetBoolean());
        Assert.False(refusedFile.GetProperty("written").GetBoolean());
        var refused = Assert.Single(refusedFile.GetProperty("refused").EnumerateArray());
        Assert.Equal("document-start", refused.GetProperty("rule").GetString());
        Assert.Equal(4, refused.GetProperty("line").GetInt32());
        Assert.Equal(2, refused.GetProperty("column").GetInt32());
        Assert.Equal("found forbidden document start", refused.GetProperty("message").GetString());
        Assert.Equal("it changes the data", refused.GetProperty("reason").GetString());
    }

    /// <summary>
    ///     Test that the fix object of a dry run carries the unified diff of each changed file and escapes it.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_JsonFormatWithDryRunFixResult_WritesDiffOfChangedFiles()
    {
        // Arrange: a changed file whose name and text need JSON escapes
        using var sandbox = new LintSandbox();
        var fix = new FixResult(
            [
                new FixedFile(
                    "dir/\"q\" \\ a.yaml",
                    "k: \"v\"  \n",
                    "k: \"v\"\n",
                    1,
                    false,
                    [new AppliedFix("trailing-spaces", 1, 7, "trailing spaces", 1)],
                    [],
                    [])
            ],
            []);

        // Act: execute the operation being tested
        var output = ReportFix(sandbox, fix, 1, "-f", "json", "--fix", "--dry-run");

        // Assert: the dry run is stated, the file is not written, and the diff round-trips through JSON
        using var document = JsonDocument.Parse(output);
        var root = document.RootElement.GetProperty("fix");
        Assert.True(root.GetProperty("dryRun").GetBoolean());
        var file = Assert.Single(root.GetProperty("files").EnumerateArray());
        Assert.Equal("dir/\"q\" \\ a.yaml", file.GetProperty("file").GetString());
        Assert.False(file.GetProperty("written").GetBoolean());
        Assert.Equal(
            fix.Files[0].ToUnifiedDiff(),
            file.GetProperty("diff").GetString());
        Assert.Contains("-k: \"v\"  \n", file.GetProperty("diff").GetString());
        Assert.Contains("\\\"q\\\" \\\\ a.yaml", output);
        Assert.DoesNotContain("\r", sandbox.Output.TrimEnd());
    }

    /// <summary>
    ///     Test that a fix result does not change the text formats, which print the remaining problems only.
    /// </summary>
    /// <param name="format">The format name.</param>
    [Theory]
    [InlineData("standard")]
    [InlineData("parsable")]
    [InlineData("github")]
    public void ProblemFormatter_Write_TextFormatWithFixResult_PrintsSameAsWithout(string format)
    {
        // Arrange: the output of a report without a fix result
        string expected;
        using (var plain = new LintSandbox())
        {
            expected = Report(plain, TwoFileResult(), 1, null, "-f", format);
        }

        using var sandbox = new LintSandbox();
        var fix = new FixResult([ChangedFile("a.yaml", wasWritten: true)], []);

        // Act: execute the operation being tested with a fix result
        using var context = Context.Create(["-f", format, "--fix"]);
        ProblemFormatter.Write(context, TwoFileResult(), [], 1, fix);

        // Assert: the report is the same text
        Assert.NotEqual(string.Empty, expected);
        Assert.Equal(expected, sandbox.Output.ReplaceLineEndings("\n"));
    }

    /// <summary>
    ///     Test that the JSON format keeps readable characters in messages and uses line feeds.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_JsonFormat_KeepsReadableCharactersInMessages()
    {
        // Arrange: a message with characters that the default JSON encoder would escape
        using var sandbox = new LintSandbox();
        var result = new LintResult(
            [new LintProblem("a.yaml", 1, 81, RuleLevel.Error, "line-length", "line too long (81 > 80 characters)")], [], 1);

        // Act: execute the operation being tested
        var output = Report(sandbox, result, 1, null, "-f", "json");

        // Assert: the angle bracket is not a \u003E escape, and no carriage return is written inside the object
        Assert.Contains("(81 > 80 characters)", output);
        Assert.DoesNotContain("\r", sandbox.Output.TrimEnd());
    }

    /// <summary>
    ///     Test that the JSON format lists failures and leaves out the position that is unknown.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_JsonFormatWithFailures_ListsFailuresWithOptionalPositions()
    {
        // Arrange: a configuration failure with a position and a file failure without
        using var sandbox = new LintSandbox();
        ReportedFailure[] failures =
        [
            new(ReportedFailure.ConfigurationKind, ".yamllint.yaml", 3, 5, "unknown rule"),
            new(ReportedFailure.FileKind, "missing.yaml", null, null, "no such file or directory")
        ];

        // Act: execute the operation being tested
        var output = Report(sandbox, new LintResult([], [], 0), 1, failures, "-f", "json");

        // Assert: both failures are listed, and the unknown position is omitted
        using var document = JsonDocument.Parse(output);
        var list = document.RootElement.GetProperty("failures");
        Assert.Equal(2, list.GetArrayLength());
        Assert.Equal(2, document.RootElement.GetProperty("summary").GetProperty("failures").GetInt32());
        Assert.Equal("configuration", list[0].GetProperty("kind").GetString());
        Assert.Equal(".yamllint.yaml", list[0].GetProperty("file").GetString());
        Assert.Equal(3, list[0].GetProperty("line").GetInt32());
        Assert.Equal(5, list[0].GetProperty("column").GetInt32());
        Assert.Equal("file", list[1].GetProperty("kind").GetString());
        Assert.False(list[1].TryGetProperty("line", out _));
        Assert.False(list[1].TryGetProperty("column", out _));
        Assert.Equal("no such file or directory", list[1].GetProperty("message").GetString());
    }

    /// <summary>
    ///     Test that the JSON format is a complete object when there are no problems.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_JsonFormatWithoutProblems_WritesCompleteObject()
    {
        // Arrange: a clean result
        using var sandbox = new LintSandbox();

        // Act: execute the operation being tested
        var output = Report(sandbox, new LintResult([], [], 5), 0, null, "-f", "json");

        // Assert: valid JSON with empty arrays and the counts
        using var document = JsonDocument.Parse(output);
        Assert.Equal(0, document.RootElement.GetProperty("problems").GetArrayLength());
        Assert.Equal(5, document.RootElement.GetProperty("summary").GetProperty("filesChecked").GetInt32());
        Assert.Equal(0, document.RootElement.GetProperty("summary").GetProperty("exitCode").GetInt32());
        Assert.False(document.RootElement.GetProperty("summary").GetProperty("strict").GetBoolean());
    }

    /// <summary>
    ///     Test that no-warnings leaves warnings out of every format, including the summary counts.
    /// </summary>
    /// <param name="format">The format name.</param>
    [Theory]
    [InlineData("standard")]
    [InlineData("parsable")]
    [InlineData("github")]
    [InlineData("json")]
    public void ProblemFormatter_Write_NoWarnings_OmitsWarnings(string format)
    {
        // Arrange: a result with an error and a warning
        using var sandbox = new LintSandbox();

        // Act: execute the operation being tested
        var output = Report(sandbox, TwoFileResult(), 1, null, "-f", format, "--no-warnings");

        // Assert: the warning is gone and the rest is still reported
        Assert.DoesNotContain("line-length", output);
        Assert.Contains("trailing-spaces", output);
        if (format == "standard")
        {
            Assert.Contains("2 problems: 2 errors, 0 warnings in 2 files", output);
        }

        if (format == "json")
        {
            using var document = JsonDocument.Parse(output);
            Assert.Equal(0, document.RootElement.GetProperty("summary").GetProperty("warnings").GetInt32());
            Assert.Equal(2, document.RootElement.GetProperty("problems").GetArrayLength());
        }
    }

    /// <summary>
    ///     Test that a result with only warnings prints nothing in the standard format with no-warnings.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_OnlyWarningsWithNoWarnings_WritesNothing()
    {
        // Arrange: a result with only a warning
        using var sandbox = new LintSandbox();
        var result = new LintResult(
            [new LintProblem("a.yaml", 1, 81, RuleLevel.Warning, "line-length", "line too long (90 > 80 characters)")], [], 1);

        // Act: execute the operation being tested
        var output = Report(sandbox, result, 0, null, "--no-warnings");

        // Assert: nothing is printed
        Assert.Equal(string.Empty, output);
    }

    /// <summary>
    ///     Test that the help hints name every distinct rule once, and the JSON help command names the rule.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_RepeatedRule_HintsNameRuleOnce()
    {
        // Arrange: two problems of the same rule
        using var sandbox = new LintSandbox();
        var result = new LintResult(
            [
                new LintProblem("a.yaml", 1, 1, RuleLevel.Error, "trailing-spaces", "trailing spaces"),
                new LintProblem("a.yaml", 2, 1, RuleLevel.Error, "trailing-spaces", "trailing spaces")
            ],
            [],
            1);

        // Act: execute the operation being tested
        var output = Report(sandbox, result, 1, null);

        // Assert: one hint for the rule, and the pointer to all topics
        Assert.Contains("Rule help: yamllint help trailing-spaces\n", output);
        Assert.Equal(1, output.Split("yamllint help trailing-spaces").Length - 1);
        Assert.Contains("All help topics: yamllint help", output);
    }

    /// <summary>
    ///     Test that the file list is written one display path per line.
    /// </summary>
    [Fact]
    public void ProblemFormatter_WriteFileList_StandardFormat_WritesOnePathPerLine()
    {
        // Arrange: two selected files
        using var sandbox = new LintSandbox();
        using var context = Context.Create(["--list-files"]);
        SelectedFile[] files = [new("/x/a.yaml", "a.yaml"), new("/x/sub/b.yml", "sub/b.yml")];

        // Act: execute the operation being tested
        ProblemFormatter.WriteFileList(context, files);

        // Assert: the display paths are listed
        Assert.Equal("a.yaml\nsub/b.yml\n", sandbox.Output.ReplaceLineEndings("\n"));
    }

    /// <summary>
    ///     Test that the file list is a JSON array of display paths in the JSON format.
    /// </summary>
    [Fact]
    public void ProblemFormatter_WriteFileList_JsonFormat_WritesJsonArray()
    {
        // Arrange: two selected files
        using var sandbox = new LintSandbox();
        using var context = Context.Create(["--list-files", "-f", "json"]);
        SelectedFile[] files = [new("/x/a.yaml", "a.yaml"), new("/x/sub/b.yml", "sub/b.yml")];

        // Act: execute the operation being tested
        ProblemFormatter.WriteFileList(context, files);

        // Assert: a JSON array of the display paths
        using var document = JsonDocument.Parse(sandbox.Output);
        Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
        Assert.Equal(["a.yaml", "sub/b.yml"], document.RootElement.EnumerateArray().Select(e => e.GetString()));
    }

    /// <summary>
    ///     Test that the rule help command names the tool, the help command, and the rule.
    /// </summary>
    [Fact]
    public void ProblemFormatter_RuleHelpCommand_RuleId_ReturnsHelpCommand()
    {
        // Act: execute the operation being tested
        var command = ProblemFormatter.RuleHelpCommand("line-length");

        // Assert: the command is one the help card resolver answers
        Assert.Equal("yamllint help line-length", command);
    }

    /// <summary>
    ///     Test that null arguments are rejected.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Write_NullArguments_ThrowsArgumentNullException()
    {
        // Arrange: a context
        using var context = Context.Create([]);
        var result = new LintResult([], [], 0);

        // Act & Assert: every argument is checked
        Assert.Throws<ArgumentNullException>(() => ProblemFormatter.Write(null!, result, [], 0));
        Assert.Throws<ArgumentNullException>(() => ProblemFormatter.Write(context, null!, [], 0));
        Assert.Throws<ArgumentNullException>(() => ProblemFormatter.Write(context, result, null!, 0));
        Assert.Throws<ArgumentNullException>(() => ProblemFormatter.WriteFileList(null!, []));
        Assert.Throws<ArgumentNullException>(() => ProblemFormatter.WriteFileList(context, null!));
    }

    /// <summary>
    ///     Test that the helper methods reject null text.
    /// </summary>
    [Fact]
    public void ProblemFormatter_Helpers_NullText_ThrowsArgumentNullException()
    {
        // Act & Assert: each helper checks its text
        Assert.Throws<ArgumentNullException>(() => ProblemFormatter.RuleHelpCommand(null!));
        Assert.Throws<ArgumentNullException>(() => ProblemFormatter.EscapeData(null!));
        Assert.Throws<ArgumentNullException>(() => ProblemFormatter.EscapeProperty(null!));
    }
}
