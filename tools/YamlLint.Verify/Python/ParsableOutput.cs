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

using System.Globalization;
using System.Text.RegularExpressions;

namespace DemaConsulting.YamlLint.Verify.Python;

/// <summary>
///     A problem that Python yamllint reported.
/// </summary>
/// <param name="Path">The path as yamllint printed it.</param>
/// <param name="Line">The 1-based line.</param>
/// <param name="Column">The 1-based column.</param>
/// <param name="Level">The level, <c>error</c> or <c>warning</c>.</param>
/// <param name="Message">The message, without the rule.</param>
/// <param name="Rule">The rule id, or the empty string when the problem has none.</param>
internal sealed record TheirProblem(string Path, int Line, int Column, string Level, string Message, string Rule);

/// <summary>
///     What running Python yamllint on one file gave.
/// </summary>
/// <param name="Problems">The problems, in output order; empty when the run failed.</param>
/// <param name="Failure">The reason the run failed (a crash or an unusable output), or <see langword="null"/>.</param>
/// <param name="TimedOut">Whether the time limit stopped the run.</param>
internal sealed record TheirResult(IReadOnlyList<TheirProblem> Problems, string? Failure, bool TimedOut)
{
    /// <summary>
    ///     Gets a value indicating whether yamllint produced a usable result for the file.
    /// </summary>
    public bool IsUsable => Failure is null && !TimedOut;
}

/// <summary>
///     Reads the <c>-f parsable</c> output of Python yamllint.
/// </summary>
/// <remarks>
///     A line is <c>path:line:column: [level] message (rule)</c>; the rule part is missing for a problem that has
///     no rule. A line that does not have this form continues the message of the previous problem (yamllint can
///     put a line break in a message) or, before any problem, is returned as unrecognized. Stateless and
///     thread-safe.
/// </remarks>
internal static partial class ParsableOutput
{
    /// <summary>
    ///     Parses the output of yamllint.
    /// </summary>
    /// <param name="output">The standard output. Must not be null.</param>
    /// <param name="unrecognized">Receives the lines that could not be understood.</param>
    /// <returns>The problems, in output order.</returns>
    public static IReadOnlyList<TheirProblem> Parse(string output, out IReadOnlyList<string> unrecognized)
    {
        ArgumentNullException.ThrowIfNull(output);
        var problems = new List<TheirProblem>();
        var stray = new List<string>();
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.Length == 0)
            {
                continue;
            }

            var match = ProblemLine().Match(line);
            if (match.Success)
            {
                problems.Add(new TheirProblem(
                    match.Groups["path"].Value,
                    int.Parse(match.Groups["line"].Value, CultureInfo.InvariantCulture),
                    int.Parse(match.Groups["column"].Value, CultureInfo.InvariantCulture),
                    match.Groups["level"].Value,
                    match.Groups["message"].Value,
                    match.Groups["rule"].Value));
            }
            else if (problems.Count > 0)
            {
                // The message has a line break (a multi-line key): the rule ends the last line, not the first
                var last = problems[^1];
                var message = $"{last.Message} {line.Trim()}";
                var rule = last.Rule;
                if (rule.Length == 0 && TrailingRule().Match(message) is { Success: true } ruleMatch)
                {
                    rule = ruleMatch.Groups["rule"].Value;
                    message = ruleMatch.Groups["message"].Value;
                }

                problems[^1] = last with { Message = message, Rule = rule };
            }
            else
            {
                stray.Add(line);
            }
        }

        unrecognized = stray;
        return problems;
    }

    /// <summary>
    ///     The pattern of one problem line.
    /// </summary>
    /// <returns>The regular expression.</returns>
    [GeneratedRegex(@"^(?<path>.+?):(?<line>\d+):(?<column>\d+): \[(?<level>error|warning)\] (?<message>.*?)(?: \((?<rule>[a-z][a-z-]*)\))?$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex ProblemLine();

    /// <summary>
    ///     The pattern of a rule id at the end of a message that continued on a later line.
    /// </summary>
    /// <returns>The regular expression.</returns>
    [GeneratedRegex(@"^(?<message>.*?) \((?<rule>[a-z][a-z-]*)\)$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex TrailingRule();
}
