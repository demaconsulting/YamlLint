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

using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;

namespace DemaConsulting.YamlLint.Tool.Cli;

/// <summary>
///     Writes the problems of a lint run to the output of a <see cref="Context"/> in the format that the
///     context selects with <c>--format</c>.
/// </summary>
/// <remarks>
///     The unit only formats: it decides nothing about what is a problem. The formats are described in the
///     ProblemFormatter design. Stateless and thread-safe; all output goes through the context.
/// </remarks>
internal static class ProblemFormatter
{
    /// <summary>
    ///     The width of the level column in the standard format, which fits <c>warning</c>.
    /// </summary>
    private const int LevelWidth = 7;

    /// <summary>
    ///     Writes the report of a lint run.
    /// </summary>
    /// <param name="context">The context that receives the output and holds the format, <c>--no-warnings</c>, and <c>--strict</c>.</param>
    /// <param name="result">The result of the run; its problems are reported.</param>
    /// <param name="failures">
    ///     The failures to list in the JSON report. The text formats do not print them; the caller reports them
    ///     as errors. The failures of <paramref name="result"/> are not read, so that the caller decides what
    ///     is a failure.
    /// </param>
    /// <param name="exitCode">The exit code of the run, which the JSON report states.</param>
    /// <param name="fix">
    ///     The result of a fix run, which the JSON report describes in its <c>fix</c> object; <see langword="null"/>
    ///     for a lint run, which has no such object.
    /// </param>
    /// <remarks>
    ///     A run without problems writes nothing in the text formats and a complete object in the JSON format.
    ///     With <c>--no-warnings</c> the warnings are left out of the report, the summary, and the hints.
    ///     The JSON report lists, for every problem, whether a plain <c>--fix</c> has a fix for it (<c>fixable</c>)
    ///     and whether only <c>--unsafe-fixes</c> has one (<c>unsafeFixable</c>).
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/>, <paramref name="result"/>, or <paramref name="failures"/> is <see langword="null"/>.</exception>
    public static void Write(
        Context context,
        LintResult result,
        IReadOnlyList<ReportedFailure> failures,
        int exitCode,
        FixResult? fix = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(failures);

        // Warnings are left out entirely when they are not wanted
        var problems = result.Problems
            .Where(problem => !(context.NoWarnings && problem.Level == RuleLevel.Warning))
            .ToList();

        switch (context.Format)
        {
            case OutputFormat.Standard:
                WriteStandard(context, problems);
                break;

            case OutputFormat.Parsable:
                WriteParsable(context, problems);
                break;

            case OutputFormat.GitHub:
                WriteGitHub(context, problems);
                break;

            case OutputFormat.Json:
                WriteJson(context, problems, result.FilesChecked, failures, exitCode, fix);
                break;

            default:
                throw new InvalidOperationException($"Unsupported output format '{context.Format}'.");
        }
    }

    /// <summary>
    ///     Writes the files that would be linted: one display path per line, or a JSON array of the paths.
    /// </summary>
    /// <param name="context">The context that receives the output and holds the format.</param>
    /// <param name="files">The selected files, in selection order.</param>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public static void WriteFileList(Context context, IReadOnlyList<SelectedFile> files)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(files);

        if (context.Format == OutputFormat.Json)
        {
            var buffer = new ArrayBufferWriter<byte>();
            using (var writer = CreateJsonWriter(buffer))
            {
                writer.WriteStartArray();
                foreach (var file in files)
                {
                    writer.WriteStringValue(file.DisplayPath);
                }

                writer.WriteEndArray();
            }

            context.WriteLine(Encoding.UTF8.GetString(buffer.WrittenSpan));
            return;
        }

