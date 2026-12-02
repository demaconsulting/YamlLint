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
using DemaConsulting.YamlLint.Verify.Verification;

namespace DemaConsulting.YamlLint.Verify.Reporting;

/// <summary>
///     The findings of one kind and rule, with the first few as examples.
/// </summary>
/// <param name="Kind">The kind.</param>
/// <param name="Rule">The rule, or the empty string.</param>
/// <param name="Count">The number of findings.</param>
/// <param name="Files">The number of different files.</param>
/// <param name="Examples">The first findings, in path order.</param>
internal sealed record FindingGroup(FindingKind Kind, string Rule, int Count, int Files, IReadOnlyList<Finding> Examples);

/// <summary>
///     Groups findings for the reports and formats them.
/// </summary>
/// <remarks>
///     Stateless and thread-safe.
/// </remarks>
internal static class FindingGroups
{
    /// <summary>
    ///     Groups findings by kind and rule, the largest group first.
    /// </summary>
    /// <param name="findings">The findings. Must not be null.</param>
    /// <param name="maxExamples">The number of examples kept per group.</param>
    /// <returns>The groups ordered by count (descending), kind and rule.</returns>
    public static IReadOnlyList<FindingGroup> Group(IEnumerable<Finding> findings, int maxExamples)
    {
        ArgumentNullException.ThrowIfNull(findings);
        return
        [
            .. findings
                .GroupBy(static f => (f.Kind, f.Rule))
                .Select(g => new FindingGroup(
                    g.Key.Kind,
                    g.Key.Rule,
                    g.Count(),
                    g.Select(static f => f.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                    [.. Examples(g, maxExamples)]))
                .OrderByDescending(static g => g.Count)
                .ThenBy(static g => g.Kind)
                .ThenBy(static g => g.Rule, StringComparer.Ordinal)
        ];
    }

    /// <summary>
    ///     Picks the first findings of a group in path order; findings of the same place under several configurations
    ///     are one example that names all the configurations.
    /// </summary>
    /// <param name="group">The findings of one kind and rule.</param>
    /// <param name="maxExamples">The number of examples to keep.</param>
    /// <returns>The examples.</returns>
    private static IEnumerable<Finding> Examples(IEnumerable<Finding> group, int maxExamples) => group
        .GroupBy(static f => (f.Path, f.Line, f.Column))
        .Select(static place => place.First() with { Config = string.Join(",", place.Select(static f => f.Config).Distinct(StringComparer.Ordinal)) })
        .OrderBy(static f => f.Path, StringComparer.Ordinal)
        .ThenBy(static f => f.Line)
        .ThenBy(static f => f.Column)
        .Take(maxExamples);

    /// <summary>
    ///     Formats one finding as one line: <c>path:line:column [config] detail</c>.
    /// </summary>
    /// <param name="finding">The finding. Must not be null.</param>
    /// <param name="baseDirectory">The directory that the path is shown relative to. Must not be null.</param>
    /// <returns>The line, with newlines in the detail replaced by spaces.</returns>
    public static string Line(Finding finding, string baseDirectory)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(baseDirectory);
        var position = finding.Line > 0
            ? string.Create(CultureInfo.InvariantCulture, $":{finding.Line}:{finding.Column}")
            : string.Empty;
        var detail = finding.Detail.Replace('\r', ' ').Replace('\n', ' ');
        return $"{DisplayPath.Of(finding.Path, baseDirectory)}{position} [{finding.Config}] {detail}";
    }

    /// <summary>
    ///     Formats a percentage the way the tables show it.
    /// </summary>
    /// <param name="percent">The percentage.</param>
    /// <returns>The percentage with two decimals, rounded down so that 99.996 does not look like 100.</returns>
    public static string Percent(double percent) =>
        (Math.Floor(percent * 100) / 100).ToString("0.00", CultureInfo.InvariantCulture) + "%";
}