        foreach (var file in files)
        {
            context.WriteLine(file.DisplayPath);
        }
    }

    /// <summary>
    ///     Gets the command that shows the help of a rule.
    /// </summary>
    /// <param name="ruleId">The rule identifier, such as <c>line-length</c> or <c>syntax</c>.</param>
    /// <returns>The command, such as <c>yamllint help line-length</c>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="ruleId"/> is <see langword="null"/>.</exception>
    public static string RuleHelpCommand(string ruleId)
    {
        ArgumentNullException.ThrowIfNull(ruleId);
        return $"{HelpCommand.ToolName} help {ruleId}";
    }

    /// <summary>
    ///     Escapes the data (the message) of a GitHub Actions workflow command.
    /// </summary>
    /// <param name="value">The text to escape.</param>
    /// <returns>The text with <c>%</c>, carriage returns, and line feeds replaced by their <c>%XX</c> forms.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static string EscapeData(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Replace("%", "%25", StringComparison.Ordinal)
            .Replace("\r", "%0D", StringComparison.Ordinal)
            .Replace("\n", "%0A", StringComparison.Ordinal);
    }

    /// <summary>
    ///     Escapes a property value of a GitHub Actions workflow command.
    /// </summary>
    /// <param name="value">The text to escape.</param>
    /// <returns>The text escaped as data, and with <c>:</c> and <c>,</c> replaced by their <c>%XX</c> forms.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static string EscapeProperty(string value) =>
        EscapeData(value)
            .Replace(":", "%3A", StringComparison.Ordinal)
            .Replace(",", "%2C", StringComparison.Ordinal);

    /// <summary>
    ///     Writes the standard format: the problems grouped by file, a summary, and the rule help hints.
    /// </summary>
    /// <param name="context">The context that receives the output.</param>
    /// <param name="problems">The problems to report.</param>
    private static void WriteStandard(Context context, List<LintProblem> problems)
    {
        // A clean run prints nothing
        if (problems.Count == 0)
        {
            return;
        }

        // GroupBy keeps the order in which the files first appear, which is the order they were checked
        var groups = problems.GroupBy(problem => problem.FilePath, StringComparer.Ordinal).ToList();
        foreach (var group in groups)
        {
            context.WriteLine(group.Key);
            var positions = group.Select(problem => $"{problem.Line}:{problem.Column}").ToList();
            var width = positions.Max(position => position.Length);
            var index = 0;
            foreach (var problem in group)
            {
                context.WriteLine(
                    $"  {positions[index++].PadRight(width)}  {LevelName(problem.Level).PadRight(LevelWidth)}  " +
                    $"{SingleLine(problem.Message)}  ({problem.RuleId})");
            }

            context.WriteLine(string.Empty);
        }

        var errors = problems.Count(problem => problem.Level == RuleLevel.Error);
        var warnings = problems.Count - errors;
        context.WriteLine(
            $"{Count(problems.Count, "problem")}: {Count(errors, "error")}, {Count(warnings, "warning")} " +
            $"in {Count(groups.Count, "file")}");

        // Tell the reader about the problems that only an unsafe fix could remove
        var unsafeFixable = problems.Count(problem => problem.UnsafeFixable);
        if (unsafeFixable > 0)
        {
            var command = context.Fix ? "--unsafe-fixes" : "--fix --unsafe-fixes";
            context.WriteLine(
                $"{Count(unsafeFixable, "problem")} can {(context.Fix ? "also " : string.Empty)}be fixed with {command} " +
                "(changes how a value is written or the order of keys; review the result)");
        }

        // Point the reader, who may be an AI agent, at the help of every rule that was reported
        var rules = problems.Select(problem => problem.RuleId).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
        context.WriteLine($"Rule help: {string.Join(", ", rules.Select(RuleHelpCommand))}");
        context.WriteLine($"All help topics: {HelpCommand.ToolName} help");
    }

    /// <summary>
    ///     Writes the parsable format: one line per problem and nothing else.
    /// </summary>
    /// <param name="context">The context that receives the output.</param>
    /// <param name="problems">The problems to report.</param>
    private static void WriteParsable(Context context, List<LintProblem> problems)
    {
        foreach (var problem in problems)
        {
            context.WriteLine(
                $"{problem.FilePath}:{problem.Line}:{problem.Column}: [{LevelName(problem.Level)}] " +
                $"{SingleLine(problem.Message)} ({problem.RuleId})");
        }
    }

    /// <summary>
    ///     Writes the GitHub format: one workflow command per problem.
    /// </summary>
    /// <param name="context">The context that receives the output.</param>
    /// <param name="problems">The problems to report.</param>
    private static void WriteGitHub(Context context, List<LintProblem> problems)
    {
        foreach (var problem in problems)
        {
            context.WriteLine(
                $"::{LevelName(problem.Level)} file={EscapeProperty(problem.FilePath)},line={problem.Line}," +
                $"col={problem.Column},title={EscapeProperty(problem.RuleId)}::" +
                $"{EscapeData($"{problem.Message} ({problem.RuleId})")}");
        }
    }

    /// <summary>
    ///     Writes the JSON format: one object with the summary, the problems, the failures, and the help commands.
    /// </summary>
    /// <param name="context">The context that receives the output and holds <c>--strict</c>.</param>
    /// <param name="problems">The problems to report.</param>
    /// <param name="filesChecked">The number of files that were checked.</param>
    /// <param name="failures">The failures to list.</param>
    /// <param name="exitCode">The exit code of the run.</param>
    /// <param name="fix">The result of a fix run to describe in the report, or <see langword="null"/>.</param>
    private static void WriteJson(
        Context context,
        List<LintProblem> problems,
        int filesChecked,
        IReadOnlyList<ReportedFailure> failures,
        int exitCode,
        FixResult? fix)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = CreateJsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("tool", HelpCommand.ToolName);
            writer.WriteString("version", Program.Version);

            // The summary counts only what the report contains, so that it agrees with the problems
            var errors = problems.Count(problem => problem.Level == RuleLevel.Error);
            writer.WriteStartObject("summary");
            writer.WriteNumber("filesChecked", filesChecked);
            writer.WriteNumber("errors", errors);
            writer.WriteNumber("warnings", problems.Count - errors);
            writer.WriteNumber("unsafeFixable", problems.Count(problem => problem.UnsafeFixable));
            writer.WriteNumber("failures", failures.Count);
            writer.WriteNumber("exitCode", exitCode);
            writer.WriteBoolean("strict", context.Strict);
            writer.WriteEndObject();

            if (fix is not null)
            {
                WriteJsonFix(writer, fix, context.DryRun);
            }

            WriteJsonProblems(writer, problems);
            WriteJsonFailures(writer, failures);

            writer.WriteStartObject("help");
            writer.WriteString("index", $"{HelpCommand.ToolName} help");
            writer.WriteString("rules", RuleHelpCommand("rules"));
            writer.WriteEndObject();

            writer.WriteEndObject();
        }

        context.WriteLine(Encoding.UTF8.GetString(buffer.WrittenSpan));
    }

    /// <summary>
    ///     Writes the <c>problems</c> array of the JSON report.
    /// </summary>
    /// <param name="writer">The JSON writer.</param>
    /// <param name="problems">The problems to write.</param>
    private static void WriteJsonProblems(Utf8JsonWriter writer, List<LintProblem> problems)
    {
        writer.WriteStartArray("problems");
        foreach (var problem in problems)
        {
            writer.WriteStartObject();
            writer.WriteString("file", problem.FilePath);
            writer.WriteNumber("line", problem.Line);
            writer.WriteNumber("column", problem.Column);
            writer.WriteString("level", LevelName(problem.Level));
            writer.WriteString("rule", problem.RuleId);
            writer.WriteString("message", problem.Message);
            writer.WriteBoolean("fixable", problem.Fixable);
            writer.WriteBoolean("unsafeFixable", problem.UnsafeFixable);
            writer.WriteString("helpCommand", RuleHelpCommand(problem.RuleId));
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    /// <summary>
    ///     Writes the <c>fix</c> object of the JSON report of a fix run: what was fixed, per file.
    /// </summary>
    /// <param name="writer">The JSON writer.</param>
    /// <param name="fix">The result of the fix run.</param>
    /// <param name="dryRun">Whether the run was a dry run, which writes no file.</param>
    private static void WriteJsonFix(Utf8JsonWriter writer, FixResult fix, bool dryRun)
    {
        writer.WriteStartObject("fix");
        writer.WriteBoolean("dryRun", dryRun);
        writer.WriteNumber("filesChanged", fix.FilesChanged);
        writer.WriteNumber("applied", fix.AppliedCount);
        writer.WriteStartArray("files");

        // Only the files that something happened to are listed
        foreach (var file in fix.Files.Where(file => file.IsChanged || file.RefusedFixes.Count > 0))
        {
            writer.WriteStartObject();
            writer.WriteString("file", file.DisplayPath);
            writer.WriteBoolean("changed", file.IsChanged);
            writer.WriteBoolean("written", file.WasWritten);
            writer.WriteNumber("applied", file.AppliedFixes.Count);
            writer.WriteNumber("passes", file.PassCount);
            writer.WriteBoolean("reachedPassLimit", file.ReachedPassLimit);
            writer.WriteStartArray("refused");
            foreach (var refused in file.RefusedFixes)
            {
                writer.WriteStartObject();
                writer.WriteString("rule", refused.RuleId);
                writer.WriteNumber("line", refused.Line);
                writer.WriteNumber("column", refused.Column);
                writer.WriteString("message", refused.Message);
                writer.WriteString("reason", refused.Reason);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();

            // A dry run shows the change, because the file itself stays as it is
            if (dryRun && file.IsChanged)
            {
                writer.WriteString("diff", file.ToUnifiedDiff());
            }

            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    /// <summary>
    ///     Writes the <c>failures</c> array of the JSON report.
    /// </summary>
    /// <param name="writer">The JSON writer.</param>
    /// <param name="failures">The failures to write.</param>
    private static void WriteJsonFailures(Utf8JsonWriter writer, IReadOnlyList<ReportedFailure> failures)
    {
        writer.WriteStartArray("failures");
        foreach (var failure in failures)
        {
            writer.WriteStartObject();
            writer.WriteString("kind", failure.Kind);
            if (failure.File != null)
            {
                writer.WriteString("file", failure.File);
            }

            if (failure.Line != null)
            {
                writer.WriteNumber("line", failure.Line.Value);
            }

            if (failure.Column != null)
            {
                writer.WriteNumber("column", failure.Column.Value);
            }

            writer.WriteString("message", failure.Message);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    /// <summary>
    ///     Creates the writer for the JSON output: indented, with line feeds, and with readable text.
    /// </summary>
    /// <param name="buffer">The buffer that receives the UTF-8 bytes.</param>
    /// <returns>The writer.</returns>
    private static Utf8JsonWriter CreateJsonWriter(IBufferWriter<byte> buffer) =>
        new(buffer, new JsonWriterOptions
        {
            Indented = true,
            NewLine = "\n",

            // Messages contain characters such as > and ' that the default encoder would escape
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

    /// <summary>
    ///     Gets the name of a level as the formats show it.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <returns><c>error</c> or <c>warning</c>.</returns>
    private static string LevelName(RuleLevel level) =>
        level == RuleLevel.Error ? "error" : "warning";

    /// <summary>
    ///     Replaces line breaks in a message by spaces, so that a problem stays on one line.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>The message on a single line.</returns>
    private static string SingleLine(string message) =>
        message.Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace('\r', ' ')
            .Replace('\n', ' ');

    /// <summary>
    ///     Gets a count with its noun in the singular or the plural.
    /// </summary>
    /// <param name="count">The count.</param>
    /// <param name="noun">The singular noun.</param>
    /// <returns>For example <c>1 error</c> or <c>2 errors</c>.</returns>
    private static string Count(int count, string noun) =>
        count == 1 ? $"1 {noun}" : $"{count} {noun}s";
}
